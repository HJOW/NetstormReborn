"""cpppj와 dotnetpj를 800×600으로 같은 LAN 전투에 넣고, 단계 파일로 두 화면을 나란히 조작·촬영한다.

사용법(저장소 루트에서): python tools/cpp_dn_lan_compare.py <새 출력 폴더> <단계.py> [dn]
  셋째 인자가 dn이면 dotnetpj가 주최하고, 없으면 cpppj가 주최한다.
단계 파일은 다음 이름을 그대로 쓰는 Python 조각이다.
  cpp.action('click','screen:105,8',12)  cpp.action('esc','',15)  cpp.observe('이름')
  dn.send('5\\tclick\\tscreen:105,8')      dn.send('3\\tesc')      dn.shot('이름')
화면은 <출력 폴더>/{host|bot}/*.png(cpppj)와 <출력 폴더>/dn/*.png에 남는다. 실제 창 두 개가 뜬다.
2026-12-25 DN 2.466에서 추가했다.
"""
import sys,time,subprocess,os
from pathlib import Path
sys.path.insert(0,'tools')
import cpp_lan_opponent as O, cpp_dn_lan_mods as M
# 가로채기 전의 원래 subprocess.Popen이다.
real=subprocess.Popen
class P(real):
    """두 게임의 창 크기만 800×600으로 바꿔 실행한다."""
    # 실행 인수의 화면 크기를 800×600으로 바꿔 원래 Popen을 호출한다.
    def __init__(s,a,*k,**w):
        if isinstance(a,list): a=[x.replace('SCREENW=1024;SCREENH=768','SCREENW=800;SCREENH=600') if isinstance(x,str) else x for x in a]
        super().__init__(a,*k,**w)
# subprocess.Popen을 화면 크기를 바꾸는 클래스로 교체한다.
subprocess.Popen=P
def prepare(self):
    """cpppj를 이름 입력·개인 Fort·LAN 대기실까지 진행한다."""
    self.request("initialize", dict(protocolVersion="2025-06-18", capabilities={}, clientInfo=dict(name="lan-opponent", version="1")))
    self.wait(lambda t: "phase\t0\n" in t, "메인 메뉴"); self.action("click","Multiplayer",30)
    self.action("text","LocalHost" if self.role=="host" else "OpponentBot"); self.action("click","screen:370,335",15)
    self.observe("fort")
    if getattr(M,'FORT',None): M.FORT(self)
    self.action("click","screen:40,579"); self.action("click","Host Local Battle" if self.role=="host" else "Join Local Battle",12)
# 상대 봇의 prepare를 LAN 전투 화면으로 들어가는 함수로 바꾼다.
O.Peer.prepare=prepare
# 결과 폴더를 새로 만들며, 이미 있으면 실패한다.
out=Path(sys.argv[1]).resolve(); out.mkdir(parents=True)
# 셋째 인수가 dn이면 dotnetpj 쪽이 방장이 된다.
dn_host=len(sys.argv)>3 and sys.argv[3]=='dn'
# 두 게임을 같은 LAN 전투에 넣고 조작 객체를 받는다.
cpp,dn=M.enter(out,dn_host,None,None)
try:
    exec(open(sys.argv[2],encoding='utf8').read())
except Exception as e:
    print('오류',repr(e)); cpp.observe('err'); dn.shot('err')
finally:
    print('exit',dn.close(),(cpp.close(),cpp.exit_code)[1])
