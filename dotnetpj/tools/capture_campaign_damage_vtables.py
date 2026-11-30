"""보호 원본의 실제83VT/가상98·9c DWORD를 읽어 동결 입력을 생성한다. 게임은 실행하지 않는다."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import struct

# 스크립트 위치에서 저장소와 보호된10.78 원본을 고정한다.
ROOT = Path(__file__).resolve().parents[2]
# 다른 판본/변경된 실행 파일을 원본 관측으로 섞지 않는 실제 자료 지문이다.
ORIGINAL_SHA256 = 'a305414cfe0b94494bb32fef2b359e920e9daba225e0821b76aea1f9f8e7d236'


def original_reader(blob):
    """현재 PE32의 실제 초기화된 파일 영역만 VA→DWORD로 읽는다."""
    pe = struct.unpack_from('<I', blob, 0x3c)[0]
    assert blob[pe:pe + 4] == b'PE\0\0'
    assert struct.unpack_from('<H', blob, pe + 24)[0] == 0x10b
    base = struct.unpack_from('<I', blob, pe + 24 + 28)[0]
    count = struct.unpack_from('<H', blob, pe + 6)[0]
    table = pe + 24 + struct.unpack_from('<H', blob, pe + 20)[0]
    sections = []
    # 현재 PE 절 표의 물리 파일 범위만 기록한다.
    for index in range(count):
        address = table + index * 40
        rva, size, offset = struct.unpack_from('<III', blob, address + 12)
        sections.append((rva, size, offset))

    def read(address):
        """요청한 실제 초기화 DWORD의 파일 오프셋을 찾아 읽는다."""
        rva = address - base
        # 가상주소가 실제 원본 파일의 네 바이트에 대응하는 절만 허용한다.
        for start, size, offset in sections:
            if start <= rva and rva + 4 <= start + size:
                return struct.unpack_from('<I', blob, offset + rva - start)[0]
        raise ValueError(f'초기화된 PE DWORD 범위 밖: {address:#x}')
    return read


def capture(evidence):
    """VT 목록은 이식 근거에서 빌리되 기대 진입 값은 보호 PE에서만 추출한다."""
    blob = (ROOT / 'originals/Netstorm.exe').read_bytes()
    assert hashlib.sha256(blob).hexdigest() == ORIGINAL_SHA256
    read = original_reader(blob)
    source = (ROOT / 'cpppj/src/o/CampaignDamageVtables.inc').read_text(encoding='utf-8')
    groups = []
    # 두 근거 목록은 같은83개 raw 가상표를 지정해야 한다.
    for name in ['kCampaignDamageHitEntries', 'kCampaignDamageDefenseEntries']:
        part = source.split(name + '{{', 1)[1].split('}};', 1)[0]
        rows = [(int(v, 16), int(a, 16)) for v, a in re.findall(r'\{0x([\da-fA-F]+)U,0x([\da-fA-F]+)U\}', part)]
        assert len(rows) == 83 and len(dict(rows)) == 83
        groups.append(dict(rows))
    assert set(groups[0]) == set(groups[1])
    observed = [(table, read(table + 0x98), read(table + 0x9c)) for table in groups[0]]
    assert all(hit == groups[0][table] and defense == groups[1][table] for table, hit, defense in observed)
    if evidence is not None:
        records = json.loads(evidence.read_text(encoding='utf-8'))['records']
        ranges = []
        # REA가 실제 읽은 두 범위와 같은 자료 지문/완전성을 확인한다.
        for record in records:
            assert record['operation'] == 'read_bytes' and record['authority'] == 'shipped-artifact'
            assert record['subject']['digest']['sha256'] == ORIGINAL_SHA256
            data = record['normalized_result']
            assert data['complete'] and data['requested_bytes'] == data['returned_bytes']
            ranges.append((int(data['address'], 16), bytes.fromhex(data['bytes_hex'])))
        # Ghidra 로더가 보고한 각 초기화 DWORD가 보호 파일 바이트와 같은지 대조한다.
        for table, hit, defense in observed:
            # 가상98과9c의 실제 네 바이트를 각각 확인한다.
            for delta, expected in [(0x98, hit), (0x9c, defense)]:
                matches = [struct.unpack_from('<I', payload, table + delta - start)[0] for start, payload in ranges if start <= table + delta and table + delta + 4 <= start + len(payload)]
                assert matches == [expected], (hex(table), delta, matches, expected)
    # 각 확인된 현재VT의 두 실제 진입을 같은 순서로 직렬화한다.
    return '# 보호10.78 PE의 정적 가상표83행; 실행 관측 아님. SHA256=' + ORIGINAL_SHA256 + '\n' + ''.join(f'{table:08x}\t{hit:08x}\t{defense:08x}\n' for table, hit, defense in observed)


def main():
    """명시 출력 파일에 정적 관측을 쓰거나 기존 동결 자료의 일치를 확인한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--evidence', type=Path)
    args = parser.parse_args()
    expected = capture(args.evidence)
    if args.output.exists():
        assert args.output.read_text(encoding='utf-8') == expected, '기존 동결 입력은 자동으로 덮어쓰지 않는다'
    else:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(expected, encoding='utf-8')
    print(f'원본 정적83행/166DWORD 일치: {args.output}')


if __name__ == '__main__':
    main()
