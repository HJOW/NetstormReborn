"""공통 LAN 구성/WB 정규화 사본으로 별도 복구 자료의 독립 이진 벡터를 만든다."""
from pathlib import Path
import argparse
import hashlib
import json
import struct

ROOT = Path(__file__).resolve().parent.parent  # 원본/사용자 저장 파일을 읽거나 수정하지 않는 저장소 루트다.
TARGET = ROOT / "cpppj/tests/fixtures/lan-recovery-capsule-v1.json"  # Native976B와 별개인 새 형식의 정적 입력이다.


def number(value):
    """호스트 정렬/부호와 독립인 little endian DWORD를 만든다."""
    return struct.pack("<I", value)


def text(value):
    """문자 수 대신 정확 UTF-8 바이트 길이를 앞에 쓴다."""
    data = value.encode("utf-8")
    return number(len(data)) + data


def capsule(config, battle, seed, routes, faults):
    """명세 순서로 자료를 만들고 전체 본문 SHA256을 덧붙인다."""
    packages = sorted(config["normalizedPackages"], key=lambda value: json.loads(value)["manifest"]["id"])
    data = b"NSLCAP01" + number(1) + number(battle) + number(bool(packages)) + number(seed) + number(len(routes))
    for subscriber, port in sorted(routes):  # 불변 목록은 subscriber 오름차순이다.
        data += number(subscriber) + number(port)
    wire = bytes.fromhex(config["wireHex"])
    data += number(len(wire)) + wire + number(len(packages))
    for package in packages:  # 원문을 다시 JSON 직렬화하지 않아 WB 정규화 바이트를 보존한다.
        data += text(package)
    data += number(len(faults))
    for fault in sorted(faults):  # 로컬 오류 중지는 구성 목록과 독립인 정렬 ID 목록이다.
        data += text(fault)
    return data + hashlib.sha256(data).digest()


def build():
    """기존 독립 구성 벡터를 재사용하고 guest/신뢰 JS를 실행하지 않는다."""
    configs = json.loads((ROOT / "shared/modding/lan-v1/conformance/config-vectors.json").read_text(encoding="utf-8"))["cases"]
    cases = []
    for index, config in enumerate(configs):  # 빈/유니코드/둘/최대8개를 모두 고정한다.
        routes = [(0x610002, 16801), (0x610001, 16799)] if index != 3 else [(i + 1, 65535 if i == 7 else i + 1) for i in range(8)]
        identities = sorted(json.loads(package)["manifest"]["id"] for package in config["normalizedPackages"])
        faults = identities[::2]
        battle, seed = 0x10203040 + index, 0 if index < 2 else 0xFFFFFFFF
        wire = capsule(config, battle, seed, routes, faults)
        cases.append(dict(name=config["name"], configCase=index, battleId=battle, seed=seed, routes=[dict(subscriber=s, port=p) for s, p in sorted(routes)], faultedIds=faults, wireHex=wire.hex(), sha256=hashlib.sha256(wire).hexdigest()))
    return json.dumps(dict(format="NSLCAP01/v1", provenance="Python struct/hashlib + independent Mod LAN config vectors/WB normalization; created before C++ codec", cases=cases), ensure_ascii=False, indent=2) + "\n"


def main():
    """기본은 새 벡터를 생성하며 --check는 바이트 동일성만 검사한다."""
    parser = argparse.ArgumentParser()
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    content = build()
    if args.check:
        if TARGET.read_text(encoding="utf-8") != content:
            raise SystemExit("복구 자료 벡터가 생성 규칙과 다릅니다.")
    else:
        TARGET.write_text(content, encoding="utf-8", newline="\n")
    print(json.dumps(dict(path=str(TARGET), cases=4, checked=args.check), ensure_ascii=False))


if __name__ == "__main__":
    main()
