"""창업공모전 10분 발표용 이미지 준비: 원본을 슬라이드 칸 비율로 잘라 JPEG로 저장."""
import sys, subprocess
from pathlib import Path
from PIL import Image

D = Path(__file__).resolve().parents[1]
OLD = Path(sys.argv[1])  # 기존 발표 pptx 압축 해제 폴더의 ppt/media
OUT = D / "창업공모전" / "발표_10분_assets"
OUT.mkdir(exist_ok=True)

def crop(src, name, aspect, cx=0.5, cy=0.5, width=1600):
    im = Image.open(src).convert("RGB")
    W, H = im.size
    if W / H > aspect:
        w, h = int(H * aspect), H
    else:
        w, h = W, int(W / aspect)
    x = min(max(int(cx * W - w / 2), 0), W - w)
    y = min(max(int(cy * H - h / 2), 0), H - h)
    im = im.crop((x, y, x + w, y + h))
    if im.width > width:
        im = im.resize((width, int(width / aspect)), Image.LANCZOS)
    im.save(OUT / name, quality=88)
    print(name, im.size)

crop(D / "images/01_keyart.png", "cover_keyart.jpg", 7.53 / 7.5, cx=0.40)
crop(OLD / "image4.png", "kneel.jpg", 5.4 / 7.5, cx=0.52)
crop(OLD / "image2.png", "clock_cat.jpg", 5.0 / 7.5, cx=0.57)
crop(OLD / "image5.png", "inventory.jpg", 16 / 9)
crop(D / "Claude/1159_Time_and_Memories/Tuning_Preview.png", "tuning.jpg", 16 / 9)
crop(D / "Claude/1159_Time_and_Memories/Hourglass_Preview.png", "hourglass.jpg", 5.4 / 4.6, cx=0.42)
crop(OLD / "image6.png", "memory_hand.jpg", 5.4 / 5.0, cx=0.5)
crop(OLD / "image8.png", "sunset_walk.jpg", 13.333 / 7.5)
crop(OLD / "image3.png", "sunset_road.jpg", 13.333 / 7.5)

VID = D / "창업공모전/사업계획서_개정본/시연영상_정승운_경량.mp4"
for t, name in [(30, "boss_clocktower.jpg"), (14, "video_poster.jpg")]:
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", str(t), "-i", str(VID), "-frames:v", "1", "-q:v", "3", str(OUT / name)], check=True)
    print(name)
if not (OUT / "demo_30s.mp4").exists():
  subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", "0", "-t", "30", "-i", str(VID),
                "-c:v", "libx264", "-crf", "31", "-preset", "slow", "-pix_fmt", "yuv420p",
                "-c:a", "aac", "-b:a", "96k", "-movflags", "+faststart", str(OUT / "demo_30s.mp4")], check=True)
print("demo_30s.mp4", (OUT / "demo_30s.mp4").stat().st_size // 1024, "KB")

# 배치 모드 촬영본 (Game/Assets/Editor/PitchShots.cs) 잘라내기
def box(name, out, rect):
    p = OUT / name
    if p.exists():
        Image.open(p).convert("RGB").crop(rect).save(OUT / out, quality=90)
        print(out)
box("ingame_tune_A.png", "ingame_tune_A.jpg", (325, 150, 1595, 930))
box("ingame_tune_B.png", "ingame_tune_B.jpg", (325, 150, 1595, 930))
box("ingame_inv_B.png", "ingame_inv.jpg", (60, 40, 1860, 1052))
# ChatGPT 생성 컨셉 일러스트 (2026-12-17, 크롬 → img_receiver.py): 인자 2로 받은 파일 경로
if len(sys.argv) > 2:
    Image.open(sys.argv[2]).convert("RGB").save(OUT / "gpt_clock_cylinder.jpg", quality=90)
    print("gpt_clock_cylinder.jpg")
