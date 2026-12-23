# 전후 녹화(FxAuditRecorder)를 좌우로 이어 붙인 비교 영상 (디스코드용 10MB 아래 mp4)
# python Art/tools/fx_ab_video.py <before 폴더> <after 폴더> <출력.mp4> "7/shot=기본 사격" "7/crit=치명타" ...
# 보스 녹화(BossFxRecorder, 15fps jpg)도 같은 식: "4m/PendulumSwing=진자 운동" · 잘라 쓰기 "4m/PendulumSwing:10-60=진자 운동"
import os, subprocess, sys, tempfile
from concurrent.futures import ThreadPoolExecutor
FONT = 'C\\:/Windows/Fonts/malgunbd.ttf'

def seg(a):
    before, after, spec, out = a
    path, title = spec.split('=', 1)
    path, _, cut = path.partition(':')
    g, n = path.split('/')
    boss = os.path.isdir(os.path.join(after, g))
    first, last = (int(v) for v in cut.split('-')) if cut else (0, 0)
    gif = out.endswith(".mkv")
    s = "crop=700:600:290:20,scale=392:336:flags=area" if gif else "crop=900:720:190:0,scale=600:480"
    if boss: s = "crop=960:720:160:0,scale=448:336:flags=area" if gif else "crop=960:720:160:0,scale=640:480"
    ty, tf = (296, 26) if gif else (436, 32)
    t = "drawtext=fontfile='%s':text='%s':fontsize=%d:fontcolor=white:borderw=4:bordercolor=black:x=%s:y=%d"
    vf = (f"[0]{s},{t % (FONT, '이전', 26, '16', 14)}[a];[1]{s},{t % (FONT, '새로', 26, '16', 14)}[b];"
          f"[a][b]hstack=shortest=1,{t % (FONT, title, tf, '(w-tw)/2', ty)}{',fps=15' if gif else ''},format={'yuv444p' if gif else 'yuv420p'}[v]")
    cmd = ['ffmpeg', '-v', 'error', '-y']
    for d in (before, after):
        cmd += ['-framerate', '15' if boss else '30', '-start_number', str(first)] + (['-t', f'{(last - first + 1) / (15 if boss else 30):.3f}'] if last else [])
        cmd += ['-i', os.path.join(d, g if boss else 'G' + g, n, 'f_%03d.' + ('jpg' if boss else 'png'))]
    r = subprocess.run(cmd + ['-filter_complex', vf, '-map', '[v]', '-c:v', 'libx264', '-preset', 'ultrafast' if gif else 'fast', '-crf', '0' if gif else '12', out], capture_output=True, text=True)
    if r.returncode: print(spec, r.stderr[-300:])
    return r.returncode == 0

if __name__ == '__main__':
    before, after, out, specs = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:]
    with tempfile.TemporaryDirectory() as td:
        jobs = [(before, after, s, os.path.join(td, f'{i:02d}.mkv' if out.endswith('.gif') else f'{i:02d}.mp4')) for i, s in enumerate(specs)]
        with ThreadPoolExecutor(4) as ex: ok = list(ex.map(seg, jobs))
        lst = os.path.join(td, 'l.txt')
        open(lst, 'w').write(''.join(f"file '{j[3].replace(chr(92), '/')}'\n" for j, k in zip(jobs, ok) if k))
        if out.endswith('.gif'):
            pal = 'split[a][b];[a]palettegen=max_colors=224:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle'
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', lst, '-filter_complex', pal, '-loop', '0', out], check=True)
            print(out, f'{os.path.getsize(out) / 1e6:.1f}MB', f'{sum(ok)}/{len(ok)}'); sys.exit()
        for crf in (20, 23, 26, 29, 32):
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'concat', '-safe', '0', '-i', lst, '-c:v', 'libx264', '-preset', 'medium', '-crf', str(crf), '-movflags', '+faststart', out], check=True)
            if os.path.getsize(out) < 9.5e6: break
    print(out, f'{os.path.getsize(out) / 1e6:.1f}MB', f'crf{crf}', f'{sum(ok)}/{len(ok)}')
