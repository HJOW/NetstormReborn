"""실제 R 메타 두 참가자의 옵션·좌우 태그·정렬 메뉴를 관측한다."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import time

from cpp_lan_typing_probe import ROOT, run_menu
from cpp_lan_opponent import fields
from cpp_deck_reactivation_smoke import protection


def observe(path):
    """동일 프레임 보고에서 실제 옵션과 활성 메뉴만 읽는다."""
    source=path.read_text(encoding="utf-8")
    markers=list(re.finditer(r"(?m)^frame\t(\d+)\t([^\n]*)\n",source))
    result=[]
    for index,marker in enumerate(markers):  # 다른 프레임의 같은 Gump를 합치지 않는다.
        report=source[marker.end():markers[index+1].start() if index+1<len(markers) else len(source)]
        result.append(dict(frame=int(marker[1]),tag=marker[2],page=fields(report,"page"),battle=fields(report,"raw_nsinfo_battle"),
                           headings=fields(report,"raw_menu_heading"),items=[row for row in fields(report,"raw_menu_item") if row[5]=="1"]))
    return result


def client_run(output,data,role,port):
    """실제 클릭·오른쪽 클릭과 유한 종료만 예약한다."""
    folder=output/role
    folder.mkdir()
    steps=[(5,"snapshot",str(folder/"ready.bmp")),(20,"click","Multiplayer"),(40,"text","MetaHost" if role=="host" else "MetaBot"),
           (55,"click","screen:480,420"),(100,"test-local-server-search","local")]
    for frame in range(150,751,30):  # 실제 남아 있는 로그인 안내만 닫는다.
        steps.append((frame,"click-if","OK"))
    if role=="bot":steps.append((700,"script-command",f"Config,gameServerPort={port+99}"))
    steps.append((760,"click","screen:350,110" if role=="host" else "screen:260,140"))
    if role=="host":
        steps.extend([(820,"click","screen:20,482"),(900,"right","screen:44,44"),(1000,"click","screen:110,423"),
                      (1060,"click","Show Only Changed Options"),(1140,"click","screen:110,423"),(1200,"click","Show All Options"),
                      (1280,"click","screen:45,617"),(1360,"click","Sun"),(1420,"click","Sun Disc Thrower"),
                      (1600,"click","screen:65,617"),(1640,"click","Yes"),(1670,"right","screen:100,85"),(1700,"click","No")])
    for frame,tag in ((790,"room"),(850,"left"),(950,"right"),(1020,"sort-menu"),(1100,"sort-changed"),(1160,"sort-menu-again"),
                      (1240,"sort-all"),(1320,"exclude-menu"),(1400,"exclude-sun"),(1460,"excluded"),(1620,"remove-menu"),
                      (1690,"kickoff-menu"),(1740,"removed"),(1900,"end")):  # 실제 입력 뒤 같은 이름의 구간에서 양쪽 수신·표시를 비교한다.
        steps.extend([(frame,"report",tag),(frame+1,"snapshot",str(folder/f"{tag}.bmp"))])
    script=folder/"steps.tsv"
    script.write_text("".join(f"{frame}\t{op}\t{arg}\n" for frame,op,arg in sorted(steps)),encoding="utf-8")
    settings=(f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;SCREENW=1024;SCREENH=768;currentLanguage=english;passedDiags=1;tracelevel=29;"
              f"registeredSubId={7357003 if role=='host' else 7357004};lastMultiplayerFort=Meta{role};rootServerBasePort={port};rootServerBroadcastPort={port+1};gameServerPort={port+(99 if role=='host' else 101)}")
    command=[str(ROOT/"cpppj/build/bin/Release/Netstorm.exe"),"--run",str(data),"--window","--no-audio","--set",settings,"--frames","2200","--ui-script",str(script),"--ui-report",str(folder/"report.tsv")]
    with (folder/"client.log").open("wb") as log:
        return run_menu(command,cwd=data,env=dict(os.environ,NETSTORM_USER_DATA=str(folder/"user")),log=log,ready_file=folder/"ready.bmp",timeout=110)


def main():
    """새 게임 사본과 사용자 폴더로만 실제 두 프로세스를 실행한다."""
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output",type=Path,required=True)
    parser.add_argument("--port",type=int,default=22780)
    args=parser.parse_args()
    if not 1024<=args.port<=65434:parser.error("port는1024..65434 범위여야 합니다")
    output=args.output.resolve()
    output.mkdir(parents=True,exist_ok=False)
    before=protection()
    data=output/"game"
    shutil.copytree(ROOT/"assets/game-data",data)
    shutil.copy2(ROOT/"cpppj/build/bin/Release/R.exe",data/"R.exe")
    (data/"d/user.cfg").write_text(f"rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={args.port}\nrootServerBroadcastPort={args.port+1}\n",encoding="utf-8")
    result={"passed":False}
    with (output/"server.log").open("wb") as log:
        server=subprocess.Popen([str(data/"R.exe"),"lan"],cwd=data,env=dict(os.environ,NETSTORM_USER_DATA=str(output/"server-user")),stdout=log,stderr=log,creationflags=subprocess.CREATE_NO_WINDOW)
        try:
            time.sleep(1)
            with ThreadPoolExecutor(max_workers=2) as pool:
                host=pool.submit(client_run,output,data,"host",args.port)
                deadline=time.monotonic()+30
                while not (output/"host/ready.bmp").exists():  # 첫 Client의 실제 UI 진입 뒤 상대를 띄워 초기 로딩 편차로 방장이 바뀌지 않게 한다.
                    if host.done():host.result();raise RuntimeError("호스트 첫 프레임 이전 종료")
                    if time.monotonic()>deadline:raise TimeoutError("호스트 첫 프레임 대기 초과")
                    time.sleep(.05)
                bot=pool.submit(client_run,output,data,"bot",args.port)
                for role,task in (("host",host),("bot",bot)):  # 한쪽 오류 뒤에도 다른 소유 Client의 유한 종료를 회수한다.
                    try:result[role]=task.result()
                    except Exception as error:result[role]={"error":repr(error)}
            result["observations"]={role:observe(output/role/"report.tsv") for role in ("host","bot")}
            def point(role,tag):
                """중복/누락 보고와 다른 전투 패널을 성공으로 대신하지 않는다."""
                matches=[row for row in result["observations"][role] if row["tag"]==tag]
                if len(matches)!=1:raise AssertionError(f"{role}/{tag} 보고 누락 또는 중복")
                row=matches[0]
                panels=[panel for panel in row["battle"] if panel[6]]
                if len(panels)!=1:raise AssertionError(f"{role}/{tag} 실제 전투 옵션 한 패널 필요")
                return row,panels[0],bytes.fromhex(panels[0][6])
            initial=point("host","room")[2]
            left=point("host","left")[2]
            right=point("host","right")[2]
            excluded=[point(role,"excluded")[2] for role in ("host","bot")]
            ended=[point(role,"end")[2] for role in ("host","bot")]
            result["checks"]={"leftMapSize":initial[6]==2 and left[6]==3 and point("bot","left")[2][6]==3,
                              "rightColor":left!=right and left[:0x47]==right[:0x47] and left[0x4f:]==right[0x4f:] and point("bot","right")[2]==right,
                              "sortRoundTrip":point("host","sort-changed")[1][3]=="1" and point("host","sort-all")[1][3]=="2",
                              "excludedSynced":excluded[0]==excluded[1] and excluded[0][0x16:0x18]==bytes((1,71)),
                              "removedSynced":ended[0]==ended[1] and ended[0][0x16]==0,
                              "rightKickoffMenu":any("Kickoff" in item[-1] and "MetaBot" in item[-1] for item in point("host","kickoff-menu")[0]["headings"]),
                              "stillMeta":all(point(role,"end")[0]["page"]==[["meta"]] for role in ("host","bot"))}
            result["passed"]=all(result["checks"].values()) and all(result[role].get("exit")==0 for role in ("host","bot"))
        except Exception as error:
            result["error"]=repr(error)
        finally:
            if server.poll() is None:server.kill();server.wait(timeout=10)
            result["protectedUnchanged"]=before==protection()
            result["passed"]=result["passed"] and result["protectedUnchanged"]
            (output/"result.json").write_text(json.dumps(result,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
    print(json.dumps({key:value for key,value in result.items() if key!="observations"},ensure_ascii=False),flush=True)
    return 0 if result["passed"] else 1


if __name__=="__main__":
    raise SystemExit(main())
