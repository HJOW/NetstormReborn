#!/usr/bin/env python3
"""cpppj 방장 한 창과 dotnetpj 참가자 두 창을 같은 LAN 전투에 넣고, 단계 파일로 셋을 함께 조작·촬영한다.

사용법(저장소 루트에서): python tools/cpp_dn_lan_three.py <새 출력 폴더> [단계.py]
단계 파일은 다음 이름을 그대로 쓰는 Python 조각이다. 생략하면 기본 단계(동맹 세 번 → 동맹 승리)를 실행한다.
  cpp.action('click','Yes',10)   a.send('5\\tcommand\\t0x020000fb,3')   b.send('5\\tclick\\tYes')   shots('이름')
번호는 cpp=1, a(Alpha)=2, b(Bravo)=3이다. 화면은 <출력 폴더>/{host|dnA|dnB}/이름.png에 남는다.
실제 창 세 개를 띄우므로 AGENTS.md의 실행 허용 범위에서만 쓴다. 2026-12-25 DN-GMENU-1b(제3자 동맹 안내)에서 추가했다.
"""
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent  # 도구 폴더다.
sys.path.insert(0, str(ROOT))
# 두 명용 도구의 앞부분(창 크기·cpppj 준비 절차·모듈 이름 M)을 그대로 쓴다.
exec((ROOT / "cpp_dn_lan_compare.py").read_text(encoding="utf8").split("out=Path(")[0])

DEFAULT_STEPS = r"""
a.send('5\tcommand\t0x020000fb,3'); time.sleep(3); shots('ab-asked')
b.send('5\tclick\tYes'); time.sleep(2.5); shots('ab-done')
time.sleep(12); a.send('5\tcommand\t0x020000fb,1'); time.sleep(3)
cpp.action('click','Yes',10); time.sleep(2.5); shots('ah-done')
time.sleep(12); b.send('5\tcommand\t0x020000fb,1'); time.sleep(3)
cpp.action('click','Yes',10); time.sleep(3); shots('all-allied')
"""  # 두 참가자의 동맹, 참가자와 방장의 동맹, 나머지 한 쌍의 동맹 순서다.


def lobby(peer, name):
    """참가자를 이름 입력에서 LAN 대기실 참가까지 진행한다."""
    peer.send("5\tesc", "30\tesc")
    time.sleep(3)
    peer.send("5\tclick\tscreen:362,264")
    time.sleep(3)
    peer.send("5\ttext\t" + name, "20\tclick\tscreen:370,335", "40\tclick\tscreen:40,579")
    time.sleep(4)
    peer.send("5\tclick\t#row:1")
    time.sleep(4)


out = Path(sys.argv[1]).resolve()  # 새 출력 폴더다. 이미 있으면 실패한다.
out.mkdir(parents=True)
cpp = a = b = None  # 방장과 두 참가자다. 실패해도 띄운 것만 닫는다.


def shots(name):
    """세 화면을 같은 이름으로 남긴다."""
    cpp.observe(name)
    a.shot(name)
    b.shot(name)
    print("화면", name, flush=True)


failed = False  # 오류가 있으면 종료 코드 1로 알린다.
try:
    # cpppj 창을 방장 역할로 띄운다.
    cpp = M.cpp_peer(out, "host", None)
    cpp.prepare()
    # 첫 번째 dotnetpj 참가자 창을 띄운다.
    a = M.DnPeer(out, "dnA", port=16825)
    lobby(a, "Alpha")
    cpp.wait(lambda text: "Alpha" in text, "Alpha의 참가")
    # 두 번째 dotnetpj 참가자 창을 다른 포트로 띄운다.
    b = M.DnPeer(out, "dnB", port=16827)
    lobby(b, "Bravo")
    cpp.wait(lambda text: "Bravo" in text, "Bravo의 참가")
    cpp.action("click", "Start Battle", 10)
    cpp.wait(M.battle_ready, "전투 로그인", seconds=60)
    time.sleep(8)
    shots("start")
    exec(Path(sys.argv[2]).read_text(encoding="utf8") if len(sys.argv) > 2 else DEFAULT_STEPS)
except Exception as error:
    # 단계 실행 중 오류가 났음을 기억해 종료 코드를 1로 만든다.
    failed = True
    print("오류", repr(error))
finally:
    # 나중에 띄운 것부터 정상 종료를 청한다.
    for peer in (b, a, cpp):
        if peer is not None:
            print("종료", peer.output.name, peer.close(), getattr(peer, "exit_code", None))
sys.exit(1 if failed else 0)
