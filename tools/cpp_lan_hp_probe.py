"""실제 TCP 두 Client의 훨리베이스 건설 HP를 읽고 로컬 원시 자료로 보존한다."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import time

from cpp_lan_acid_probe import AcidPeer, select_legal_site
from cpp_lan_opponent import Peer, fields, battle_ready, owned_objects, open_priest_construct
from cpp_deck_reactivation_smoke import protection

ROOT=Path(__file__).resolve().parents[1]  # 제품과 읽기 전용 에셋이 있는 저장소다.


class HealthPeer(AcidPeer):
    """격리 Fort에 훨리베이스와 윈드 제네레이터의 실제 기술만 준비한다."""
    technology_types=(72,75)  # MP CreateAt이나 HP 직접 쓰기를 사용하지 않는다.


def construct(peers,submenu,theme,kind,asset,maximum,name):
    """사제 메뉴와 현재 커서의 허용 위치로 실제 시설을 건설한다."""
    host=peers[0]  # 현재 로컬 호스트의 원래 메뉴만 조작한다.
    open_priest_construct(host,name+'-priest')
    host.action('click','Construct',10)
    host.action('click',submenu,10)
    menu=host.observe(name+'-menu')  # 명령 번호는 현재 보이는 메뉴에서 읽는다.
    choices=[row for row in fields(menu,'raw_menu_item') if row[5]=='1' and theme in row[6]]
    assert len(choices)==1,(name,'현재 메뉴 한 항목 필요')
    choice=choices[0]  # 보고에서 얻은 기존 명령의 UI 클릭 위치 조회다.
    host.action('click',f'menu-command:{int(choice[3]):x},{int(choice[4]):x}',10)
    site=select_legal_site(host,kind,name+'-preview')  # 제품의 실제 공급·지형 검사를 통과한 위치다.
    host.action('click',f'screen:{site[0]},{site[1]}',120)
    for peer in peers:  # 실제 양쪽 원문 건설 완료와 HP를 기다린다.
        peer.wait(lambda text:any(row['hp']==maximum for row in owned_objects(text,asset)),name+' 완성',seconds=65)
    return site


def research(host,label,kind,name):
    """썬 워크샾의 현재 메뉴로 기술을 생산 등록한다."""
    host.action('right','world:sunFactory',10)
    if not any(row[5]=='1' and row[6]=='Put Knowledge into Production' for row in fields(host.report(),'raw_menu_item')):
        host.action('right','world:sunFactory',10)
    host.action('click','Put Knowledge into Production',10)
    host.observe(name+'-research')
    host.action('click',label,30)
    host.wait(lambda text:any(row[2]==str(kind) for row in fields(text,'raw_production_item')),name+' 생산 아이콘',seconds=40)


def probe(peers):
    """완성 HP만으로 판단하지 않고 양쪽 건설 중간값과 완료 뒤 유지 상태를 관측한다."""
    host,bot=peers  # 상대는 건설 명령이나 상태를 주입하지 않고 현재 자기 보고만 읽는다.
    temple=construct(peers,'Temple','Wind',123,'windVortex',5000,'hp-temple')
    workshop=construct(peers,'Workshop','Sun',85,'sunFactory',3000,'hp-workshop')
    research(host,'Wind Generator',75,'hp-generator')
    host.action('click','production:75',10)
    generator=select_legal_site(host,75,'hp-generator-preview')  # 실제 생산·공급으로 후속 배치 조건을 마련한다.
    host.action('click',f'screen:{generator[0]},{generator[1]}',120)
    for peer in peers:  # 공급자가 완성된 뒤 훨리베이스를 건설한다.
        peer.wait(lambda text:any(row['hp']==700 for row in owned_objects(text,'windBattery')),'윈드 제네레이터 완성',seconds=60)
    research(host,'Whirlibase',72,'hp-base')
    host.action('click','production:72',10)
    site=select_legal_site(host,72,'hp-base-preview')  # 새 훨리베이스의 실제 허용 위치다.
    host.action('click',f'screen:{site[0]},{site[1]}',1)
    samples=[];deadline=time.monotonic()+45  # 두 클라이언트의 실제 시계를 바꾸지 않는 유한 관측이다.
    while time.monotonic()<deadline:  # 동기화된 시각으로 간주하지 않고 표본마다 각 현재 값을 보존한다.
        reports=[peer.report() for peer in peers]
        objects=[owned_objects(report,'sunAviary') for report in reports]
        samples.append(dict(seconds=time.monotonic(),objects=objects))
        if all(len(rows)==1 and rows[0]['hp']==200 for rows in objects):
            break
        host.call('netstorm_wait_frames',frames=2)
    for peer in peers:  # 현재 선택 표시와 완성 객체를 자기 실제 화면으로 남긴다.
        peer.action('click','world:sunAviary',3)
        peer.observe('hp-base-completed')
    for index in range(12):  # 완료 뒤 불필요한 HP 재초기화가 있는지 자연 진행 중 다시 읽는다.
        host.call('netstorm_wait_frames',frames=30)
        reports=[peer.report() for peer in peers]
        samples.append(dict(seconds=time.monotonic(),settled=index,objects=[owned_objects(report,'sunAviary') for report in reports]))
    for peer in peers:peer.observe('hp-final')  # 뒤 상태도 기존 표본과 별도로 원시에 보관한다.
    intermediate=[[row['objects'][side][0]['hp'] for row in samples if len(row['objects'][side])==1 and 0<row['objects'][side][0]['hp']<200] for side in range(2)]
    last=samples[-1]['objects']  # 같은 SID/소유자/좌표/HP의 최종 일치를 요구한다.
    return dict(temple=temple,workshop=workshop,generator=generator,site=site,samples=samples,
                intermediate=intermediate,final=last,passed=all(intermediate) and len(last[0])==1 and last[0]==last[1] and last[0][0]['hp']==200)


def main():
    """새 extracted 사본과 자기 두 PID만 사용하고 정상 종료·보호 파일 불변을 확인한다."""
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output',type=Path,required=True)
    parser.add_argument('--port',type=int,default=28780)
    args=parser.parse_args()
    output=args.output.resolve()  # 기존 사용자·자료 디렉토리는 덮어쓰지 않는다.
    if not output.is_relative_to(ROOT/'extracted'):parser.error('출력은 extracted 내부의 새 폴더여야 합니다')
    if not 1024<=args.port<=65530:parser.error('port는1024..65530 범위여야 합니다')
    output.mkdir(parents=True,exist_ok=False)
    before=protection();data=output/'game'  # 원본 대신 클론 에셋의 격리 사본으로 실행한다.
    shutil.copytree(ROOT/'assets/game-data',data)
    exe=ROOT/'cpppj/build/bin/Release/Netstorm.exe'  # 검사하는 실제 현재 제품이다.
    peers=[];result=dict(passed=False,exeSha256=hashlib.sha256(exe.read_bytes()).hexdigest())
    try:
        for role,cls,offset in (('host',HealthPeer,2),('bot',Peer,3)):  # 실제 생성한 두 프로세스만 소유한다.
            peer=cls(exe,data,output,role,args.port,args.port+offset,trace=True);peers.append(peer);peer.prepare()
        for peer in peers:peer.wait(lambda text:'LocalHost' in text and 'OpponentBot' in text,'두 참가자 로비')  # 실제 TCP 전송 완료를 확인한다.
        peers[0].action('click','Start Battle',10)
        for peer in peers:peer.wait(battle_ready,'전투 로그인',seconds=45);peer.observe('hp-battle')  # 전투 시작은 제품이 진행한다.
        for transfer in range(2):peers[1].action('script-command','SendBucks,1',10)  # 실제 원래 송금으로 건설 자금을 모은다.
        for peer in peers:peer.wait(lambda text:fields(text,'raw_sp')[0][1:3]==['8500','4500'],'양쪽 실제 송금',seconds=20)  # 숫자를 직접 쓰지 않는다.
        result['construction']=probe(peers)
        result['passed']=result['construction']['passed']
    except Exception as error:
        result['error']=repr(error)
        for peer in peers:  # 실패 상태도 살아 있는 자기 게임에서 수집한다.
            try:peer.observe('hp-failure')
            except Exception as nested:result.setdefault('observationErrors',[]).append(repr(nested))
    finally:
        for peer in reversed(peers):  # 원격부터 정상 종료하고 자기 Popen의 결과만 수집한다.
            try:peer.close()
            except Exception as error:result.setdefault('closeErrors',[]).append(repr(error))
        result['exits']={peer.role:peer.exit_code for peer in peers}
        result['protectedUnchanged']=before==protection()
        result['passed']=result['passed'] and result['exits']=={'host':0,'bot':0} and result['protectedUnchanged'] and not result.get('closeErrors')
        (output/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({key:value for key,value in result.items() if key!='construction'},ensure_ascii=False),flush=True)
    return 0 if result['passed'] else 1


if __name__=='__main__':
    raise SystemExit(main())
