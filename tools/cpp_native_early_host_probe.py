"""실제 R 메타의 준비 승인 뒤 Fort 적재 중 호스트 상실과 참가자 파일을 관측한다."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import ctypes
from ctypes import wintypes
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time

from cpp_deck_reactivation_smoke import protection
from cpp_lan_opponent import fields
from fort import FORT_MAGIC, SECTION_NAMES, split_sections

ROOT=Path(__file__).resolve().parents[1]  # 소유 빌드와 읽기 전용 에셋의 작업 루트다.
sys.path.insert(0,str(ROOT/'tools/testing'))
from native_menu_start import run_menu


def last_report(folder):
    """CLI가 매번 저장한 마지막 실제 보고만 읽고 미완성 쓰기는 다음 조회에서 재시도한다."""
    path=folder/'report.tsv'
    if not path.is_file():return '',None
    text=path.read_text(encoding='utf-8',errors='replace')
    markers=list(re.finditer(r'(?m)^frame\t(\d+)\t([^\n]*)\n',text))
    if not markers:return '',None
    last=markers[-1]
    return text[last.end():],dict(frame=int(last[1]),tag=last[2])


def run_client(output,data,role,port,started):
    """실제 검색·같은 메타 방·자기 준비 버튼·주최 Start를 원래 CLI 입력으로 실행한다."""
    folder=output/role
    steps=[(5,'snapshot',str(folder/'ready.bmp')),(20,'click','Multiplayer'),
           (40,'text','LocalHost' if role=='host' else 'OpponentBot'),(55,'click','screen:480,420'),
           (90,'report','fort'),(100,'test-local-server-search','local')]
    for frame in range(150,751,30): # 실제 표시된 안내의 OK만 누른다.
        steps.extend([(frame,'click-if','OK'),(frame+1,'report','entry')])
    if role=='bot':steps.extend([(700,'script-command',f'Config,gameServerPort={port+99}'),(701,'report','port-aligned')])
    steps.extend([(760,'click','screen:350,110' if role=='host' else 'screen:260,140'),(770,'report','room'),
                  (920,'click','screen:8,43' if role=='host' else 'screen:8,84'),(960,'report','prepared'),
                  (961,'snapshot',str(folder/'prepared.bmp'))])
    if role=='host':steps.append((1450,'click','screen:80,63'))
    for frame in range(1000,2601,30):steps.append((frame,'report','progress')) # 적재 개수를 동작 완료 후 읽어 외부 종료 시점을 판정한다.
    if role=='bot':
        for frame in range(1705,2501,90):steps.append((frame,'click-if','OK')) # 끊김 안내가 나타날 때만 원래 확인 버튼을 누른다.
    steps.append((2680,'report','end'))
    script=folder/'steps.tsv';script.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame,op,arg in sorted(steps)),encoding='utf-8')
    settings=(f'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;SCREENW=1024;SCREENH=768;currentLanguage=english;'
              f'registeredSubId={6357013 if role=="host" else 6357014};rootServerBasePort={port};rootServerBroadcastPort={port+1};'
              f'gameServerPort={port+(99 if role=="host" else 101)};lastMultiplayerFort=Native{role};passedDiags=1;tracelevel=29')
    command=[str(ROOT/'cpppj/build/bin/Release/Netstorm.exe'),'--run',str(data),'--window','--no-audio','--set',settings,
             '--frames','2800','--ui-script',str(script),'--ui-report',str(folder/'report.tsv')]
    with (folder/'client.log').open('wb') as log:
        return run_menu(command,cwd=data,env=dict(os.environ,NETSTORM_USER_DATA=str(folder/'user')),log=log,
                        ready_file=folder/'ready.bmp',timeout=160,on_started=started)


def fort_copy(output,role,tag):
    """격리 참가자의 실제 Fort를 복사하고 기존 섹션 판독기로 보존 상태만 관측한다."""
    folder=output/role;path=folder/'user/CustomMaps/D'/f'Native{role}.fort'
    data=path.read_bytes();assert data and data[0]==FORT_MAGIC,'실제 Fort 머리 오류'
    sections,end=split_sections(data);assert end==len(data),'실제 Fort 후행 길이 오류'
    named=dict(zip(SECTION_NAMES,sections));assert 'State' in named and 'CoreData' in named
    (folder/f'fort-{tag}.fort').write_bytes(data)
    return dict(path=str(path),bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),
                sections={name:dict(bytes=len(value),sha256=hashlib.sha256(value).hexdigest()) for name,value in named.items()},
                corePrefix=named['CoreData'][:10].hex(),state=named['State'].hex())


def wait_prepared(output,processes,seconds=55):
    """양끝의 실제 프레임961 캡처와 자기 Ready=1 보고 뒤에만 외부 정지를 허용한다."""
    deadline=time.monotonic()+seconds
    while time.monotonic()<deadline: # 다른 프로세스나 옛 캡처를 준비 완료로 사용하지 않는다.
        if any(child.poll() is not None for child in processes.values()):raise RuntimeError('메타 준비 전에 소유 Client 종료')
        reports={role:last_report(output/role) for role in ('host','bot')}
        if all((output/role/'prepared.bmp').is_file() for role in reports):
            ready={role:[row for row in fields(text,'raw_nsinfo_control') if row[4]=='ready' and row[-1]=='1'] for role,(text,_) in reports.items()}
            if all(ready.values()):return {role:dict(frame=frame,ready=ready[role]) for role,(_,frame) in reports.items()}
        time.sleep(.03)
    raise TimeoutError('실제 두 참가자의 메타 준비 승인 미관측')


def main():
    """새 사용자 루트와 소유 PID만 사용하고 모든 실패/재개/종료 원시를 남긴다."""
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--output',type=Path,required=True);parser.add_argument('--port',type=int,default=25980)
    args=parser.parse_args()
    if not 1024<=args.port<=65434:parser.error('port는1024..65434 범위여야 합니다')
    output=args.output.resolve();output.mkdir(parents=True,exist_ok=False);before=protection();data=output/'game';shutil.copytree(ROOT/'assets/game-data',data)
    shutil.copy2(ROOT/'cpppj/build/bin/Release/R.exe',data/'R.exe');(data/'d/user.cfg').write_text(f'rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={args.port}\nrootServerBroadcastPort={args.port+1}\n',encoding='utf-8')
    for role in ('host','bot'):(output/role).mkdir() # 자기 실행에만 대응하는 별도 관측/저장 경로다.
    kernel=ctypes.WinDLL('kernel32',use_last_error=True);kernel.OpenProcess.argtypes=[wintypes.DWORD,wintypes.BOOL,wintypes.DWORD];kernel.OpenProcess.restype=wintypes.HANDLE;kernel.CloseHandle.argtypes=[wintypes.HANDLE]
    nt=ctypes.WinDLL('ntdll');nt.NtSuspendProcess.argtypes=[wintypes.HANDLE];nt.NtResumeProcess.argtypes=[wintypes.HANDLE];nt.NtSuspendProcess.restype=nt.NtResumeProcess.restype=ctypes.c_long
    processes={};tasks={};handle=None;suspended=False;server=None;pool=ThreadPoolExecutor(max_workers=2)
    result=dict(passed=False,route='실제 R 메타 준비→상대 일시 정지→호스트 Fort 일부 적재→호스트 종료',
                exeSha256=hashlib.sha256((ROOT/'cpppj/build/bin/Release/Netstorm.exe').read_bytes()).hexdigest())
    try:
        with (output/'server.log').open('wb') as log:
            server=subprocess.Popen([str(data/'R.exe'),'lan'],cwd=data,env=dict(os.environ,NETSTORM_USER_DATA=str(output/'server-user')),stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
            time.sleep(1)
            for role in ('host','bot'): # callback은 방금 시작한 실제 Popen만 등록한다.
                tasks[role]=pool.submit(run_client,output,data,role,args.port,lambda child,role=role:processes.__setitem__(role,child));time.sleep(.5)
            result['prepared']=wait_prepared(output,processes)
            result['fortBefore']={role:fort_copy(output,role,'before') for role in ('host','bot')}
            handle=kernel.OpenProcess(0x0800,False,processes['bot'].pid)
            if not handle or nt.NtSuspendProcess(handle)!=0:raise RuntimeError('소유 상대 PID 일시 정지 실패')
            suspended=True;result['suspendedPid']=processes['bot'].pid;deadline=time.monotonic()+35;observed=None
            while time.monotonic()<deadline: # 전체 두 Fort 중 하나만 로그인한 실제 서버 구간을 기다린다.
                report,frame=last_report(output/'host');rows=fields(report,'raw_fort_login')
                pending=fields(report,'raw_connection_pending');active=fields(report,'raw_input');phase=int((pending or active)[0][0 if pending else 2]) if (pending or active) else 0
                role=fields(report,'raw_network_role')
                if rows and rows[0][0]=='1' and rows[0][6]=='0' and phase==14 and role==[['1','1']] and fields(report,'page')==[['battle']]:
                    observed=report;result['lossWindow']=dict(frame=frame,login=rows,phase=phase,page=fields(report,'page'),networkRole=role);break # 자기 로그인14와 모든 Fort의 Begin은 다른 관문이다. 실제 서버의1/2적재·Begin0을 함께 요구한다.
                if processes['host'].poll() is not None:raise RuntimeError('일부 Fort 적재 관측 전에 호스트 종료')
                time.sleep(.03)
            if observed is None:raise TimeoutError('실제 일부 Fort 적재 구간 미관측')
            (output/'host/before-kill.tsv').write_text(observed,encoding='utf-8');processes['host'].kill();result['intentionalHostExit']=processes['host'].wait(timeout=15)
            if nt.NtResumeProcess(handle)!=0:raise RuntimeError('소유 상대 PID 재개 실패')
            suspended=False;result['resumed']=True
            try:tasks['host'].result(timeout=20)
            except Exception as error:result['expectedHostRunnerError']=repr(error)
            result['bot']=tasks['bot'].result(timeout=160)
            result['fortAfter']={role:fort_copy(output,role,'after') for role in ('host','bot')}
            result['comparison']={}
            for role in ('host','bot'): # 변화한 섹션은 성공으로 정규화하지 않고 모두 기록한다.
                a=result['fortBefore'][role];b=result['fortAfter'][role]
                result['comparison'][role]=dict(corePrefixSame=a['corePrefix']==b['corePrefix'],corePrefixNonzero=bool(a['corePrefix']) and any(bytes.fromhex(a['corePrefix'])),
                    statisticsNonzero=any(bytes.fromhex(a['corePrefix'])[:5]),
                    changedSections=[key for key in a['sections'] if a['sections'][key]!=b['sections'].get(key)],
                    lostSections=[key for key in a['sections'] if a['sections'][key]['bytes'] and not b['sections'].get(key,{}).get('bytes')])
            result['passed']=result['bot'].get('exit')==0 and all(v['corePrefixSame'] and v['corePrefixNonzero'] and not v['lostSections'] for v in result['comparison'].values())
            result['nb30Verified']=result['passed'] and all(v['statisticsNonzero'] for v in result['comparison'].values()) # 기본 Fort의 기술 비트만 비영인 결과를 승/패/랭크 보존 증거로 대신하지 않는다.
    except Exception as error:result['error']=repr(error)
    finally:
        if suspended and handle:result['cleanupResumeStatus']=nt.NtResumeProcess(handle) # 예외에서도 상대를 멈춘 상태로 남기지 않는다.
        if handle:kernel.CloseHandle(handle)
        if result.get('error'):
            for role,child in processes.items(): # 이 도구가 만든 실제 두 PID만 정리한다.
                if child.poll() is None:child.kill();child.wait(timeout=15)
        pool.shutdown(wait=True)
        if server is not None and server.poll() is None:server.kill();server.wait(timeout=10)
        result['exits']={role:child.poll() for role,child in processes.items()};result['protectedUnchanged']=before==protection();result['passed']=result['passed'] and result['protectedUnchanged']
        (output/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False),flush=True)
    return 0 if result['passed'] else 1


if __name__=='__main__':raise SystemExit(main())
