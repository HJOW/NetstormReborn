"""단독 Node 서버와 dotnetpj 여러 개를 메타맵에 넣고, 참가자마다 다른 UI 단계 파일을 실행한다.

사용법(저장소 루트): python tools/dn_meta_ring_probe.py <새 출력 폴더> <이름>:<끝낼 프레임>:<단계 파일(없으면 빈칸)> ...
  단계 파일은 `프레임<탭>명령<탭>인자`이며 `{D}`는 그 참가자의 결과 폴더로 바뀐다. 메타맵 진입은 약 1,700프레임까지 끝난다.
  800x600 영어 화면에서 먼저 들어온 참가자는 링 좌석이 (295,102)·(325,68), 둘째 참가자는 (203,93)이다.
환경 변수: PORT(기본 18960), GAP(다음 참가자까지 초, 기본 8), LIMIT(최대 초, 기본 420). 실제 창이 뜬다.
2026-12-25 DN 2.467에서 방장 이탈 확인용으로 추가했다.
"""
import sys,os,subprocess,time,json
from pathlib import Path
# 저장소 루트 경로이며 출력 폴더를 인자로 받아 새로 만든다.
R=Path('.').resolve(); out=Path(sys.argv[1]).resolve(); out.mkdir(parents=True)
# 중계 서버가 쓸 TCP 포트이며 PORT 환경 변수로 바꾸고, ps는 참가자 프로세스를 담는다.
port=int(os.environ.get('PORT','18960')); ps={}
# elecpj의 독립 Node 서버를 지정 포트로 띄운 자식 프로세스이다.
srv=subprocess.Popen(['node',str(R/'elecpj/server/netstorm-server.cjs'),'--port',str(port),'--broadcast-port',str(port+1),'--user-data',str(out/'srv')],cwd=R/'elecpj',stdin=subprocess.PIPE,stdout=open(out/'srv.log','wb'),stderr=subprocess.STDOUT)
time.sleep(3)
# 참가자로 실행할 dotnetpj Release 빌드의 실행 파일 경로이다.
exe=R/'dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe'
for i,a in enumerate(sys.argv[2:]): # 인자 하나가 참가자 하나다.
    # 참가자 인자 '이름:프레임수:추가단계파일'을 나누고 그 이름의 출력 폴더를 만든다.
    n,fr,ex=a.split(':',2); d=out/n; d.mkdir()
    # 멀티플레이 접속, 이름 입력, 로컬 서버 검색, OK 클릭으로 이어지는 공통 UI 단계이다.
    st=[(300,'click\tMultiplayer'),(560,'text\t'+n),(580,'key\tenter'),(700,'script-command\ttest-local-server-search,local')]+[(f,'click-if\tOK') for f in range(1000,1700,100)]
    if ex: st+=[(int(l.split('\t',1)[0]),l.split('\t',1)[1].replace('{D}',str(d))) for l in open(ex,encoding='utf8').read().splitlines() if l]
    st.sort(key=lambda r:r[0]); (d/'s.tsv').write_text(''.join(f'{f}\t{x}\n' for f,x in st),encoding='utf8')
    # 참가자 게임을 창 모드와 UI 대본, 전용 사용자 폴더로 실행한다.
    ps[n]=subprocess.Popen([str(exe),'--window','--frames',fr,'--mute-audio','--set',f'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;tracelevel=29;SCREENW=800;SCREENH=600;currentLanguage=english;registeredSubId={7357003+i};rootServerBasePort={port};rootServerBroadcastPort={port+1};gameServerPort={port+99+2*i}','--ui-script',str(d/'s.tsv')],cwd=exe.parent,env=dict(os.environ,NETSTORM_USER_DATA=str(d/'user')),stdout=open(d/'out.log','wb'),stderr=subprocess.STDOUT)
    print(n,ps[n].pid,flush=True); time.sleep(float(os.environ.get('GAP','8')))
(out/'pids.json').write_text(json.dumps({k:v.pid for k,v in ps.items()}))
# 모든 참가자의 종료를 기다릴 마감 시각(LIMIT 초)이다.
end=time.time()+float(os.environ.get('LIMIT','420'))
# 아직 실행 중인 참가자가 있는 동안 마감 시각까지 기다린다.
while any(p.poll() is None for p in ps.values()) and time.time()<end: time.sleep(.5)
# 남은 프로세스를 강제 종료하고 참가자별 종료 코드를 출력한다.
for n,p in ps.items():
    if p.poll() is None: p.kill(); print(n,'강제 종료')
    print(n,'exit',p.wait())
srv.stdin.write(b'stop\n'); srv.stdin.flush()
try: srv.wait(15)
except Exception: srv.kill()
