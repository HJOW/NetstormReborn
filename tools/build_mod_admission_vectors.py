#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""공통 구성 벡터와 Python struct로 MOD 입장 제어 프레임의 독립 기대값을 만든다."""
import json
from pathlib import Path
import struct

# 저장소 안의 고정 입력과 새 공통 출력만 사용한다.
ROOT = Path(__file__).resolve().parents[1]


def text(value):
    """제한된 진단 문자열의 UTF-8 바이트 길이를 접두어로 쓴다."""
    raw = value.encode('utf-8')
    return struct.pack('<I', len(raw)) + raw


def frame(kind, payload):
    """Native 타입0xfe 밖의 별도 magic과16B 제어 헤더를 만든다."""
    return bytes.fromhex('fffe4e534d4c0100') + struct.pack('<II', kind, len(payload)) + payload


def main():
    """C++ encoder를 실행하지 않고 요청/수락/확인/거부 네 프레임을 고정한다."""
    config = json.loads((ROOT / 'shared/modding/lan-v1/conformance/config-vectors.json').read_text(encoding='utf-8'))['cases'][1]
    wire = bytes.fromhex(config['wireHex'])
    cases = {'hello': frame(1, struct.pack('<III', 42, 12345, 2) + wire), 'welcome': frame(2, struct.pack('<III', 42, 12345, 0) + wire), 'confirm': frame(3, bytes.fromhex(config['sha256']) + struct.pack('<II', 42, 12345)), 'contentReject': frame(4, text('modContentMismatch') + text(config['identities'][0]['id']))}
    value = {'provenance': 'Python struct <I / common config-vectors unicode-observer; independent of C++ admission codec', 'battleId': 42, 'seed': 12345, 'cases': {key: raw.hex() for key, raw in cases.items()}}
    output = ROOT / 'shared/modding/lan-v1/conformance/admission-vectors.json'
    output.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8', newline='\n')
    print(f'{output.relative_to(ROOT)}: {len(cases)} frames')


if __name__ == '__main__':
    main()
