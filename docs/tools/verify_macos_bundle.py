"""Inspect a Windows-built macOS bundle before distribution.

Checks universal architecture, CSV inclusion in the final resource seal, resource
hashes, and Mach-O CodeDirectory hashes. Native Gatekeeper/launch testing is
performed by START_HERE.command on the target Mac, not by this script.
"""
import argparse
import hashlib
import json
from pathlib import Path
import plistlib
import struct

MACHO_MAGICS = {b'\xca\xfe\xba\xbe', b'\xbe\xba\xfe\xca',
                b'\xca\xfe\xba\xbf', b'\xbf\xba\xfe\xca',
                b'\xcf\xfa\xed\xfe', b'\xfe\xed\xfa\xcf',
                b'\xce\xfa\xed\xfe', b'\xfe\xed\xfa\xce'}


def architectures(file):
    with file.open('rb') as f:
        data = f.read(4096)
    magic = data[:4]
    if magic not in MACHO_MAGICS:
        return []
    if magic in (b'\xca\xfe\xba\xbe', b'\xca\xfe\xba\xbf',
                 b'\xbe\xba\xfe\xca', b'\xbf\xba\xfe\xca'):
        endian = '>' if magic[:1] == b'\xca' else '<'
        count = struct.unpack_from(endian + 'I', data, 4)[0]
        stride = 32 if magic in (b'\xca\xfe\xba\xbf', b'\xbf\xba\xfe\xca') else 20
        cpus = [struct.unpack_from(endian + 'I', data, 8 + i * stride)[0] for i in range(count)]
    else:
        endian = '<' if magic[:1] in (b'\xcf', b'\xce') else '>'
        cpus = [struct.unpack_from(endian + 'I', data, 4)[0]]
    return [{0x1000007: 'x86_64', 0x100000c: 'arm64'}.get(c, hex(c)) for c in cpus]


def verify_macho_hashes(file, special_files):
    """Check CodeDirectory pages and special slots, including both fat slices.

    Format reference: Apple's xnu/osfmk/kern/cs_blobs.h. This is integrity
    validation, not a substitute for macOS codesign/Gatekeeper policy checks.
    """
    data = file.read_bytes()
    if data[:4] in (b'\xca\xfe\xba\xbe', b'\xca\xfe\xba\xbf'):
        count = struct.unpack_from('>I', data, 4)[0]
        wide = data[:4] == b'\xca\xfe\xba\xbf'
        slices = []
        for i in range(count):
            off = 8 + i * (32 if wide else 20)
            start, size = struct.unpack_from('>QQ' if wide else '>II', data, off + 8)
            slices.append(data[start:start + size])
    else:
        slices = [data]
    checked = 0
    for binary in slices:
        endian = '<' if binary[:1] in (b'\xcf', b'\xce') else '>'
        ncmds = struct.unpack_from(endian + 'I', binary, 16)[0]
        pos = 32 if binary[:4] in (b'\xcf\xfa\xed\xfe', b'\xfe\xed\xfa\xcf') else 28
        signature = None
        for _ in range(ncmds):
            cmd, size = struct.unpack_from(endian + 'II', binary, pos)
            assert size >= 8
            if cmd == 0x1d:
                start, length = struct.unpack_from(endian + 'II', binary, pos + 8)
                signature = binary[start:start + length]
            pos += size
        assert signature, f'No LC_CODE_SIGNATURE: {file}'
        magic, length, count = struct.unpack_from('>III', signature)
        assert magic == 0xfade0cc0 and length <= len(signature)
        blobs = {}
        for i in range(count):
            slot, start = struct.unpack_from('>II', signature, 12 + i * 8)
            size = struct.unpack_from('>I', signature, start + 4)[0]
            blobs[slot] = signature[start:start + size]
        directories = [v for v in blobs.values() if v[:4] == b'\xfa\xde\x0c\x02']
        assert directories
        for directory in directories:
            _, _, version, flags, offset, _, specials, codes, limit = struct.unpack_from('>9I', directory)
            hash_size, hash_type, _, page_exp = struct.unpack_from('>4B', directory, 36)
            if version >= 0x20100:
                assert struct.unpack_from('>I', directory, 44)[0] == 0, 'Scatter vector unsupported'
            if limit == 0xffffffff and version >= 0x20300:
                limit = struct.unpack_from('>Q', directory, 56)[0]
            assert limit <= len(binary)
            page = 1 << page_exp if page_exp else max(1, limit)
            assert codes == (limit + page - 1) // page
            algorithm = {1: 'sha1', 2: 'sha256', 3: 'sha256', 4: 'sha384'}[hash_type]
            digest = lambda b: hashlib.new(algorithm, b).digest()[:hash_size]
            for i in range(codes):
                expected = directory[offset + i * hash_size:offset + (i + 1) * hash_size]
                assert digest(binary[i * page:min((i + 1) * page, limit)]) == expected, f'Code page mismatch: {file}, page {i}'
                checked += 1
            for slot in range(1, specials + 1):
                expected = directory[offset - slot * hash_size:offset - (slot - 1) * hash_size]
                if expected == bytes(hash_size):
                    continue
                payload = special_files.get(slot) if slot in (1, 3) else blobs.get(slot)
                assert payload is not None, f'Unresolved special slot {slot}: {file}'
                assert digest(payload) == expected, f'Special-slot hash mismatch {slot}: {file}'
    return checked


def verify(app, signer=None):
    app = app.resolve()
    info = plistlib.loads((app / 'Contents/Info.plist').read_bytes())
    main = app / 'Contents/MacOS' / info['CFBundleExecutable']
    required = {'x86_64', 'arm64'}
    assert required <= set(architectures(main)), 'Main executable must be Universal'
    assert required <= set(architectures(app / 'Contents/Frameworks/UnityPlayer.dylib'))
    resources = plistlib.loads((app / 'Contents/_CodeSignature/CodeResources').read_bytes())
    table_files = list((app / 'Contents/Data/Tables').glob('*.csv'))
    assert len(table_files) == 13, f'Expected 13 CSV tables, found {len(table_files)}'
    entries = resources['files2']
    for file in table_files:
        relative = file.relative_to(app / 'Contents').as_posix()
        assert relative in entries, f'Table missing from final code signature: {relative}'
    checked = 0
    for relative, record in entries.items():
        file = app / 'Contents' / relative
        if isinstance(record, bytes):
            digest = record
        elif isinstance(record, dict):
            digest = record.get('hash2') or record.get('hash')
            if record.get('optional') and not file.exists():
                continue
        else:
            continue
        if not isinstance(digest, bytes):
            continue
        assert file.is_file(), f'Missing sealed resource: {relative}'
        hasher = hashlib.sha256() if len(digest) == 32 else hashlib.sha1()
        with file.open('rb') as f:
            for chunk in iter(lambda: f.read(1024 * 1024), b''):
                hasher.update(chunk)
        assert hasher.digest() == digest, f'Resource seal mismatch: {relative}'
        checked += 1
    binaries = []
    for file in sorted((app / 'Contents').rglob('*')):
        if not file.is_file() or file.is_symlink():
            continue
        arch = architectures(file)
        if not arch:
            continue
        special_files = {1: (app / 'Contents/Info.plist').read_bytes(),
                         3: (app / 'Contents/_CodeSignature/CodeResources').read_bytes()} if file == main else {}
        pages = verify_macho_hashes(file, special_files)
        binaries.append({'path': file.relative_to(app).as_posix(), 'architectures': arch,
                         'code_pages_and_special_slots_verified': pages})
    return {'app': str(app), 'minimum_macos': info.get('LSMinimumSystemVersion'),
            'bundle_id': info['CFBundleIdentifier'], 'sealed_resource_hashes_checked': checked,
            'csv_tables_sealed': len(table_files), 'native_binaries_verified': binaries,
            'signing': 'ad-hoc / not Developer ID notarized', 'native_mac_launch_tested': False}


if __name__ == '__main__':
    ap = argparse.ArgumentParser()
    ap.add_argument('app', type=Path)
    ap.add_argument('--sign-tool', type=Path, help='Retained for CLI compatibility; hashes verified independently')
    ap.add_argument('--report', type=Path)
    args = ap.parse_args()
    report = verify(args.app, args.sign_tool)
    encoded = json.dumps(report, ensure_ascii=False, indent=2)
    if args.report:
        args.report.write_text(encoded + '\n', encoding='utf-8')
    print(encoded)
