"""실제 C++ 세 창의 지정 LAN 프레임 구간에서 시각 호출 스택을 읽기만 한다.

사용: python -X utf8 elecpj/tools/capture-cpp-lan-callers.py --exe <관측 실행본>
      --game <게임 자료> --output <extracted 하위 새 폴더>
실제 창은 AGENTS.md의 실행 확인/호스트 예외 규칙을 따른다.
"""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path

# 기존 세 역할의 실제 MCP/창/포트/입력·종료 장치만 재사용한다.
REPOSITORY = Path(__file__).resolve().parents[2]
SPEC = importlib.util.spec_from_file_location("cpp_lan_scene", Path(__file__).with_name("capture-cpp-lan-scene.py"))
SCENE = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(SCENE)


def main():
    """선택한 구간의 실제 관측과 정상 종료·원시 파일 해시를 새 출력에 보존한다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 명시 경로/선택값만 사용한다.
    parser.add_argument("--exe", type=Path, required=True)
    parser.add_argument("--game", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--frame", type=int, default=72)
    parser.add_argument("--state", type=int, default=6)
    parser.add_argument("--phase", type=int, choices=(0, 2), default=0)
    args = parser.parse_args()
    if args.frame < 1 or not 1 <= args.state <= 43:
        parser.error("양의 프레임과1..43 Native 상태가 필요합니다")
    args.exe, args.game, args.output = args.exe.resolve(strict=True), args.game.resolve(strict=True), args.output.resolve()
    allowed = (REPOSITORY / "extracted").resolve()  # 실제 사용자/원본 경로를 출력으로 사용하지 않는다.
    if not args.output.is_relative_to(allowed) or args.output == allowed:
        parser.error("출력은 저장소 extracted 하위 새 폴더여야 합니다")
    args.output.mkdir(parents=True, exist_ok=False)
    selection = {"state": args.state, "frame": args.frame, "phase": args.phase}  # 실제 자식 환경과 결과의 같은 선택값이다.
    environment = {"NETSTORM_CALLERS_STATE": str(args.state), "NETSTORM_CALLERS_FRAME": str(args.frame), "NETSTORM_CALLERS_PHASE": str(args.phase), "NETSTORM_CALLERS_LIMIT": None}
    previous = {key: os.environ.get(key) for key in environment}  # 이 Python 호출 밖의 설정은 변경하지 않는다.
    peers, result = [], {"passed": False, "selection": selection, "exeSha256": hashlib.sha256(args.exe.read_bytes()).hexdigest()}
    try:
        for key, value in environment.items():  # 세 역할 모두 같은 관측 구간만 선택하고 게임 값을 쓰지 않는다.
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        ports = SCENE.choose_ports(4)
        result["ports"] = ports
        for index in range(3):  # 실제 Host를 먼저 열고 두 고유 Join을 순서대로 준비한다.
            peer = SCENE.ScenePeer(args.exe, args.game, args.output, index, ports[0], ports[index + 1])
            peers.append(peer)
            peer.prepare()
            peer.observe("callers")
        result["passed"] = True
    except Exception as error:
        result["failure"] = repr(error)
    finally:
        for key, value in previous.items():  # 실패해도 호출 전 환경으로 복원한다.
            if value is None:
                os.environ.pop(key, None)
            else:
                os.environ[key] = value
        for peer in reversed(peers):  # 이 도구가 만든 PID만 정상 종료하며 이전 실행에는 손대지 않는다.
            try:
                peer.close()
            except Exception as error:
                result.setdefault("closeErrors", []).append({"role": peer.role, "error": repr(error)})
        result["exitCodes"] = {peer.role: peer.exit_code for peer in peers}
        result["callers"] = {}
        for peer in peers:  # 정상 마감한 실제 원시 관측만 성공으로 인정한다.
            source = peer.user / "Diagnostics" / "lan-title-callers.tsv"
            if not source.exists():
                result["passed"] = False
                continue
            data = source.read_bytes()
            lines = data.decode("utf8").splitlines()
            valid = bool(lines and lines[-1].startswith("end\t"))
            result["callers"][peer.role] = {"bytes": len(data), "sha256": hashlib.sha256(data).hexdigest(), "closed": valid}
            result["passed"] = result["passed"] and valid
        result["passed"] = result["passed"] and len(peers) == 3 and all(peer.exit_code == 0 for peer in peers) and not result.get("closeErrors")
        (args.output / "result.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
        print(json.dumps(result, ensure_ascii=False))
    return 0 if result["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
