#!/usr/bin/env python3
"""패킷/저장을 조작하지 않고 실제 유효 패키지와 신뢰 자산 차이를 만든다."""
import copy
import hashlib
import json
from pathlib import Path
import shutil

from build_mod_lan_probe import ROOT, load_probe_fixture, normalize_package
from cpp_lan_opponent import mod_probe_config, mod_runtime_assets

KINDS = ("list", "version", "content", "runtime")  # 공통 명세의 네 불일치를 독립적으로 재현한다.
CODES = dict(list="modListMismatch", version="modVersionMismatch", content="modContentMismatch", runtime="modRuntimeMismatch")  # 실제 거부가 반환해야 할 고정 코드다.


def variant_package(base, kind):
    """한 입력 차이만 만든 뒤 WB/Acorn이 정규화한 실제 패키지를 반환한다."""
    if kind not in KINDS:
        raise ValueError("지원하지 않는 불일치 종류")
    normalized, original = base
    package = copy.deepcopy(original)  # 기본 고정 예제와 저장소 파일은 변경하지 않는다.
    if kind == "list":
        package["manifest"]["id"] = "lan.tcp-other"
    elif kind == "version":
        package["manifest"]["version"] = "2.0.0"
    elif kind == "content":
        package["modules"]["main.js"] += "\n// 실제 원문 차이만 만들며 동작은 같은 검사 패키지다.\n"
    else:
        return normalized, package  # runtime은 패키지가 완전히 같고 별도 설치의 API만 다르다.
    value = normalize_package(package)  # 해시나 AST를 수동으로 꾸미지 않는다.
    return value, json.loads(value)


def copy_runtime(exe, output):
    """새 실행 폴더에 같은 EXE/DLL/글꼴·신뢰 자산을 복사한 뒤 API 주석만 추가한다."""
    output.mkdir(exist_ok=False)
    installed = output / "Netstorm.exe"  # 실제 실행 파일 이름을 유지한다.
    shutil.copy2(exe, installed)
    for path in sorted(exe.parent.glob("*.dll")):  # 같은 제품 디코더 등 옆 DLL만 복사한다.
        shutil.copy2(path, output / path.name)
    assets = mod_runtime_assets(exe)  # C++가 선택하는 실제 개발/배포 자산 경로다.
    target = output / "modding" / "v0"
    target.mkdir(parents=True)
    for name in ("mod-api.js", "mod-math.js", "mod-package.js"):  # 실행/정적 검증에 필요한 원문을 그대로 복사한다.
        shutil.copy2(assets / name, target / name)
    parser = assets / "acorn.mjs"  # 배포판은 옆 parser를 그대로 사용한다.
    if not parser.exists():
        if assets != ROOT / "cpppj/assets/modding/v0":
            raise RuntimeError("해당 실행 폴더에 고정 parser가 없습니다")
        parser = ROOT / "cpppj/third_party/acorn/acorn.mjs"  # 개발 fallback과 같은 원문이다.
    shutil.copy2(parser, target / "acorn.mjs")
    fonts = exe.parent / "fonts"  # 별도 글꼴 디렉토리를 유지하여 실제 실행 조건을 맞춘다.
    if not fonts.exists():
        fonts = ROOT / "fonts"
    shutil.copytree(fonts, output / "fonts")
    api = target / "mod-api.js"  # 원본/개발 자산을 수정하지 않고 이 새 복사본만 바꾼다.
    api.write_bytes(api.read_bytes() + "\n// 같은 동작의 실제 신뢰 실행 자료 차이를 검사한다.\n".encode("utf8"))
    if hashlib.sha256(installed.read_bytes()).digest() != hashlib.sha256(exe.read_bytes()).digest():
        raise AssertionError("불일치 검사 복사본의 실행 파일이 달라졌습니다")
    return installed


def prepare_case(exe, output, kind):
    """실제 설치 입력과 독립 Python 구성 벡터가 의도한 한 종류 차이인지 확인한다."""
    base = load_probe_fixture()  # 기본 A도 실제 WB 재검증 결과를 쓴다.
    other = variant_package(base, kind)
    other_exe = copy_runtime(exe, output / "runtime") if kind == "runtime" else exe
    a, b = mod_probe_config(exe, base[0]), mod_probe_config(other_exe, other[0])  # 실제 API/수학 원문을 읽어 계산한다.
    left, right = a["identities"][0], b["identities"][0]
    if kind == "list":
        valid = left["id"] != right["id"] and left["version"] == right["version"] and a["runtimeSha256"] == b["runtimeSha256"]
    elif kind == "version":
        valid = left["id"] == right["id"] and left["version"] != right["version"] and a["runtimeSha256"] == b["runtimeSha256"]
    elif kind == "content":
        valid = left["id"] == right["id"] and left["version"] == right["version"] and left["sha256"] != right["sha256"] and a["runtimeSha256"] == b["runtimeSha256"]
    else:
        valid = left == right and a["runtimeSha256"] != b["runtimeSha256"] and base[0] == other[0]
    if not valid or a["sha256"] == b["sha256"]:
        raise AssertionError("실제 패키지/신뢰 자산이 의도한 불일치를 만들지 못했습니다")
    evidence = dict(kind=kind, code=CODES[kind], a=a, b=b, exeSha256=hashlib.sha256(exe.read_bytes()).hexdigest(), otherExe=str(other_exe))
    (output / "fixture.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
    return base, other, other_exe, evidence
