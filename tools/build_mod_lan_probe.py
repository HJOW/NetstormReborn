#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""실제 WB/Acorn 검증기로 TCP 검사 패키지를 정규화해 생성하거나 원문을 대조한다."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess


ROOT = Path(__file__).resolve().parents[1]  # 외부 설치나 사용자 폴더를 탐색하지 않는 저장소 기준이다.
PROBE_PATH = ROOT / "shared/modding/lan-v1/examples/tcp-probe.nsmod.json"  # 이 도구가 생성하는 고정 검사 패키지다.
PROBE_ID = "lan.tcp-probe"  # 양쪽 실제 VM/로그를 구별하는 공통 ASCII 식별자다.
LOG_PREFIX = "lan-tcp-probe "  # 일반 게임 로그와 구별하는 JSON 기록 접두어다.
SOURCE = """// 실제 TCP 참가자의 공개 조회·독립 난수·원래 p 입력을 검사한다.
export default function registerMod(ns) {
    let pending = false; // 한 입력 결과가 오기 전에 같은 키를 다시 예약하지 않는다.
    let accepted = false; // 기존 FIFO가 한 번 수용하면 추가 키 입력을 멈춘다.
    let reported = false; // 실제 소유 사제 선택은 한 번만 기록한다.
    let attempts = 0; // 초기 모달의 입력 차단 재시도를 관찰한다.
    // 호스트가 읽을 수 있는 한 줄 JSON을 실제 사용자 로그에 남긴다.
    function record(value) { ns.log('warn', 'lan-tcp-probe ' + JSON.stringify(value)); }
    // 큐 수용과 실제 선택 효과를 구별하여 현재 공개 선택의 소유자와 TYPE을 기록한다.
    function reportSelection() {
        if (!accepted || reported) return;
        const state = ns.getState(); // 현재 참가자의 공개 소유자 사본이다.
        const selection = ns.getSelection(); // 원래 입력 소비 뒤의 실제 선택 사본이다.
        if (selection && selection.owner === state.localOwner) {
            record({event: 'selection', localOwner: state.localOwner, selection});
            reported = true;
        }
    }
    // seed 자체는 공개 v0에 없으므로 호스트 진단과 대조할 최초 RNG 표본을 남긴다.
    ns.on('sessionStart', () => {
        const state = ns.getState(); // LAN 실행이 고정한 세션의 현재 값이다.
        record({event: 'sessionStart', sessionId: state.sessionId, localOwner: state.localOwner,
            samples: [ns.randomInt(2147483647), ns.randomInt(2147483647), ns.randomInt(2147483647)]});
    });
    // 첫 tick에 p를 한 번 요청하고 초기 로딩 모달이 차단했을 때만 다음 tick에 재시도한다.
    ns.on('tick', () => {
        reportSelection();
        if (accepted || pending) return;
        pending = true;
        attempts += 1;
        ns.commands.selectPriest();
        record({event: 'request', key: 'p', attempt: attempts});
    });
    // 결과가 수용됐어도 실제 선택은 별도 조회로 확인하고 다른 거부는 검사 실패로 보존한다.
    ns.on('commandResult', event => {
        record({event: 'commandResult', results: event.results});
        pending = false;
        const result = event.results[0]; // 한 사건에서 요청한 유일한 p 명령의 결과다.
        if (event.results.length !== 1 || !result) throw new Error('tcp-probe-result-count');
        if (result.status === 'queued') accepted = true;
        else if (result.code !== 'inputBlocked') throw new Error('tcp-probe-input-' + result.code);
        reportSelection();
    });
}
"""  # 생성할 guest 원문이며 이 Python/검증기는 이를 실행하지 않는다.
NORMALIZE = """// 저장소의 실제 WB 검증기와 고정 Acorn만 불러오고 guest는 평가하지 않는다.
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
const root = process.argv[1]; // Python이 고정한 현재 저장소 경로다.
const { readModPackage } = await import(pathToFileURL(resolve(root, 'webpj/www/modding/mod-package.js')));
const { parse, version } = await import(pathToFileURL(resolve(root, 'cpppj/third_party/acorn/acorn.mjs')));
if (version !== '8.19.0') throw new Error('고정 Acorn 버전 불일치');
const pkg = readModPackage(readFileSync(0), { parse }); // UTF-8와 모든 정적 모듈을 함께 검사한다.
process.stdout.write(JSON.stringify(pkg)); // WB가 정의한 필드/모듈 순서의 정확한 정규화 원문이다.
"""  # shell 문자열 대신 Node 인자 하나로 전달하는 고정 검증 코드다.


def normalize_package(package):
    """검사 패키지를 실제 WB/Acorn에 전달하고 guest 비실행 정규화 원문만 반환한다."""
    node = shutil.which("node")  # --mod-probe/생성 검사에서만 필요한 신뢰 구문 분석 호스트다.
    if not node:
        raise RuntimeError("TCP 모드 패키지 검증에는 Node.js가 필요합니다")
    result = subprocess.run([node, "--input-type=module", "-e", NORMALIZE, str(ROOT)],
                            input=json.dumps(package, ensure_ascii=False).encode("utf8"),
                            stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=30, check=False)
    if result.returncode:
        raise RuntimeError("WB TCP 모드 패키지 검증 실패: " + result.stderr.decode("utf8", errors="replace"))
    return result.stdout.decode("utf8", errors="strict")


def normalized_probe():
    """고정 선언/원문을 실제 WB 검증기에 전달하여 UTF-8 정규화 문자열을 반환한다."""
    package = dict(format="netstorm-mod-package", formatVersion=1,
                   manifest=dict(id=PROBE_ID, name="실제 TCP 모드 입력 검사", version="1.0.0",
                                 apiVersion="0.1.0", entry="main.js",
                                 description="LAN의 같은 구성·초기 난수와 각 참가자의 실제 사제 선택을 검사합니다."),
                   modules={"main.js": SOURCE})  # WB 출력이 정규화 기준이며 새 불일치 도구도 같은 검증기를 사용한다.
    return normalize_package(package)


def load_probe_fixture():
    """저장된 고정 fixture가 실제 WB 재검증 결과와 정확히 같은지 확인하고 사본을 반환한다."""
    normalized = normalized_probe()  # Python의 JSON 필드 순서를 정규화로 가정하지 않는다.
    # 체크아웃 줄바꿈(core.autocrlf)이 CRLF로 바꿔 놓아도 같은 원문으로 본다. 내용 바이트는 그대로 비교한다. (2026-12-23 E2973: Windows 체크아웃에서 시작 전 실패하던 문제)
    if PROBE_PATH.read_bytes().replace(b"\r\n", b"\n") != (normalized + "\n").encode("utf8"):
        raise RuntimeError("TCP 모드 fixture가 WB 정규화/생성 원문과 다릅니다: " + str(PROBE_PATH))
    return normalized, json.loads(normalized)


def main():
    """기본 호출은 고정 파일 하나만 생성하고 --check는 어떤 패키지도 쓰지 않는다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="저장한 패키지의 WB 정규화 원문이 같은지 검사")
    args = parser.parse_args()
    normalized = normalized_probe()
    image = (normalized + "\n").encode("utf8")  # 파일 끝 개행은 패키지 내용 SHA-256에 포함하지 않는다.
    if args.check:
        if PROBE_PATH.read_bytes() != image:
            raise RuntimeError("TCP 모드 fixture 재생성이 필요합니다: " + str(PROBE_PATH))
    else:
        PROBE_PATH.parent.mkdir(parents=True, exist_ok=True)
        PROBE_PATH.write_bytes(image)
    print(json.dumps(dict(path=str(PROBE_PATH), bytes=len(normalized.encode("utf8")),
                          sha256=hashlib.sha256(normalized.encode("utf8")).hexdigest(),
                          normalization="WB readModPackage + Acorn 8.19.0", checked=args.check), ensure_ascii=False))


if __name__ == "__main__":
    main()
