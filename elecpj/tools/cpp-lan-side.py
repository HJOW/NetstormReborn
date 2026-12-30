# cpppj 한 창을 LAN 대기실 호스트 또는 참가자로 띄우고 신호 파일로 다른 구현(elecpj)과 맞춘다(elecpj/tools/smoke-lan-cross.mjs가 부른다, 2026-12-23 E2962).
# 사용: python -X utf8 cpp_lan_side.py <출력폴더> <host|bot> <lobbyPort> <gamePort>
#   host: 대기실을 열고 start.flag 를 기다려 Start Battle, bot: 참가. 둘 다 전투 진입 뒤 status.json 을 쓰고 quit.flag 를 기다려 종료한다.
import json, sys, time
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))
from cpp_lan_opponent import Peer, battle_ready
# 저장소 루트 경로이며 Netstorm 실행 파일과 originals를 찾는 기준이다.
root = Path(__file__).resolve().parents[2]
# 명령 인수로 받은 출력 폴더, 역할, 대기실 포트, 게임 포트이다.
out, role, lobby, game = Path(sys.argv[1]), sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
out.mkdir(parents=True, exist_ok=True)
# 다른 구현과 진행 단계를 맞추는 상태 파일 경로이다.
status = out / "status.json"
# 현재 진행 단계를 JSON으로 상태 파일에 쓴다.
def write(**kw):
    status.write_text(json.dumps(kw, ensure_ascii=False), encoding="utf8")
# Release 빌드의 cpppj 게임 한 창을 다루는 LAN 상대 객체이다.
peer = Peer(root / "cpppj/build/bin/Release/Netstorm.exe", root / "originals", out, role, lobby, game)
try:
    peer.prepare(); write(stage="lobby")
    if role == "host":
        # host가 시작 신호 파일을 기다리는 제한 시각(120초)이다.
        deadline = time.monotonic() + 120
        # start.flag가 생길 때까지 게임을 진행하며 기다리고 시간이 넘으면 실패한다.
        while not (out / "start.flag").exists():
            if time.monotonic() > deadline: raise TimeoutError("start.flag")
            peer.call("netstorm_wait_frames", frames=30)
        peer.action("click", "Start Battle", 10)
    peer.wait(battle_ready, "battle", seconds=90)
    # 전투 진입 뒤 60프레임씩 네 번 더 진행시킨다.
    for _ in range(4): peer.call("netstorm_wait_frames", frames=60)
    peer.observe("battle"); write(stage="battle")
    # 종료 신호를 기다리는 제한 시각(300초)이다.
    deadline = time.monotonic() + 300
    # quit.flag가 생기거나 제한 시간이 될 때까지 게임을 진행시킨다.
    while not (out / "quit.flag").exists() and time.monotonic() < deadline: peer.call("netstorm_wait_frames", frames=30)
    peer.observe("final"); write(stage="final")
except Exception as error:
    try: peer.observe("failure")
    except Exception: pass
    write(stage="error", error=str(error)[:500])
finally:
    peer.close(); (out / "exit.txt").write_text(str(peer.exit_code))
