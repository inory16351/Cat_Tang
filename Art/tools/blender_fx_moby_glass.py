"""Bake Moby Glass wave profiles, UVs and faceted debris into Unity FBXs."""

import math
from pathlib import Path

import bpy


OUT = Path(__file__).resolve().parents[2] / "Game/Assets/Art/FX/Meshes"


def point(radius, angle, height):
    # Unity (+X, +Y, +Z) converted for the project's FBX export settings.
    return (-radius * math.sin(angle), -radius * math.cos(angle), height)


def export(name, vertices, faces, coordinates, smooth=False):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    uv = mesh.uv_layers.new(name="UVMap")
    for face in mesh.polygons:
        face.use_smooth = smooth
        for loop in face.loop_indices:
            uv.data[loop].uv = coordinates[mesh.loops[loop].vertex_index]
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=str(OUT / (name + ".fbx")),
        use_selection=True,
        object_types={"MESH"},
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=True,
        apply_scale_options="FBX_SCALE_UNITS",
        mesh_smooth_type="FACE",
        bake_anim=False,
    )


def wave(name, angles, profile, curl=0, ring=False):
    vertices, uv, faces = [], [], []
    size = len(profile)
    segments = 96 if ring else 56
    for i in range(segments + 1):
        u = i / segments
        angle = math.radians(angles[0] + (angles[1] - angles[0]) * u)
        envelope = 1 if ring else math.sin(math.pi * u) ** .68
        peak = .72 + .19 * math.sin(math.tau * (4 * u + .08))
        peak += .09 * math.sin(math.tau * (9 * u + .31))
        for j, (r, y) in enumerate(profile):
            v = j / (size - 1)
            radius = 1 - (1 - r) * (.42 + .58 * envelope)
            radius += .018 * math.sin(math.tau * 7 * u) * envelope * math.sin(math.pi * v)
            theta = angle + math.radians(curl * math.sin(math.pi * v) * envelope)
            vertices.append(point(radius, theta, y * envelope * peak))
            uv.append((u, v))
            if i and j:
                k = i * size + j
                faces.append((k - size - 1, k - size, k, k - 1))
    export(name, vertices, faces, uv, smooth=True)


def shard():
    # Unequal faces catch the shader's rim light as the shard tumbles.
    vertices = [(-.32, -.04, -.54), (.48, .02, -.16), (.26, -.02, .47),
                (-.19, .03, .38), (-.07, -.16, -.03), (.10, .20, .07)]
    faces = []
    for i in range(4):
        j = (i + 1) % 4
        faces.extend(((i, j, 5), (j, i, 4)))
    export("fx_moby_prism", vertices, faces, [(.1, 0), (.9, .2), (.75, 1), (.2, .8), (.5, .42), (.58, .58)])


if __name__ == "__main__":
    wave("fx_moby_tail", (-60, 60),
         [(.50, 0), (.68, .10), (.83, .30), (.95, .71), (1, .95), (.95, .98), (.90, .83), (.92, .63)], curl=9)
    wave("fx_moby_fin", (-154, 12),
         [(.57, 0), (.73, .08), (.84, .23), (.94, .43), (1, .63), (.96, .73), (.91, .54)], curl=17)
    wave("fx_moby_foam", (0, 360),
         [(.83, 0), (.88, .01), (.93, .04), (.975, .06), (1, .02)], ring=True)
    shard()
