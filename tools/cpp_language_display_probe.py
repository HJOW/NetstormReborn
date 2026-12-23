#!/usr/bin/env python3
"""격리 사용자로 실제 언어별 해상도·캠페인·스커미시 시작 화면을 기록한다."""
import argparse
import json
import os
from pathlib import Path
import subprocess
from build_european_languages import xlat_entries

# 공통 자료와 최신 CPP 실행 파일을 찾는 저장소 루트다.
ROOT = Path(__file__).resolve().parents[1]


def main():
    """이름으로 실제 메뉴를 누르고 화면/보고/종료 결과를 새 폴더에만 남긴다."""
    parser = argparse.ArgumentParser(description=__doc__)  # 원본·사용자 경로를 변경하지 않는 검사 인자다.
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--languages", default="korean,japanese,french,german,spanish,english")
    args = parser.parse_args()  # 이번 실행의 결과 폴더와 언어 순서다.
    output = args.output.resolve();output.mkdir(parents=True, exist_ok=False)  # 기존 증거를 덮지 않는다.
    results = {}  # 언어별 실제 종료와 주요 화면 도달 여부다.
    for language in args.languages.split(","):  # 각 언어는 별도 사용자 홈/프로세스를 사용한다.
        folder = output / language;folder.mkdir()  # 사용자 캐시와 보고도 다른 세션과 섞지 않는다.
        table = {} if language == "english" else xlat_entries((ROOT / f"assets/lang/{language}/xlat.{language}").read_text(encoding="utf-8-sig"))  # 메뉴 자체와 같은 공통 번역표다.
        labels = {"english":("Skirmish","Start"),"korean":("스커미시","시작"),"japanese":("スカーミッシュ","開始")}  # 공통 제품 메뉴와 설정 화면의 실제 표시 라벨이다.
        if language not in labels:  # 유럽어는 CPP 생성 문구와 같은 원천을 직접 읽는다.
            words = json.loads((ROOT / f"assets/lang/{language}/ui.json").read_text(encoding="utf-8"))["skirmish"]
            labels[language] = (words["title"],words["start"])
        steps = [(20,"click","Options"),(30,"click",table.get("Resolution","Resolution")),(40,"report","resolution"),
                 (41,"snapshot",str(folder / "resolution.bmp")),(50,"click","screen:50,50"),(54,"script-command","Tell,Blank"),
                 (60,"script-command","Tell,UCampaign"),(80,"report","campaign"),(81,"snapshot",str(folder / "campaign.bmp")),
                 (100,"click",labels[language][0]),(120,"report","setup"),(130,"click",labels[language][1]),
                 (900,"report","briefing"),(901,"snapshot",str(folder / "briefing.bmp"))]  # 실제 단추가 기존 모달을 닫게 하며 전투 시작 안내까지만 기다린다.
        script = folder / "steps.tsv";script.write_text("".join(f"{f}\t{op}\t{value}\n" for f,op,value in steps),encoding="utf-8")  # 실제 프레임 입력 순서다.
        settings = f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;SCREENW=1024;SCREENH=768;currentLanguage={language};skirmishAiCount=1"  # 게임 시작 옵션이며 실사용 설정을 읽거나 덮지 않는다.
        with (folder / "client.log").open("wb") as log:  # 창 프로그램의 로그는 결과 폴더로만 보낸다.
            process = subprocess.run([str(ROOT / "cpppj/build/bin/Release/Netstorm.exe"),"--run",str(ROOT / "assets/game-data"),"--window","--no-audio",
                "--frames","940","--set",settings,"--ui-script",str(script),"--ui-report",str(folder / "report.tsv")],cwd=ROOT,
                env=dict(os.environ,NETSTORM_USER_DATA=str(folder / "user")),stdout=log,stderr=log,timeout=100,creationflags=subprocess.CREATE_NO_WINDOW)  # 자기 자식에만 유한 시간 제한을 적용한다.
        report = (folder / "report.tsv").read_text(encoding="utf-8") if (folder / "report.tsv").exists() else ""  # 관측 실패를 성공으로 대체하지 않는다.
        final = report.split("\tbriefing\n",1)[-1] if "\tbriefing\n" in report else ""  # 단순 보고 존재와 실제 브리핑 도달을 구별한다.
        results[language] = dict(exit=process.returncode,briefingReport=bool(final),briefingReached="\nphase\t3\n" in final and "\npage\tA.\n" in final and "mission\tSkirmish\t" in final and "\nraw_html_button\t" in final)
        (output / "result.json").write_text(json.dumps(results,ensure_ascii=False,indent=2)+"\n",encoding="utf-8")
        print(language,results[language],flush=True)
    return int(any(row["exit"] or not row["briefingReached"] for row in results.values()))


if __name__ == "__main__":
    raise SystemExit(main())
