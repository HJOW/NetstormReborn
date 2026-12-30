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
import struct
import subprocess
import sys
import time

from cpp_deck_reactivation_smoke import protection
from cpp_lan_opponent import fields
from fort import FORT_MAGIC, SECTION_NAMES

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


def run_client(output,data,role,port,started,frames=2800,setup_delay=0):
    """실제 검색·같은 메타 방·자기 준비 버튼·주최 Start를 원래 CLI 입력으로 실행한다."""
    folder=output/role
    steps=[(5,'snapshot',str(folder/'ready.bmp')),(20,'click','Multiplayer'),
           (40,'text','LocalHost' if role=='host' else 'OpponentBot'),(55,'click','screen:480,420'),
           (90,'report','fort'),(100,'test-local-server-search','local')]
    for frame in range(150,751,30): # 실제 표시된 안내의 OK만 누른다.
        steps.extend([(frame,'click-if','OK'),(frame+1,'report','entry')])
    if role=='bot':steps.extend([(700,'script-command',f'Config,gameServerPort={port+99}'),(701,'report','port-aligned')])
    steps.extend([(760+setup_delay,'click','screen:350,110' if role=='host' else 'screen:260,140'),(770+setup_delay,'report','room'),
                  (920+setup_delay,'click','screen:8,43' if role=='host' else 'screen:8,84'),(960+setup_delay,'report','prepared'),
                  (961+setup_delay,'snapshot',str(folder/'prepared.bmp'))])
    if role=='host':steps.append((1450+setup_delay,'click','screen:80,63'))
    for frame in range(1000,frames-199,30):steps.append((frame,'report','progress')) # 적재 개수를 동작 완료 후 읽어 외부 종료 시점을 판정한다.
    if role=='bot':
        for frame in range(1705,2501,90):steps.append((frame,'click-if','OK')) # 끊김 안내가 나타날 때만 원래 확인 버튼을 누른다.
    steps.append((frames-120,'report','end'))
    if frames>2800:steps.extend((frame,'snapshot',str(folder/f'battle-{frame}.bmp')) for frame in (2000,frames-130)) # 정상 시작 대조의 실제 진행/안내 화면도 로컬에 남긴다.
    script=folder/'steps.tsv';script.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame,op,arg in sorted(steps)),encoding='utf-8')
    settings=(f'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;SCREENW=1024;SCREENH=768;currentLanguage=english;'
              f'registeredSubId={6357013 if role=="host" else 6357014};rootServerBasePort={port};rootServerBroadcastPort={port+1};'
              f'gameServerPort={port+(99 if role=="host" else 101)};lastMultiplayerFort=Native{role};passedDiags=1;tracelevel=29')
    command=[str(ROOT/'cpppj/build/bin/Release/Netstorm.exe'),'--run',str(data),'--window','--no-audio','--set',settings,
             '--frames',str(frames),'--ui-script',str(script),'--ui-report',str(folder/'report.tsv')]
    with (folder/'client.log').open('wb') as log:
        return run_menu(command,cwd=data,env=dict(os.environ,NETSTORM_USER_DATA=str(folder/'user')),log=log,
                        ready_file=folder/'ready.bmp',timeout=160,on_started=started)


def seed_forts(output,source,helper):
    """기존 제품 writer 보조 실행으로 새 격리 프로필만 만들고 입력 Fort는 바꾸지 않는다."""
    result={}
    for role,stats in (('host',(11,7,1)),('bot',(13,5,2))): # 랭크와 두 통계가 서로 다른 비영 입력이다.
        destination=output/role/'user/CustomMaps/D'/f'Native{role}.fort'
        command=[str(helper),str(ROOT),str(source/role/'fort-before.fort'),str(destination),*map(str,stats)]
        completed=subprocess.run(command,capture_output=True,encoding='utf-8',errors='replace',check=True)
        result[role]=dict(statistics=list(stats),expectedPrefix=(stats[0].to_bytes(2,'little')+stats[1].to_bytes(2,'little')+bytes([stats[2]])).hex(),
                          stdout=completed.stdout,stderr=completed.stderr,exit=completed.returncode)
    return result


def reload_client(output,data,role,port):
    """연결 상실 뒤 같은 격리 저장 경로를 새 게임 프로세스로 다시 연다."""
    folder=output/role/'reload';folder.mkdir()
    steps=[(5,'snapshot',str(folder/'ready.bmp')),(10,'click-if','No'),(20,'click-if','OK'),
           (40,'click','Multiplayer'),(60,'text','LocalHost' if role=='host' else 'OpponentBot'),
           (75,'click','screen:480,420'),(110,'report','fort'),(130,'click-if','OK'),(160,'report','end')]
    steps.extend((frame,'report','reload-step') for frame in (25,45,65,80)) # 재진입 중 실제 선택/이름/통계 전환을 함께 남긴다.
    steps.sort()
    script=folder/'steps.tsv';script.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame,op,arg in steps),encoding='utf-8')
    settings=(f'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;SCREENW=1024;SCREENH=768;currentLanguage=english;'
              f'registeredSubId={6357013 if role=="host" else 6357014};rootServerBasePort={port};rootServerBroadcastPort={port+1};'
              f'gameServerPort={port+(99 if role=="host" else 101)};lastMultiplayerFort=Native{role};passedDiags=1;tracelevel=29')
    command=[str(ROOT/'cpppj/build/bin/Release/Netstorm.exe'),'--run',str(data),'--window','--no-audio','--set',settings,
             '--frames','200','--ui-script',str(script),'--ui-report',str(folder/'report.tsv')]
    with (folder/'client.log').open('wb') as log:
        result=run_menu(command,cwd=data,env=dict(os.environ,NETSTORM_USER_DATA=str(output/role/'user')),log=log,
                        ready_file=folder/'ready.bmp',timeout=60)
    report,frame=last_report(folder);result.update(frame=frame,core=fields(report,'raw_fort_core'),page=fields(report,'page'))
    return result


def fort_copy(output,role,tag):
    """격리 참가자의 실제 Fort를 복사하고 기존 섹션 판독기로 보존 상태만 관측한다."""
    folder=output/role;path=folder/'user/CustomMaps/D'/f'Native{role}.fort'
    data=path.read_bytes();assert data and data[0]==FORT_MAGIC,'실제 Fort 머리 오류'
    named={};end=2
    for name in SECTION_NAMES: # 원본 로더의 고정35섹션을 엄격히 읽고 뒤의 미사용 바이트를 추가 섹션으로 해석하지 않는다.
        assert end+2<=len(data),'실제 Fort 섹션 머리 부족'
        length=struct.unpack_from('<H',data,end)[0]
        assert 2<=length<=len(data)-end,'실제 Fort 알려진 섹션 범위 오류'
        named[name]=data[end+2:end+length];end+=length
    (folder/f'fort-{tag}.fort').write_bytes(data)
    return dict(path=str(path),bytes=len(data),sha256=hashlib.sha256(data).hexdigest(),
                sections={name:dict(bytes=len(value),sha256=hashlib.sha256(value).hexdigest()) for name,value in named.items()},
                corePrefix=named['CoreData'][:10].hex(),state=named['State'].hex(),
                unmappedTail=dict(bytes=len(data)-end,sha256=hashlib.sha256(data[end:]).hexdigest()))


def complete_battle(output,tasks,data,port):
    """장애 없는 대조군은 실제 Begin 승인 뒤 정상 복구 파일이 생성되는지 확인한다."""
    result={'checkpoints':{}};deadline=time.monotonic()+100
    while time.monotonic()<deadline and len(result['checkpoints'])<2: # 종료 시점의 연결 상실과 분리해 살아 있는 양끝의 완성된 파일을 관측한다.
        # 두 역할 중 아직 체크포인트가 없는 쪽의 로그와 상태 파일을 확인한다.
        for role in ('host','bot'):
            if role in result['checkpoints']:continue
            report,frame=last_report(output/role);login=fields(report,'raw_fort_login');core=fields(report,'raw_fort_core')
            path=output/role/'user/Saves/!state.dat';image=path.read_bytes() if path.exists() else b''
            owner=struct.unpack_from('<I',image,260)[0] if len(image)==976 else 0
            checkpoint=image[272+(owner-1)*86+76:272+owner*86].hex() if 1<=owner<=8 else ''
            if fields(report,'page')==[['battle']] and core and checkpoint and checkpoint==core[0][0] and any(bytes.fromhex(checkpoint)[:5]):
                (output/role/'complete-checkpoint.dat').write_bytes(image)
                result['checkpoints'][role]=dict(frame=frame,login=login,core=core,bytes=len(image),owner=owner,checkpointCore=checkpoint,passed=True)
        if all(task.done() for task in tasks.values()):break
        time.sleep(.03)
    result['completeBattle']={role:tasks[role].result(timeout=160) for role in ('host','bot')}
    result['receivedHeartbeats']={role:sum(row.count('100') for row in fields(last_report(output/role)[0],'raw_packets')) for role in ('host','bot')} # 실제 수신 기록의64h만 세며 화면 경고를 지우거나 활동 시간을 설정하지 않는다.
    result['passed']=(len(result['checkpoints'])==2 and all(row['exit']==0 for row in result['completeBattle'].values()) and all(result['receivedHeartbeats'].values()))
    if result['passed']:
        result['fortCompleted']={role:fort_copy(output,role,'completed') for role in ('host','bot')}
        result['reload']={role:reload_client(output,data,role,port) for role in ('host','bot')}
        for role in ('host','bot'): # 정상 시작의 실제 저장값이 디스크와 재시작 현재 Core에서도 유지되는지 확인한다.
            expected=result['checkpoints'][role]['checkpointCore'];loaded=result['reload'][role]
            result['checkpoints'][role]['reloadSame']=(result['fortCompleted'][role]['corePrefix']==expected and loaded['exit']==0 and bool(loaded['core']) and loaded['core'][0][0]==expected)
        result['passed']=all(row['reloadSame'] for row in result['checkpoints'].values())
    return result


def wait_prepared(output,processes,seconds=55):
    """양끝의 실제 준비 캡처와 자기 Ready=1 보고 뒤에만 외부 정지를 허용한다."""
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
    parser.add_argument('--seed-forts',type=Path);parser.add_argument('--fixture-helper',type=Path,default=ROOT/'cpppj/build/bin/Release/netstorm_fort_stats_fixture.exe')
    parser.add_argument('--complete-battle',action='store_true',help='호스트 종료 없이 정상 Begin 뒤 복구 파일 작성을 대조')
    parser.add_argument('--setup-delay-frames',type=int,default=0,help='메타 진입 대기만 늘리고 방 선택/Ready/Start 사이 간격은 유지(0..600)')
    args=parser.parse_args()
    if not 1024<=args.port<=65434:parser.error('port는1024..65434 범위여야 합니다')
    if not 0<=args.setup_delay_frames<=600:parser.error('setup-delay-frames는0..600 범위여야 합니다')
    output=args.output.resolve()
    if not output.is_relative_to(ROOT/'extracted'):parser.error('출력은 extracted 내부의 새 폴더여야 합니다')
    output.mkdir(parents=True,exist_ok=False);before=protection();data=output/'game';shutil.copytree(ROOT/'assets/game-data',data)
    shutil.copy2(ROOT/'cpppj/build/bin/Release/R.exe',data/'R.exe');(data/'d/user.cfg').write_text(f'rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={args.port}\nrootServerBroadcastPort={args.port+1}\n',encoding='utf-8')
    for role in ('host','bot'):(output/role).mkdir() # 자기 실행에만 대응하는 별도 관측/저장 경로다.
    kernel=ctypes.WinDLL('kernel32',use_last_error=True);kernel.OpenProcess.argtypes=[wintypes.DWORD,wintypes.BOOL,wintypes.DWORD];kernel.OpenProcess.restype=wintypes.HANDLE;kernel.CloseHandle.argtypes=[wintypes.HANDLE]
    nt=ctypes.WinDLL('ntdll');nt.NtSuspendProcess.argtypes=[wintypes.HANDLE];nt.NtResumeProcess.argtypes=[wintypes.HANDLE];nt.NtSuspendProcess.restype=nt.NtResumeProcess.restype=ctypes.c_long
    processes={};tasks={};handle=None;suspended=False;server=None;pool=ThreadPoolExecutor(max_workers=2)
    result=dict(passed=False,route='실제 R 메타 준비→상대 일시 정지→호스트 Fort 일부 적재→호스트 종료',
                exeSha256=hashlib.sha256((ROOT/'cpppj/build/bin/Release/Netstorm.exe').read_bytes()).hexdigest())
    try:
        if args.seed_forts:result['fixtures']=seed_forts(output,args.seed_forts.resolve(),args.fixture_helper.resolve())
        with (output/'server.log').open('wb') as log:
            server=subprocess.Popen([str(data/'R.exe'),'lan'],cwd=data,env=dict(os.environ,NETSTORM_USER_DATA=str(output/'server-user')),stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
            time.sleep(1)
            for role in ('host','bot'): # callback은 방금 시작한 실제 Popen만 등록한다.
                tasks[role]=pool.submit(run_client,output,data,role,args.port,lambda child,role=role:processes.__setitem__(role,child),4200 if args.complete_battle else 2800,args.setup_delay_frames);time.sleep(.5)
            result['prepared']=wait_prepared(output,processes)
            result['preparedCore']={role:fields(last_report(output/role)[0],'raw_fort_core') for role in ('host','bot')}
            if args.seed_forts:
                for role in ('host','bot'): # 첫 적재가 값을 버린 경우 장애 시험 성공으로 처리하지 않는다.
                    expected=result['fixtures'][role]['expectedPrefix'];rows=result['preparedCore'][role]
                    assert rows and rows[0][0].startswith(expected),f'{role}: 제품 최초 통계 적재 불일치'
            result['fortBefore']={role:fort_copy(output,role,'before') for role in ('host','bot')}
            if args.complete_battle:
                result.update(complete_battle(output,tasks,data,args.port))
            else:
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
                result['reload']={role:reload_client(output,data,role,args.port) for role in ('host','bot')}
                result['fortReloaded']={role:fort_copy(output,role,'reloaded') for role in ('host','bot')}
                for role in ('host','bot'): # 같은 디스크 파일과 실제 재적재 보고를 함께 요구한다.
                    expected=result['fortBefore'][role]['corePrefix'];loaded=result['reload'][role]
                    result['comparison'][role]['reloadSame']=(loaded['exit']==0 and loaded['page']==[['mission']] and
                        result['fortReloaded'][role]['corePrefix']==expected and bool(loaded['core']) and loaded['core'][0][0]==expected)
                result['nb30Verified']=result['nb30Verified'] and all(v['reloadSame'] for v in result['comparison'].values())
    except Exception as error:result['error']=repr(error)
    finally:
        if suspended and handle:result['cleanupResumeStatus']=nt.NtResumeProcess(handle) # 예외에서도 상대를 멈춘 상태로 남기지 않는다.
        if handle:kernel.CloseHandle(handle)
        if result.get('error'):
            for role,child in processes.items(): # 이 도구가 만든 실제 두 PID만 정리한다.
                if child.poll() is None:child.kill();child.wait(timeout=15)
        pool.shutdown(wait=True)
        if server is not None and server.poll() is None:server.kill();server.wait(timeout=10)
        result['exits']={role:child.poll() for role,child in processes.items()};result['protectedUnchanged']=before==protection();result['passed']=result['passed'] and result['protectedUnchanged'] and not result.get('error')
        result['nb30Verified']=result.get('nb30Verified',False) and result['passed']
        if args.seed_forts and not args.complete_battle:result['passed']=result['passed'] and result['nb30Verified']
        (output/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps(result,ensure_ascii=False),flush=True)
    return 0 if result['passed'] else 1


if __name__=='__main__':raise SystemExit(main())
