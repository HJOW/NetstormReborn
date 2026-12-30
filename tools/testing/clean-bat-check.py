"""extracted 아래에 가짜 저장소를 만들어 clean.bat의 다섯 대상을 실제로 지워 보고, 남아야 할 것이 남는지 확인한다.

사용: python -X utf8 tools/testing/clean-bat-check.py [-v]
진짜 저장소의 파일은 지우지 않는다. clean.bat이나 tools/clean-outputs.ps1을 고치면 반드시 다시 돌린다. (2026-12-30 신규)
"""
import os,shutil,subprocess,zipfile,sys,stat
from pathlib import Path
R=Path(__file__).resolve().parents[2];T=R/'extracted/clean-bat-check/정리 시험 폴더'  # 진짜 저장소 루트와 가짜 저장소 루트다.
def rm(p):
    """시험 폴더를 지운다. 연결 폴더는 따라가지 않는다."""
    if p.exists(): subprocess.run(['cmd','/c','rd','/s','/q','\\\\?\\'+str(p)],check=True)
def w(rel,data=b'x'*10):
    """상대 경로에 작은 파일을 만들고 그 경로를 돌려준다."""
    p=T/rel;p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(data);return p
def z(rel,names):
    """주어진 이름들이 든 1MB 넘는 압축 파일을 만든다."""
    p=T/rel;p.parent.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(p,'w') as f:
        for n in names: f.writestr(n,'x')
        f.writestr('pad.bin' if '/' not in names[0] or not names[0].startswith('N') else names[0].split('/')[0]+'/pad.bin',os.urandom(1100000))
CP='NetstormReborn-cpppj/'  # cpppj 배포판을 감싼 폴더 이름이다.
def build():
    """지울 것과 남을 것을 섞은 가짜 저장소를 새로 만든다."""
    rm(T);(T/'tools').mkdir(parents=True);shutil.copy(R/'clean.bat',T);shutil.copy(R/'tools/clean-outputs.ps1',T/'tools')
    for n in ('dist/새 배포.zip','dist/;semi.zip','dist/풀린 것/안/a.txt','dist/!bang & x%.txt'): w(n)
    os.chmod(w('dist/ro.txt'),stat.S_IREAD)
    # 지울 것: 배포판
    z('extracted/cp1.zip',[CP+'Netstorm.exe',CP+'BUILD_INFO.txt',CP+'LICENSE.txt']);z('extracted/깊은 곳/a/el.zip',['Netstorm.exe','resources.pak','LICENSE-Netstorm.txt','resources\\app\\main.js']);z('extracted/src.zip',['AGENTS.md','dotnetpj/package-source-dotnetpj.ps1']);z('extracted/w.zip',['index.html','LICENSE-Netstorm.txt','dist/netstorm.bundle.js'])
    for n in ('Netstorm.exe','BUILD_INFO.txt','LICENSE.txt','game/a.dat'): w('extracted/run1/NetstormReborn-cpppj/'+n)
    w('extracted/run1/report.json');w('elecpj/out/packages/build-AAA/Netstorm-win32-x64/half.txt');w('elecpj/out/keep.log')
    # 지울 것: .NET 산출물
    w('extracted/dn-artifacts/bin/Netstorm.Core/x.dll');w('extracted/dn-artifacts/obj/Netstorm.Core/x.obj');w('extracted/dn-artifacts/결과.trx')
    w('extracted/probe/p.csproj');w('extracted/probe/obj/project.assets.json');w('extracted/probe/bin/p.dll');w('extracted/probe/Program.cs')
    # 남을 것
    z('extracted/trace.zip',['trace.trace','src/a.js']);z('extracted/evidence/cpppj/cp.zip',[CP+'Netstorm.exe',CP+'BUILD_INFO.txt',CP+'LICENSE.txt'])
    for n in ('Netstorm.exe','BUILD_INFO.txt','LICENSE.txt'): w('extracted/refined/NetstormReborn-cpppj/'+n)
    w('extracted/webpj-oracle/b/bin/Netstorm.X/a');w('extracted/other/bin/tool.exe');w('extracted/other/Netstorm.exe');w('originals/Netstorm.exe');w('assets/keep.txt');w('extracted/broken.zip',b'PK'+b'0'*2000000)
    # 정션 너머는 보존해야 한다
    w('assets/real/bin/Netstorm.Core/keep.dll');(T/'extracted/mirror').mkdir(parents=True)
    for l in ('extracted/mirror/link','extracted/dn-artifacts/bin/link','dist/link'): subprocess.run(['cmd','/c','mklink','/j',str(T/l),str(T/'assets')],check=True,capture_output=True)
    # 개발용 빌드
    w('cpppj/build/bin/Release/Netstorm.exe');w('cpppj/src/a.cpp');w('dotnetpj/src/G/G.csproj');w('dotnetpj/src/G/bin/Release/g.dll');w('dotnetpj/src/G/obj/a');w('dotnetpj/src/G/a.cs');w('dotnetpj/native/bin/keep.dll');w('elecpj/app/dist/b.js');w('webpj/www/dist/b.js')
    # Git이 관리하는 배포판 모양의 폴더
    for n in ('Netstorm.exe','BUILD_INFO.txt','LICENSE.txt'): w('extracted/tracked/NetstormReborn-cpppj/'+n)
    subprocess.run(['git','init','-q'],cwd=T,check=True);subprocess.run(['git','add','-f','extracted/tracked'],cwd=T,check=True,capture_output=True)
def files():
    """가짜 저장소의 모든 파일을 상대 경로로 돌려준다. Git 내부 파일은 뺀다."""
    return {str(Path(d,f).relative_to(T)).replace('\\','/') for d,s,fs in os.walk(T) if '.git' not in Path(d).relative_to(T).parts for f in fs}
def run(args,inp=''):
    """다른 작업 폴더에서 clean.bat을 실행하고 종료 코드와 출력을 돌려준다."""
    r=subprocess.run(['cmd','/c',str(T/'clean.bat'),*args],input=inp.encode(),capture_output=True,cwd='C:\\');return r.returncode,r.stdout.decode('utf8','replace')+r.stderr.decode('utf8','replace')
ok=True  # 하나라도 다르면 거짓이 된다.
def check(name,got,want):
    """값이 같은지 보고 결과를 한 줄로 알린다."""
    global ok
    if got!=want: ok=False
    print('통과' if got==want else 'X 실패',name,'' if got==want else (sorted(got-want)[:8],sorted(want-got)[:8]) if isinstance(got,set) else (got,want))
def gone(prefixes,before):
    """before에서 prefixes와 그 아래를 뺀 나머지다. 지운 뒤 남아야 할 목록이다."""
    return {f for f in before if not any(f==p or f.startswith(p+'/') for p in prefixes)}
OLD=['extracted/cp1.zip','extracted/깊은 곳/a/el.zip','extracted/w.zip','extracted/src.zip','extracted/run1/NetstormReborn-cpppj','elecpj/out/packages/build-AAA'];ART=['extracted/dn-artifacts/bin','extracted/dn-artifacts/obj','extracted/probe/bin','extracted/probe/obj'];BLD=['cpppj/build','dotnetpj/src/G/bin','dotnetpj/src/G/obj','elecpj/app/dist']
build();b=files()
c,t=run(['list']);check('list 종료',c,0);check('list 불변',files(),b);print(t if '-v' in sys.argv else '')
for a,i in ((['dist'],'n\n'),(['dist'],'\n'),(['old'],'\n'),(['artifacts'],'n\n'),(['build'],'N\n'),([],'\n'),(['/y'],''),(['엉뚱'],''),([],'9\n'),(['dist'],''),(['old'],''),(['artifacts'],''),(['build'],''),(['all'],''),([],''),([],'5\n'),([],'1\n'),(['old'],'yes\n'),(['dist','/x'],'y\n')): c,t=run(a,i);check(f'취소·거부 {a} {i!r}',files(),b)
c,t=run(['dist'],'y\n');check('dist 종료',c,0);b1=gone(['dist'],b);check('dist만 비움',files(),b1);check('dist 폴더는 남음',(T/'dist').is_dir() and not any((T/'dist').iterdir()),True)
c,t=run(['old'],'y\n');check('old 종료',c,0);b2=gone(OLD,b1);check('old만',files(),b2)
c,t=run(['artifacts','/y']);check('artifacts 종료',c,0);b3=gone(ART,b2);check('artifacts만',files(),b3)
c,t=run(['build'],'y\n');check('build 종료',c,0);b4=gone(BLD,b3);check('build만',files(),b4)
build();c,t=run([],'5\n');check('메뉴 5, 답 없음',files(),b)
c,t=run(['all','/y']);check('all 종료',c,0);check('all = 1·2·3',files(),gone(['dist']+OLD+ART,b))
c,t=run(['all','/y']);check('두 번째 all',(c,'지울 것이 없습니다' in t),(0,True))
h=open(w('dist/열린.txt'),'rb');c,t=run(['dist','/y']);print('열린 파일',c,'지우지 못한' in t);h.close()
rm(T);print('전체',ok);sys.exit(0 if ok else 1)
