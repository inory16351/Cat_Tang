# 빌드 정리 (2026-11-23): Game/Builds/Windows · macOS → Game/Builds/dist/1159_<날짜>_Windows.zip · 1159_<날짜>_macOS.zip
#   맥 zip은 실행 비트(0755)를 넣어 둠: .app/Contents/MacOS/* · '처음 실행.command' → 맥에서 풀면 바로 실행 권한 유지
#   python docs/tools/package_builds.py [windows|mac|all]
import argparse, datetime, os, shutil, sys, zipfile
from pathlib import Path

ROOT = os.path.normpath(os.path.join(os.path.dirname(__file__), '..', '..', 'Game', 'Builds'))
DIST = os.path.join(ROOT, 'dist')
STAMP = datetime.date.today().strftime('%Y%m%d')


def pack(src, out, exec_rule):
    n = 0
    with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        base = os.path.dirname(src)
        for dp, dns, fns in os.walk(src):
            for f in fns:
                p = os.path.join(dp, f)
                arc = os.path.relpath(p, base).replace('\\', '/')
                if '_BurstDebugInformation_DoNotShip' in arc or '_BackUpThisFolder_ButDontShipItWithYourGame' in arc:
                    continue
                zi = zipfile.ZipInfo.from_file(p, arc)
                zi.compress_type = zipfile.ZIP_DEFLATED
                with open(p, 'rb') as probe:
                    magic = probe.read(4)
                macho = magic in (b'\xca\xfe\xba\xbe', b'\xcf\xfa\xed\xfe', b'\xfe\xed\xfa\xcf', b'\xca\xfe\xba\xbf')
                mode = 0o755 if exec_rule(arc) or macho else 0o644
                zi.external_attr = (0o100000 | mode) << 16
                zi.create_system = 3
                # Stream multi-GB Unity resource files instead of retaining both
                # the full input and compressed output in memory.
                with open(p, 'rb') as fh, z.open(zi, 'w', force_zip64=True) as out_file:
                    shutil.copyfileobj(fh, out_file, length=1024 * 1024)
                n += 1
    print(f'{out}  ({n} files, {os.path.getsize(out) / 1048576:.0f} MB)')


def main(which):
    os.makedirs(DIST, exist_ok=True)
    if which in ('windows', 'all'):
        src = os.path.join(ROOT, 'Windows')
        if os.path.exists(os.path.join(src, '1159.exe')):
            pack(src, os.path.join(DIST, f'1159_{STAMP}_Windows.zip'), lambda a: False)
        else:
            print('Windows 빌드 없음')
    if which in ('mac', 'all'):
        src = os.path.join(ROOT, 'macOS')
        if os.path.isdir(os.path.join(src, '1159.app')):
            # Unity's post-build CSV copy changes the signed bundle. Require a
            # final signature that includes those tables before producing a ZIP.
            from verify_macos_bundle import verify
            report = verify(Path(src) / '1159.app')
            print(f"macOS resource seal: {report['csv_tables_sealed']} CSVs / {len(report['native_binaries_verified'])} native binaries")
            pack(src, os.path.join(DIST, f'1159_{STAMP}_macOS.zip'), lambda a: '/Contents/MacOS/' in a or a.endswith('.command'))
        else:
            print('macOS 빌드 없음 (1159.app)')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('platform', nargs='?', default='all', choices=['windows', 'mac', 'all'])
    parser.add_argument('--root', default=ROOT, help='Build root containing Windows and macOS')
    parser.add_argument('--dist', default=None, help='Output directory; default <root>/dist')
    parser.add_argument('--stamp', default=datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=9))).strftime('%Y%m%d'))
    args = parser.parse_args()
    ROOT = os.path.abspath(args.root)
    DIST = os.path.abspath(args.dist or os.path.join(ROOT, 'dist'))
    STAMP = args.stamp
    main(args.platform)
