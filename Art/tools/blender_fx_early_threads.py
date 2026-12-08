"""Build the Early Arrival meshes with the existing Unity FX export convention."""

import argparse
import math
import sys
from pathlib import Path

import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--output", type=Path, default=HERE.parents[1] / "Game/Assets/Art/FX/Meshes")
parser.add_argument("--no-preview", action="store_true")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
OUT = args.output.resolve()
source = HERE / "blender_fx.py"
shared = {"__file__": str(source)}
argv = sys.argv
try:
    sys.argv = [argv[0], "--", "__none__"]
    # The shared exporter predates this workspace and hard-codes its output path.
    code = source.read_text(encoding="utf-8").replace(
        'r"C:/Project/Cat_Tang/Game/Assets/Art/FX/Meshes"', repr(str(OUT)))
    exec(compile(code, str(source), "exec"), shared)
finally:
    sys.argv = argv

build, tube, vec = shared["build"], shared["tube"], shared["V"]
TAU = math.tau
CORD_STEPS = 48


def thread(bm):
    """Smooth round cord along unit +Z, matching the braided cord's outer radius."""
    radius, sides = 0.149, 16
    layer = bm.loops.layers.uv.verify()
    cross_section = [vec(radius * math.cos(TAU * i / sides), radius * math.sin(TAU * i / sides))
                     for i in range(sides)]
    rings = [[bm.verts.new(offset + vec(0, 0, step / CORD_STEPS)) for offset in cross_section]
             for step in range(CORD_STEPS + 1)]
    for a, b in zip(rings, rings[1:]):
        for side in range(sides):
            following = (side + 1) % sides
            face = bm.faces.new((a[side], a[following], b[following], b[side]))
            for loop in face.loops:
                loop[layer].uv = (loop.vert.co.z, 0.5)
    for cap in (rings[0], rings[-1]):
        face = bm.faces.new(cap)
        for loop in face.loops:
            loop[layer].uv = (loop.vert.co.z, 0.5)


def thread_aura(bm):
    """Strip with the same longitudinal U as the cord, bent and faced in Unity."""
    layer = bm.loops.layers.uv.verify()
    rows = []
    uv = {}
    for step in range(CORD_STEPS + 1):
        u = step / CORD_STEPS
        row = [bm.verts.new(vec(-0.50, 0, u)), bm.verts.new(vec(0.50, 0, u))]
        for side, vertex in enumerate(row):
            uv[vertex] = (u, side)
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        face = bm.faces.new((a[0], a[1], b[1], b[0]))
        for loop in face.loops:
            loop[layer].uv = uv[loop.vert]


def hook(bm):
    """Smooth chest collar with the same over-under knot and hooked end."""
    points = []
    for step in range(65):
        u = step / 64
        angle = math.pi + TAU * (0.035 + 0.93 * u)
        points.append(vec(math.sin(angle) * 0.91, 0.39 * (u - 0.5), math.cos(angle) * 0.91))
    tube(bm, points, 0.180, sides=16)

    knot = []
    for step in range(48):
        angle = TAU * step / 48
        x = 0.43 * math.sin(angle)
        y = 0.23 * math.sin(2 * angle)
        # The front crossing at angle PI is the Unity cord's attachment point (0, 0, -1.08).
        knot.append(vec(x, y + 0.27 * x, -0.92 + 0.16 * math.cos(angle)))
    tube(bm, knot, 0.145, sides=9, closed=True)

    points = []
    for step in range(33):
        u = step / 32
        angle = -1.95 + 4.55 * u
        points.append(vec(0.34 + math.cos(angle) * 0.37,
                          0.23 + math.sin(angle) * 0.38, -0.99 - 0.13 * u))
    tube(bm, points, lambda u: 0.025 + 0.155 * math.sin(math.pi * (0.21 + 0.79 * u)), sides=9)


def slash(bm):
    """Beveled crescent with two pointed ends. UV V runs across its cutting edge."""
    layer = bm.loops.layers.uv.verify()
    uv = {}
    rows = []
    steps = 28
    for step in range(1, steps):
        u = step / steps
        belly = math.sin(math.pi * u) ** 0.87
        curve = 0.43 * math.sin(math.pi * u) + 0.12 * (u - 0.5)
        row = []
        for v in (0, 0.22, 0.50, 0.76, 1):
            vertex = bm.verts.new(vec(2 * u - 1, curve + (v - 0.5) * 0.55 * belly,
                                      0.035 * belly * math.sin(math.pi * v)))
            uv[vertex] = (u, v)
            row.append(vertex)
        rows.append(row)
    start, end = bm.verts.new(vec(-1, -0.06)), bm.verts.new(vec(1, 0.06))
    uv[start], uv[end] = (0, 0.5), (1, 0.5)

    def face_with_uv(vertices):
        face = bm.faces.new(vertices)
        for loop in face.loops:
            loop[layer].uv = uv[loop.vert]

    for a, b in zip(rows, rows[1:]):
        for j in range(4):
            face_with_uv((a[j], b[j], b[j + 1], a[j + 1]))
    for j in range(4):
        face_with_uv((start, rows[0][j], rows[0][j + 1]))
        face_with_uv((rows[-1][j], end, rows[-1][j + 1]))


def preview(objects):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    shading = scene.display.shading
    shading.color_type = "OBJECT"
    shading.show_cavity = True
    shading.show_object_outline = True
    shading.object_outline_color = (0.16, 0.047, 0.029)
    shading.background_type = "WORLD"
    scene.world = bpy.data.worlds.new("Backdrop")
    scene.world.color = (0.033, 0.023, 0.031)
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 1500, 470
    scene.render.filepath = str(HERE / "specs/blender_fx_early_threads_preview.png")
    positions = ((1.20, 0, 0), (0, 0, 0), (-3.10, 0, 0))
    for obj, at in zip(objects, positions):
        obj.location = at
        obj.color = (1.0, 0.50, 0.09, 1.0)
    objects[0].rotation_euler.z = math.pi / 2
    objects[0].scale.y = 2.45
    objects[2].rotation_euler.y = -0.32
    camera = bpy.data.objects.new("Preview", bpy.data.cameras.new("Preview"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 9.05
    camera.location = (0, 7.5, 5.8)
    camera.rotation_euler = (Vector((0, 0, 0)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.ops.render.render(write_still=True)


shapes = (("fx_n_k_thread", thread), ("fx_n_k_threadhook", hook), ("fx_n_k_slashcut", slash))
for name, shape in shapes:
    build(name, shape, smooth=shape != slash)
if not args.no_preview:
    preview([bpy.data.objects[name] for name, _ in shapes])
build("fx_n_k_threadaura", thread_aura)
