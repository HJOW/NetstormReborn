"""격리 Fort의 실제 기술 명령과 TCP 두 Client로 애시드 바리케이드 회전을 확인한다."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil

from cpp_lan_opponent import Peer, fields, battle_ready, owned_objects, open_priest_construct, select_legal_site as select_nearby_site
from cpp_deck_reactivation_smoke import protection

ROOT=Path(__file__).resolve().parents[1]  # 제품과 읽기 전용 배포 에셋의 저장소 경로다.


def select_legal_site(peer,kind,name):
    """기존 가까운 후보 뒤 임의 섬의 넓은 지면을 실제 커서 Query로 탐색한다."""
    try:return select_nearby_site(peer,kind,name)
    except AssertionError:
        for y in range(280,641,32):  # 무작위 시작 섬의 아래쪽 화면을 유한 간격으로 살핀다.
            for x in range(300,901,32):  # 지형·건설·에너지 판정은 제품의 같은 현재 미리보기가 수행한다.
                peer.action("pointer",f"0,{x},{y}",2)
                rows=fields(peer.report(),"raw_cursor")
                if rows and rows[0][1:3]==["1",str(kind)] and rows[0][8:11]==["1","1","1"]:
                    peer.observe(name+"-wide")
                    return x,y
        peer.observe(name+"-wide-rejected")
        raise AssertionError(f"TYPE{kind} 넓은 후보에도 실제 허용 위치 없음")


class AcidPeer(Peer):
    """호스트 Fort에만 원문 기술 획득 명령의 시험 전제를 준비한다."""

    technology_types=(145,76)  # 기본 애시드/에너지 기술이며 다른 시험은 자기 실제 종류만 명시한다.

    def prepare(self):
        """Fort에서 기술을 얻고 저장한 뒤 실제 로컬 대기실로 들어간다."""
        self.request("initialize",dict(protocolVersion="2025-06-18",capabilities={},clientInfo=dict(name="lan-acid",version="1")))
        self.wait(lambda text:"phase\t0\n" in text,"메인 메뉴")
        self.action("click","Multiplayer",30)
        self.action("text","LocalHost")
        self.action("click","screen:480,420",15)
        self.observe("fort-before-technology")
        for kind in self.technology_types:  # 해당 시험의 생산·에너지 기술만 같은 원문 명령으로 준비한다.
            self.action("script-command",f"GetTechnology,{kind}",15)
            self.observe(f"fort-technology-notice-{kind}")
            self.action("click-if","OK",10)
        self.observe("fort-after-technology")
        self.action("click","screen:40,746")
        self.action("click","Host Local Battle",12)


def probe(peers):
    """실제 Rain Temple과 같은 편 두 시설을 생산·연결하고 원격 프레임을 읽는다."""
    host,bot=peers
    open_priest_construct(host,"acid-priest-menu")
    host.action("click","Construct",10)
    host.action("click","Temple",10)
    menu=host.observe("acid-temple-menu")
    choices=[row for row in fields(menu,"raw_menu_item") if row[5]=="1" and "Rain" in row[6]]
    if len(choices)!=1:raise AssertionError("현재 레인 신전 메뉴 한 항목 필요")
    selected=choices[0]
    host.action("click",f"menu-command:{int(selected[3]):x},{int(selected[4]):x}",10)
    site=select_legal_site(host,124,"acid-temple-preview")
    host.action("click",f"screen:{site[0]},{site[1]}",120)
    for peer in peers:  # 실제 양끝의 원문 건설·최대HP 후처리를 기다린다.
        peer.wait(lambda text:any(row["hp"]==5000 for row in owned_objects(text,"rainVortex")),"레인 신전 완성",seconds=60)
    open_priest_construct(host,"acid-workshop-priest")
    host.action("click","Construct",10)
    host.action("click","Workshop",10)
    menu=host.observe("acid-workshop-menu")
    choices=[row for row in fields(menu,"raw_menu_item") if row[5]=="1" and "Rain" in row[6]]
    if len(choices)!=1:raise AssertionError("현재 레인 워크샾 메뉴 한 항목 필요")
    selected=choices[0]
    host.action("click",f"menu-command:{int(selected[3]):x},{int(selected[4]):x}",10)
    workshop=select_legal_site(host,87,"acid-workshop-preview")
    host.action("click",f"screen:{workshop[0]},{workshop[1]}",120)
    for peer in peers:  # 기술 보유와 별개인 실제 생산용 워크샾 완성을 기다린다.
        peer.wait(lambda text:any(row["hp"]==4000 for row in owned_objects(text,"rainFactory")),"레인 워크샾 완성",seconds=60)
    host.action("right","world:rainFactory",10)
    host.action("click","Put Knowledge into Production",10)
    host.observe("acid-generator-research-menu")
    host.action("click","Rain Generator",30)
    host.wait(lambda text:any(row[2]=="76" for row in fields(text,"raw_production_item")),"실제 레인 제네레이터 생산 아이콘",seconds=35)
    host.action("click","production:76",10)
    generator=select_legal_site(host,76,"acid-generator-preview")
    host.action("click",f"screen:{generator[0]},{generator[1]}",120)
    for peer in peers:  # 실제 완성된 공급자만 후속 배치의 에너지 원천으로 사용한다.
        peer.wait(lambda text:any(row["hp"]==700 for row in owned_objects(text,"rainBattery")),"레인 제네레이터 완성",seconds=60)
    host.action("right","world:rainFactory",10)
    if not any(row[5]=="1" and row[6]=="Put Knowledge into Production" for row in fields(host.report(),"raw_menu_item")):
        host.action("right","world:rainFactory",10)  # 첫 우클릭이 남아 있던 선택만 해제한 경우 실제 메뉴를 다시 연다.
    host.action("click","Put Knowledge into Production",10)
    host.observe("acid-research-menu")
    host.action("click","Acid Barricade",30)
    host.wait(lambda text:any(row[2]=="145" for row in fields(text,"raw_production_item")),"실제 애시드 바리케이드 생산 아이콘",seconds=35)
    host.action("click","production:145",10)
    first_site=select_legal_site(host,145,"acid-first-preview")
    host.action("click",f"screen:{first_site[0]},{first_site[1]}",120)
    host.wait(lambda text:len(owned_objects(text,"rainFence"))==1,"첫 바리케이드",seconds=35)
    first=owned_objects(host.report(),"rainFence")[0]
    x,y=int(first["x"]),int(first["y"])
    host.action("click","production:145",10)
    second=None
    for dx,dy in ((3,0),(4,0),(5,0),(6,0),(-3,0),(-4,0),(0,3),(0,4),(0,-3),(0,-4)):  # 실제 커서 허용을 읽어 가까운 두 번째 위치를 고른다.
        if not (0<x+dx<256 and 0<y+dy<256):continue
        host.action("pointer",f"0,{first_site[0]+dx*16},{first_site[1]+dy*16}",8)
        rows=fields(host.report(),"raw_cursor")
        if rows and rows[0][1:3]==["1","145"] and rows[0][8:11]==["1","1","1"]:
            second=(first_site[0]+dx*16,first_site[1]+dy*16)
            break
    if second is None:raise AssertionError("두 번째 시설의 실제 허용 위치 없음")
    host.observe("acid-second-preview")
    host.action("click",f"screen:{second[0]},{second[1]}",120)
    for peer in peers:  # 두 시설 모두 실제 TCP 방송 수신의 동일 SID로 관측돼야 한다.
        peer.wait(lambda text:len(owned_objects(text,"rainFence"))==2 and all(row["hp"]==700 for row in owned_objects(text,"rainFence")),"두 바리케이드 완성/수신",seconds=35)
    frames=[{},{}]
    for sample in range(50):  # 게임 프레임은 제품이 진행하며 그림 프레임만 읽어 별도 집계한다.
        for index,peer in enumerate(peers):  # 양쪽은 각각 현재 프레임을 진행하고 자기 보고만 읽는다.
            peer.call("netstorm_wait_frames",frames=3)
            report=peer.report()
            for row in fields(report,"object"):  # 서버와 원격 Client의 실제 시설 SID별 동적 그림 값이다.
                if row[1].lower()=="rainfence" and row[2]=="1":frames[index].setdefault(row[0],set()).add(row[8])
        if sample%10==0:
            for peer in peers:peer.observe(f"acid-sample-{sample}")  # 중간 그림과 HP를 같은 이름으로 보존한다.
    final=[peer.observe("acid-final") for peer in peers]
    objects=[owned_objects(text,"rainFence") for text in final]
    if objects[0]!=objects[1] or len(objects[0])!=2:raise AssertionError("두 시설 SID/좌표/HP 수신 불일치")
    if any(len(side)!=2 or any(len(values)<2 for values in side.values()) for side in frames):raise AssertionError("양쪽 두 시설 각각의 실제 회전 그림 변화 부족")
    return dict(templeSite=site,generatorSite=generator,workshopSite=workshop,firstSite=first_site,secondSite=second,objects=objects,frames=[{sid:sorted(values) for sid,values in side.items()} for side in frames])


def main():
    """새 사본/사용자 폴더만 쓰고 자기 두 프로세스의 종료까지 수집한다."""
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--port",type=int,default=23380)
    args=parser.parse_args()
    if not 1024<=args.port<=65530:parser.error("port는1024..65530 범위여야 합니다")
    output=args.output.resolve();output.mkdir(parents=True,exist_ok=False)
    before=protection();data=output/"game";shutil.copytree(ROOT/"assets/game-data",data)
    exe=ROOT/"cpppj/build/bin/Release/Netstorm.exe"
    peers=[];result=dict(passed=False,exeSha256=hashlib.sha256(exe.read_bytes()).hexdigest(),technologySetup="격리 Fort의 실제 GetTechnology,145/76")
    try:
        for role,cls,offset in (("host",AcidPeer,2),("bot",Peer,3)):  # 처음 만든 실제 프로세스만 종료 목록에 보관한다.
            peer=cls(exe,data,output,role,args.port,args.port+offset,trace=True);peers.append(peer);peer.prepare()
        for peer in peers:peer.wait(lambda text:"LocalHost" in text and "OpponentBot" in text,"두 참가자 로비 명단")  # 실제 두 명단의 전송 완료를 기다린다.
        peers[0].action("click","Start Battle",10)
        for peer in peers:peer.wait(battle_ready,"전투 로그인14",seconds=45);peer.observe("battle")  # 로비 표시와 실제 전투 시작을 구별한다.
        for transfer in range(2):peers[1].action("script-command","SendBucks,1",10)  # 실제 원문1000SP 송금 두 번으로 시설/에너지 시험 자금을 모은다.
        for peer in peers:peer.wait(lambda text:fields(text,"raw_sp")[0][1:3]==["8500","4500"],"실제 양쪽 송금8500/4500",seconds=20);peer.observe("funded")  # 송금 요청과 원격 잔액 확정을 별도로 확인한다.
        result["rotation"]=probe(peers)
        result["passed"]=True
    except Exception as error:
        result["error"]=repr(error)
        for peer in peers:  # 실패 시에도 살아 있는 자기 Client의 마지막 실제 상태를 보존한다.
            try:peer.observe("failure")
            except Exception as nested:result.setdefault("observationErrors",[]).append(repr(nested))
    finally:
        for peer in reversed(peers):  # 상대부터 정상 종료해 호스트의 관측 뒤 정리 영향을 최소화한다.
            try:peer.close()
            except Exception as error:result.setdefault("closeErrors",[]).append(repr(error))
        result["exits"]={peer.role:peer.exit_code for peer in peers};result["protectedUnchanged"]=before==protection()
        result["passed"]=result["passed"] and result["exits"]=={"host":0,"bot":0} and result["protectedUnchanged"] and not result.get("closeErrors")
        (output/"result.json").write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(json.dumps(result,ensure_ascii=False),flush=True)
    return 0 if result["passed"] else 1


if __name__=="__main__":
    raise SystemExit(main())
