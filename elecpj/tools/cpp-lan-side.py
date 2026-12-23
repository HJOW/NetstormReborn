# cpppj 한 창을 LAN 대기실 호스트 또는 참가자로 띄우고 신호 파일로 다른 구현(elecpj)과 맞춘다(elecpj/tools/smoke-lan-cross.mjs가 부른다, 2026-12-23 E2962).
# 사용: python -X utf8 cpp_lan_side.py <출력폴더> <host|bot> <lobbyPort> <gamePort>
#   host: 대기실을 열고 start.flag 를 기다려 Start Battle, bot: 참가. 둘 다 전투 진입 뒤 status.json 을 쓰고 quit.flag 를 기다려 종료한다.
import json, sys, time
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))
from cpp_lan_opponent import Peer, battle_ready
root = Path(__file__).resolve().parents[2]
out, role, lobby, game = Path(sys.argv[1]), sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
out.mkdir(parents=True, exist_ok=True)
status = out / "status.json"
def write(**kw):
    status.write_text(json.dumps(kw, ensure_ascii=False), encoding="utf8")
peer = Peer(root / "cpppj/build/bin/Release/Netstorm.exe", root / "originals", out, role, lobby, game)
try:
    peer.prepare(); write(stage="lobby")
    if role == "host":
        deadline = time.monotonic() + 120
        while not (out / "start.flag").exists():
            if time.monotonic() > deadline: raise TimeoutError("start.flag")
            peer.call("netstorm_wait_frames", frames=30)
        peer.action("click", "Start Battle", 10)
    peer.wait(battle_ready, "battle", seconds=90)
    for _ in range(4): peer.call("netstorm_wait_frames", frames=60)
    peer.observe("battle"); write(stage="battle")
    deadline = time.monotonic() + 300
    while not (out / "quit.flag").exists() and time.monotonic() < deadline: peer.call("netstorm_wait_frames", frames=30)
    peer.observe("final"); write(stage="final")
except Exception as error:
    try: peer.observe("failure")
    except Exception: pass
    write(stage="error", error=str(error)[:500])
finally:
    peer.close(); (out / "exit.txt").write_text(str(peer.exit_code))
