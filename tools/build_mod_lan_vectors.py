#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""기존 WB 정규화 원문과 Python hashlib/struct로 독립 LAN 구성 벡터를 만든다."""
import hashlib
import json
from pathlib import Path
import struct

# 현재 스크립트가 소속된 저장소만 읽고 공통 새 벡터 파일 하나를 쓴다.
ROOT = Path(__file__).resolve().parents[1]


def text(value):
    """문자 수 대신 UTF-8 바이트 수를 little endian 접두어로 기록한다."""
    data = value.encode('utf-8')
    return struct.pack('<I', len(data)) + data


def vector(name, packages, api, math, contract):
    """C++ 구현을 실행하지 않고 공통 명세의 본문/해시/전송 바이트를 만든다."""
    identities = []
    # 실제 WB 원문의 전체 바이트를 해시하고 선언의 정확한 ID/버전을 추출한다.
    for source in packages:
        manifest = json.loads(source)['manifest']
        identities.append({'id': manifest['id'], 'version': manifest['version'], 'sha256': hashlib.sha256(source.encode('utf-8')).hexdigest()})
    identities.sort(key=lambda value: value['id'])
    runtime = hashlib.sha256(text('NetStorm MOD runtime 1') + text(api) + text(math)).digest() if packages else bytes(32)
    wire = encode(identities, runtime, contract)
    return {'name': name, 'normalizedPackages': packages, 'identities': identities, 'runtimeSha256': runtime.hex(), 'sha256': wire[-32:].hex(), 'wireHex': wire.hex()}


def encode(identities, runtime, contract):
    """선언 순서를 바꾸지 않고 본문과 올바른 digest를 결합한다. 거부 벡터도 이 함수를 쓴다."""
    body = bytes.fromhex(contract['magicHex']) + struct.pack('<I', contract['version'])
    body += text(contract['apiVersion']) + text(contract['mathProfile']) + text(contract['execution']) + runtime + struct.pack('<I', len(identities))
    # 이름·버전은 길이 접두어이며32B 해시는 hex 글자 자체를 전송하지 않는다.
    for identity in identities:
        body += text(identity['id']) + text(identity['version']) + bytes.fromhex(identity['sha256'])
    digest = hashlib.sha256(body).digest()
    return body + digest


def main():
    """고정 자산의 해시와 WB 정규화 자료 출처를 함께 기록한다."""
    contract = json.loads((ROOT / 'shared/modding/lan-v1/contract.json').read_text(encoding='utf-8'))
    original = json.loads((ROOT / 'cpppj/tests/fixtures/mod-package-normalization-web-20261129.json').read_text(encoding='utf-8'))
    api = (ROOT / 'cpppj/assets/modding/v0/mod-api.js').read_bytes().decode('utf-8')
    math = (ROOT / 'cpppj/assets/modding/v0/mod-math.js').read_bytes().decode('utf-8')
    packages = [case['normalized'] for case in original['cases']]
    eight = []
    # 최대 개수 사례는 실제 WB observer의 id만 바꾸고 원문 필드 순서를 유지한다.
    for index in range(8):
        package = json.loads(packages[0])
        package['manifest']['id'] = f'lan.mod{index + 1}'
        eight.append(json.dumps(package, ensure_ascii=False, separators=(',', ':')))
    cases = [vector('empty-no-assets', [], '', '', contract), vector('unicode-observer', packages[:1], api, math, contract), vector('two-reversed-input', list(reversed(packages)), api, math, contract), vector('maximum-eight', list(reversed(eight)), api, math, contract)]
    invalid = []
    # 본문 digest가 맞아도 선언 순서/어휘/개수/프로필이 잘못되면 수신을 거부해야 한다.
    for name, identities in [('reverse-order', list(reversed(cases[2]['identities']))), ('duplicate-id', [cases[1]['identities'][0]] * 2), ('nine-mods', cases[3]['identities'] + [{'id': 'lan.mod9', 'version': '1.0.0', 'sha256': '0' * 64}])]:
        invalid.append({'name': name, 'wireHex': encode(identities, bytes.fromhex(cases[1]['runtimeSha256']), contract).hex()})
    # 길이 접두어가 유효한 잘못된 문자열을 만들어 해시 검사만으로 통과시키지 않는다.
    for field, values in [('id', ['Upper', 'a..b', 'a-', 'a\n', 'a' * 65]), ('version', ['01.0.0', '1.0', '1.0.0\n', '1.0.0.0', '1' * 33])]:
        # 잘못된 형식의 id와 version 값마다 실패해야 할 벡터를 만든다.
        for value in values:
            identity = dict(cases[1]['identities'][0])
            identity[field] = value
            invalid.append({'name': f'invalid-{field}-{value!r}', 'wireHex': encode([identity], bytes.fromhex(cases[1]['runtimeSha256']), contract).hex()})
    # 지원하지 않는 프로필과 빈 구성의 비정규 실행 자료 해시도 digest를 다시 계산한다.
    for field in ['apiVersion', 'mathProfile', 'execution']:
        changed = dict(contract)
        changed[field] += '-other'
        invalid.append({'name': f'unsupported-{field}', 'wireHex': encode([], bytes(32), changed).hex()})
    invalid.append({'name': 'empty-with-runtime', 'wireHex': encode([], bytes([1]) * 32, contract).hex()})
    # 빈 입력·ASCII·NUL 포함·한국어의 실제 바이트를 독립 해시값으로 만든다.
    hash_vectors = [{'text': value, 'sha256': hashlib.sha256(value.encode('utf-8')).hexdigest()} for value in ['', 'abc', 'a\0b', '한글 원문\n끝']]
    result = {'provenance': {'normalization': original['provenance'], 'maximumCase': 'WB observer clone; only manifest.id replaced; insertion order retained', 'hashAndWire': 'Python hashlib.sha256 + struct.pack <I, independent of C++ encoder', 'apiSha256': hashlib.sha256(api.encode('utf-8')).hexdigest(), 'mathSha256': hashlib.sha256(math.encode('utf-8')).hexdigest()}, 'hashVectors': hash_vectors, 'cases': cases, 'invalid': invalid}
    output = ROOT / 'shared/modding/lan-v1/conformance/config-vectors.json'
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8', newline='\n')
    print(f'{output.relative_to(ROOT)}: {len(cases)} vectors')


if __name__ == '__main__':
    main()
