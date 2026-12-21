"""실제 TCP 벌프의 채집·내용물·줍기·내려놓기를 두 Client에서 관측한다."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import time

from cpp_lan_acid_probe import ROOT, AcidPeer, select_legal_site
from cpp_lan_opponent import Peer, fields, battle_ready, owned_objects, open_priest_construct
from cpp_deck_reactivation_smoke import protection


class BulfPeer(AcidPeer):
    """벌프와 실제 에너지 공급 기술을 격리 Fort에 준비한다."""
    technology_types=(135,77)  # CreateAt의 일반 MP 금지는 우회하지 않고 실제 생산만 사용한다.


def construct(peers,submenu,kind,asset,hp,name):
    """사제의 현재 메뉴·커서 판정으로 건설하고 양쪽 완성 HP를 확인한다."""
    host=peers[0]
    open_priest_construct(host,name+"-priest")
    host.action("click","Construct",10)
    host.action("click",submenu,10)
    report=host.observe(name+"-menu")
    choices=[row for row in fields(report,"raw_menu_item") if row[5]=="1" and "Thunder" in row[6]]
    if len(choices)!=1:raise AssertionError(f"{name} 실제 메뉴 한 항목 필요")
    choice=choices[0]
    host.action("click",f"menu-command:{int(choice[3]):x},{int(choice[4]):x}",10)
    site=select_legal_site(host,kind,name+"-preview")
    host.action("click",f"screen:{site[0]},{site[1]}",120)
    for peer in peers:  # 두 실행본의 실제 건설 후처리와 최대 HP를 확인한다.
        peer.wait(lambda text:any(row["hp"]==hp for row in owned_objects(text,asset)),name+" 완성",seconds=60)
    return site


def produce(peers,kind,label,asset,hp,name,target=None):
    """워크샾에 실제 생산을 등록하고 현재 아이콘에서 완성 객체를 배치한다."""
    host=peers[0]
    host.action("right","world:thunderFactory",10)
    if not any(row[5]=="1" and row[6]=="Put Knowledge into Production" for row in fields(host.report(),"raw_menu_item")):
        host.action("right","world:thunderFactory",10)  # 남아 있던 선택 해제와 실제 메뉴 열기를 구별한다.
    host.action("click","Put Knowledge into Production",10)
    host.observe(name+"-research")
    host.action("click",label,30)
    host.wait(lambda text:any(row[2]==str(kind) for row in fields(text,"raw_production_item")),name+" 생산 아이콘",seconds=35)
    host.action("click",f"production:{kind}",10)
    if target is None:
        site=select_legal_site(host,kind,name+"-preview")
        host.action("click",f"screen:{site[0]},{site[1]}",120)
    else:
        place=f"placement-near:{int(target[0])},{int(target[1])}"
        host.action("up",place,8)
        report=host.observe(name+"-preview")
        cursor=fields(report,"raw_cursor")
        if not cursor or cursor[0][1:3]!=["1",str(kind)] or cursor[0][8:11]!=["1","1","1"]:raise AssertionError(name+" 실제 공급/공간 허용 필요")
        site=dict(request=place,cell=cursor[0][4:6])
        host.action("click",place,120)
    for peer in peers:  # 실제 같은 종류·소유자·HP의 TCP 수신을 기다린다.
        peer.wait(lambda text:any(row["hp"]==hp for row in owned_objects(text,asset)),name+" 완성",seconds=60)
    return site


def bulf_rows(text):
    """하나의 실제 소유자1 벌프 행만 선택한다."""
    return [row for row in fields(text,"object") if row[1].lower()=="bulf" and row[2]=="1"]


def carried_rows(text):
    """표시 객체의 기본값 대신 같은 벌프 SID의 실제 내용물 Form을 읽는다."""
    ids={row[0] for row in bulf_rows(text)}
    return [row for row in fields(text,"raw_carrier_state") if row[0] in ids]


def has_crystal(text):
    """실제 Form·운반물 mask·원문 nugget TYPE가 함께 일치해야 한다."""
    return any(int(row[2]) and int(row[4])&0x20 and row[6].lower()=="nugget" for row in carried_rows(text))


def empty_carrier(text):
    """보고가 누락된 상태를 빈 운반체로 세지 않는다."""
    rows=carried_rows(text)
    return len(rows)==1 and rows[0][2]=="0"


def select_for_move(host):
    """출현 중인 이동 예약이 끝난 뒤 실제 좌클릭의 모드5를 확인한다."""
    end=time.monotonic()+15
    while time.monotonic()<end:  # 출현 애니메이션 중의 선택을 이동 가능으로 추정하지 않는다.
        host.action("click","world:bulf",10)
        report=host.report()
        rows=bulf_rows(report)
        if len(rows)==1 and any(item[0]==rows[0][0] and item[1]=="5" for item in fields(report,"raw_input")):return
        host.call("netstorm_wait_frames",frames=60)
    host.observe("carrier-move-selection-rejected")
    raise AssertionError("실제 벌프 이동 선택 모드5에 도달하지 못함")


def connect_geyser(peers,target):
    """현재 무료 다리를 실제로 배치해 벌프와 간헐천의 그래프를 연결한다."""
    host=peers[0]
    goal=f"cell:{int(float(target[3]))-1},{int(float(target[4]))-1}"
    placed=[]
    for step in range(18):  # 서로 다른 섬 모양에서도 유한 수의 실제 조각만 사용한다.
        select_for_move(host)
        host.action("up",goal,5)
        report=host.observe(f"carrier-geyser-hover-{step}")
        hover=fields(report,"raw_carrier_hover")
        if hover and hover[0][6]==target[0] and hover[0][7]=="1":return placed
        host.action("right","world:bulf",5)
        host.wait(lambda text:fields(text,"raw_production_bridge") and fields(text,"raw_production_bridge")[0][2]=="2","자연 완성된 첫 다리 조각",seconds=25)
        previous={row[0] for row in fields(host.report(),"object") if row[1].lower()=="bridge"}
        host.action("click","production:82",8)
        placement=f"placement-reach:{int(float(target[3]))},{int(float(target[4]))}"
        host.action("up",placement,8)
        preview=host.observe(f"carrier-bridge-preview-{step}")
        cursor=fields(preview,"raw_cursor")
        if not cursor or cursor[0][1:3]!=["1","82"]:raise AssertionError("연결 다리의 실제 합법 미리보기 필요")
        host.action("click",placement,30)
        for peer in peers:  # 원격에 실제 새로운 다리 SID가 도달한 뒤 다음 그래프를 확인한다.
            peer.wait(lambda text:any(row[1].lower()=="bridge" and row[0] not in previous for row in fields(text,"object")),"연결 다리 원격 수신",seconds=20)
        placed.append(dict(step=step,cursor=cursor,piece=fields(preview,"raw_piece")))
    raise AssertionError("실제 다리18조각 뒤에도 간헐천 그래프 연결 안 됨")


def pickup_ground(peers,crystal):
    """바닥의 같은 결정을 향한 이동과 도착 후 직접 줍기 클릭을 구별한다."""
    host=peers[0]
    goal=f"cell:{int(crystal['x'])},{int(crystal['y'])}"
    for attempt in range(4):  # Drop 직후 피하기 이동 중이면 도착 뒤 같은 실제 입력을 다시 보낸다.
        select_for_move(host)
        host.action("up",goal,5)
        host.observe(f"carrier-pickup-hover-{attempt}")
        host.action("click",goal,20)
        deadline=time.monotonic()+6
        while time.monotonic()<deadline:  # 비동기 요청 수용을 실제 내용물 생성과 혼동하지 않는다.
            if has_crystal(host.report()):break
            host.call("netstorm_wait_frames",frames=20)
        if has_crystal(host.report()):break
    else:raise AssertionError("도착/직접 클릭4회 뒤에도 실제 결정 줍기 안 됨")
    for peer in peers:  # 운반 중 표시용 nugget 자식은 허용하고 이전 바닥 SID의 제거를 확인한다.
        peer.wait(lambda text:has_crystal(text) and all(row["sid"]!=crystal["sid"] for row in owned_objects(text,"nugget",None)),"실제 결정 Form/바닥 SID 제거",seconds=30)


def probe(peers):
    """실제 벌프의 간헐천 채집 뒤 Drop→Pickup→Drop의 원격 결과를 확인한다."""
    host,bot=peers
    temple=construct(peers,"Temple",125,"thunderVortex",5000,"carrier-temple")
    workshop=construct(peers,"Workshop",88,"thunderFactory",4000,"carrier-workshop")
    resources=host.observe("carrier-resource-sites")
    priest=owned_objects(resources,"priest")[0]
    geysers=[row for row in fields(resources,"raw_resource") if int(row[5])>0]
    if not geysers:raise AssertionError("현재 실제 자원이 있는 간헐천 없음")
    geysers.sort(key=lambda row:(float(row[3])-priest["x"])**2+(float(row[4])-priest["y"])**2)
    target=geysers[0]
    landing=(float(target[3]),float(target[4]))
    generator=produce(peers,77,"Thunder Generator","thunderBattery",700,"carrier-generator",landing)
    bulf=produce(peers,135,"Bulf","bulf",800,"carrier-bulf",landing)
    before=host.observe("carrier-before-mining")
    if not empty_carrier(before):raise AssertionError("채집 전 실제 벌프의 빈 운반물 보고 필요")
    bridges=connect_geyser(peers,target)
    host.action("click",f"cell:{int(float(target[3]))-1},{int(float(target[4]))-1}",30)
    host.observe("carrier-mining-target")
    host.wait(has_crystal,"벌프의 실제 채집 운반물",seconds=60)
    mined=[peer.observe("carrier-mined") for peer in peers]
    host.action("right","world:bulf",10)
    menu=host.observe("carrier-first-drop-menu")
    choices=[row for row in fields(menu,"raw_menu_item") if row[5]=="1" and "Drop" in row[6] and "Storm Crystal" in row[6]]
    if len(choices)!=1:raise AssertionError("실제 벌프의 Drop Storm Crystal 한 항목 필요")
    choice=choices[0]
    host.action("click",f"menu-command:{int(choice[3]):x},{int(choice[4]):x}",20)
    for peer in peers:  # 실제 내용물 제거와 월드 결정 생성이 함께 전파돼야 한다.
        peer.wait(lambda text:owned_objects(text,"nugget",None) and empty_carrier(text),"첫 실제 결정 내려놓기",seconds=30)
    dropped=[peer.observe("carrier-first-dropped") for peer in peers]
    crystal=owned_objects(dropped[0],"nugget",None)[0]
    pickup_ground(peers,crystal)
    picked=[peer.observe("carrier-picked") for peer in peers]
    if carried_rows(picked[0])!=carried_rows(picked[1]):raise AssertionError("다시 주운 운반물 Form/종류/인자의 원격 불일치")
    host.action("right","world:bulf",10)
    menu=host.observe("carrier-second-drop-menu")
    choices=[row for row in fields(menu,"raw_menu_item") if row[5]=="1" and "Drop" in row[6] and "Storm Crystal" in row[6]]
    if len(choices)!=1:raise AssertionError("다시 주운 실제 결정의 Drop 항목 필요")
    choice=choices[0]
    host.action("click",f"menu-command:{int(choice[3]):x},{int(choice[4]):x}",20)
    for peer in peers:  # 다시 생성된 결정과 빈 운반체의 두 실제 결과를 확인한다.
        peer.wait(lambda text:owned_objects(text,"nugget",None) and empty_carrier(text),"두 번째 실제 결정 내려놓기",seconds=30)
    final=[peer.observe("carrier-final") for peer in peers]
    balances=[fields(text,"raw_sp")[0][1:] for text in mined+picked+final]
    if any(value!=balances[0] for value in balances):raise AssertionError("채집 운반물의 줍기/내려놓기에서 양쪽 SP 보존 불일치")
    if owned_objects(final[0],"nugget",None)!=owned_objects(final[1],"nugget",None):raise AssertionError("최종 실제 결정 SID/좌표 원격 수신 불일치")
    return dict(temple=temple,workshop=workshop,generator=generator,bulf=bulf,geyser=target,bridges=bridges,
                mined=[carried_rows(text) for text in mined],picked=[carried_rows(text) for text in picked],
                dropped=[owned_objects(text,"nugget",None) for text in final],sp=[fields(text,"raw_sp") for text in final])


def main():
    """새 격리 자료만 사용해 실제 두 Client의 실행과 종료를 관리한다."""
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--port",type=int,default=24780)
    args=parser.parse_args()
    if not 1024<=args.port<=65530:parser.error("port는1024..65530 범위여야 합니다")
    output=args.output.resolve();output.mkdir(parents=True,exist_ok=False)
    before=protection();data=output/"game";shutil.copytree(ROOT/"assets/game-data",data)
    exe=ROOT/"cpppj/build/bin/Release/Netstorm.exe"
    peers=[];result=dict(passed=False,exeSha256=hashlib.sha256(exe.read_bytes()).hexdigest(),technologySetup="격리 Fort의 실제 GetTechnology,135/77")
    try:
        for role,cls,offset in (("host",BulfPeer,2),("bot",Peer,3)):  # 실제 생성한 두 소유 프로세스만 정리한다.
            peer=cls(exe,data,output,role,args.port,args.port+offset,trace=True);peers.append(peer);peer.prepare()
        for peer in peers:peer.wait(lambda text:"LocalHost" in text and "OpponentBot" in text,"두 참가자 로비 명단")  # 실제 명단 수신을 확인한다.
        peers[0].action("click","Start Battle",10)
        for peer in peers:peer.wait(battle_ready,"전투 로그인14",seconds=45);peer.observe("battle")  # 일반 전투와 메뉴 준비를 구별한다.
        for transfer in range(2):peers[1].action("script-command","SendBucks,1",10)  # 실제 자금 송금만 사용한다.
        for peer in peers:peer.wait(lambda text:fields(text,"raw_sp")[0][1:3]==["8500","4500"],"실제 양쪽 송금",seconds=20)  # 송금 요청 뒤 양쪽 확정을 확인한다.
        result["carrier"]=probe(peers)
        result["passed"]=True
    except Exception as error:
        result["error"]=repr(error)
        for peer in peers:  # 실패 시 현재 상태를 보존하며 성공 결과를 보충하지 않는다.
            try:peer.observe("failure")
            except Exception as nested:result.setdefault("observationErrors",[]).append(repr(nested))
    finally:
        for peer in reversed(peers):  # 상대부터 소유 프로세스의 정상 종료를 회수한다.
            try:peer.close()
            except Exception as error:result.setdefault("closeErrors",[]).append(repr(error))
        result["exits"]={peer.role:peer.exit_code for peer in peers};result["protectedUnchanged"]=before==protection()
        result["passed"]=result["passed"] and result["exits"]=={"host":0,"bot":0} and result["protectedUnchanged"] and not result.get("closeErrors")
        (output/"result.json").write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(result,ensure_ascii=False),flush=True)
    return 0 if result["passed"] else 1


if __name__=="__main__":
    raise SystemExit(main())
