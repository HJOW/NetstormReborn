#!/usr/bin/env python3
"""실제 cpppj 창에서 커스텀 맵 새 포맷 nsmap(22차)의 편집·저장·Test Battle·사용자 캠페인을 확인한다.

사용: python tools/mcp_cpp_nsmap_smoke.py --output extracted/<새 폴더> [--case 이름] [--exe Netstorm.exe] [--game 게임 폴더]
--case를 빼면 모든 경우를 게임 창 여러 개로 동시에 실행한다. 사용자 폴더는 결과 폴더 안에 따로 둔다.
게임 창이 뜨므로 AGENTS.md의 실행 확인 규칙(예외 호스트 또는 사용자 확인)을 따른다. (2026-12-31 CP-NSMAP-3~6 확인용으로 추가)
"""
import argparse
import base64
import json
import os
import re
import subprocess
import sys
import threading
from pathlib import Path

import nsmap_check as nsmap
from mcp_cpp_smoke import McpClient

# 저장소 최상위 폴더 경로이다. (2026-12-31 CP-NSMAP-3)
ROOT = Path(__file__).resolve().parents[1]


class Game:
    """MCP로 조작하는 게임 창 하나이다. (2026-12-31 CP-NSMAP-3)"""

    def __init__(self, options, name, language="korean"):
        """따로 둔 사용자 폴더로 게임을 켜고 메인 메뉴가 나올 때까지 기다린다."""
        self.output = options.output.resolve() / name
        self.user, self.maps = self.output / "user", self.output / "user" / "CustomMaps" / "D"
        self.output.mkdir(parents=True, exist_ok=True)
        settings = f"currentLanguage={language};WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;maxFPS=60"
        self.client = McpClient([str(options.exe.resolve()), "--run", str(options.game.resolve()), "--mcp", "--window", "--no-audio", "--set", settings],
                                dict(os.environ, NETSTORM_USER_DATA=str(self.user)))
        self.watchdog = threading.Timer(150, self.client.process.kill)  # 응답이 멈추면 이번에 연 게임만 끝낸다.
        self.watchdog.start()
        self.client.request("initialize", {"protocolVersion": "2024-11-05", "capabilities": {}, "clientInfo": {"name": "nsmap", "version": "1"}})
        self.client.notify("notifications/initialized")
        self.home()

    def call(self, name, **arguments):
        """도구를 부른다. 도구가 알린 오류는 실패로 본다."""
        reply = self.client.call(name, **arguments)
        if reply.get("isError"):
            raise RuntimeError(str(reply)[:500])
        return reply

    def rows(self):
        """현재 상태 보고를 이름별 행으로 모은다."""
        result = {}
        for line in self.call("netstorm_report")["content"][0]["text"].splitlines():
            fields = line.split("\t")
            result.setdefault(fields[0], []).append(fields[1:])
        return result

    def wait(self, ready, what):
        """조건이 맞을 때까지 프레임을 진행한다."""
        for _ in range(90):
            state = self.rows()
            if ready(state):
                return state
            self.call("netstorm_wait_frames", frames=10, screenshot=False)
        raise RuntimeError(f"기다리던 상태가 되지 않음: {what}")

    def frames(self, count):
        """정해진 프레임만큼 진행한다."""
        self.call("netstorm_wait_frames", frames=count, screenshot=False)

    def home(self):
        """메인 메뉴의 Edit 버튼이 보일 때까지 기다린다."""
        self.wait(lambda state: state.get("page") == [["main"]] and any(row[0] in ("편집", "Edit") for row in state.get("control", [])), "메인 메뉴")
        self.frames(30)

    def act(self, operation, argument="", frames=8):
        """입력 하나를 보내고 몇 프레임 기다린다."""
        self.call("netstorm_input", actions=[{"op": operation, "arg": argument}], wait_frames=frames, screenshot=False)

    def write(self, text):
        """입력 창의 글자를 지우고 새로 쓴다."""
        self.call("netstorm_input", actions=[{"op": "key", "arg": "backspace"}] * 120, wait_frames=3, screenshot=False)
        for index, line in enumerate(text.split("\n")):
            if index:
                self.act("key", "enter", 3)
            self.act("text", line, 3)

    def picture(self, name):
        """화면을 결과 폴더에 저장한다."""
        block = next(item for item in self.call("netstorm_screenshot")["content"] if item["type"] == "image")
        (self.output / f"{name}.png").write_bytes(base64.b64decode(block["data"]))

    def menu(self):
        """보이는 메뉴 행의 글자이다."""
        return [row[-1] for row in self.rows().get("raw_menu_item", [])]

    def pick(self, label, frames=8):
        """글자가 label로 시작하는 메뉴 행을 누른다."""
        self.act("click", next(row for row in self.menu() if row.startswith(label)), frames)

    def bar(self, *labels):
        """메뉴 막대를 열고 차례로 누른다."""
        for _ in range(4):
            if any(row in ("게임", "Game") for row in self.menu()):
                break
            self.act("esc")
        for label in labels:
            self.pick(label, 10)

    def buttons(self):
        """메시지 창의 버튼 글자이다."""
        return [row[-1] for row in self.rows().get("raw_html_button", [])]

    def notices(self):
        """떠 있는 메시지 창들의 본문이다."""
        reply = self.call("netstorm_dialog")
        value = reply.get("structuredContent") or json.loads(reply["content"][0]["text"])
        return [" ".join(item.get("text", "").split()) for item in value.get("dialogs", [])]

    def edit(self, name):
        """메인 메뉴에서 맵을 골라 편집 화면까지 간다. 손상 안내를 닫은 뒤처럼 맵 목록이 이미 떠 있으면 그대로 쓴다."""
        if not any(item["kind"] == "mapList" for item in json.loads(self.call("netstorm_dialog")["content"][0]["text"])["dialogs"]):
            self.act("click", next(row[0] for row in self.rows()["control"] if row[0] in ("편집", "Edit")), 20)
        self.act("script-command", "ReadFort," + name, 10)

    def editor(self):
        """편집 화면이 다 열릴 때까지 기다린다."""
        self.wait(lambda state: state.get("raw_world_modes", [["0"]])[0][0] == "1" and state.get("phase") in ([["4"]], [["1"]]), "편집 화면")
        self.frames(40)

    def briefing(self):
        """미션의 첫 안내 창이 뜰 때까지 기다린다."""
        state = self.wait(lambda state: "raw_html_body" in state and state.get("raw_world_modes", [["1"]])[0][0] == "0", "미션 안내")
        self.frames(20)
        return state

    def files(self):
        """사용자 맵 폴더에서 기존 `.fort` 사본을 뺀 파일 이름이다."""
        return sorted(path.name for path in self.maps.iterdir() if path.suffix.lower() != ".fort") if self.maps.exists() else []

    def close(self):
        """게임을 정상 종료하고 진단 출력을 남긴다."""
        try:
            self.call("netstorm_quit")
            return self.client.process.wait(timeout=30)
        finally:
            self.watchdog.cancel()
            if self.client.process.poll() is None:
                self.client.process.kill()
            (self.output / "stderr.log").write_text("\n".join(self.client.stderr_lines), encoding="utf-8")


def legacy(options, name):
    """게임 폴더의 기존 맵을 변환한 문서이다. (2026-12-31 CP-NSMAP-3)"""
    files = nsmap.read_folder(options.game / "d")[name.lower()]
    return nsmap.convert(files["fort"].read_bytes(), nsmap.load_scripts(files))[0]


def case_edit(options, check):
    """기존 맵에 한국어 승리 메시지와 버튼, 영어 번역을 넣고 두 언어의 Test Battle에서 본다. (2026-12-31 CP-NSMAP-5)"""
    game = Game(options, "edit")
    game.edit("TEST01")
    game.editor()
    check("열기만 해서는 파일이 없다", game.files() == [])
    game.bar("편집", "시나리오...")
    game.picture("scenario")
    game.pick("메시지")
    game.pick("미션 브리핑")
    game.pick("본문")
    game.pick("문구 편집")
    game.write("<h2>시험 섬</h2>\n한국어 안내입니다.")
    game.picture("typing")
    game.act("click", "확인", 10)
    for _ in range(2):
        game.pick("이전")
    game.pick("메시지 추가")
    game.pick("승리")
    game.pick("버튼 추가")
    game.pick("지식 보기")
    game.picture("victory")
    check("승리 메시지의 버튼 두 개", [row for row in game.menu() if row.startswith("버튼:")] == ["버튼: 미션 나가기 [MissionAbort,1]", "버튼: 지식 보기 [ShowTechnology,55]"])
    game.pick("이전")
    game.pick("메시지 추가")
    game.pick("시작하고 몇 초 뒤")
    game.write("45")
    game.act("click", "확인", 10)
    check("입력으로 만든 메시지의 화면으로 이어진다", any("45" in row for row in game.menu()) and any(row.startswith("본문:") for row in game.menu()))
    game.pick("이전")
    game.pick("이전")
    game.pick("언어와 번역")
    game.picture("languages")
    game.pick("편집: English")
    game.pick("이전")
    game.pick("메시지")
    game.pick("미션 브리핑")
    game.pick("본문")
    game.pick("문구 편집")
    game.write("<h2>Test Isle</h2>\nEnglish briefing.")
    game.act("click", "확인", 10)
    for _ in range(3):
        game.pick("이전")
    game.pick("플레이어 시작 설정")
    game.pick("myStartMoney")
    game.write("7777")
    game.act("click", "확인", 10)
    game.pick("이전")
    game.pick("변경 저장", 20)
    check("nsmap 하나만 생긴다", game.files() == ["TEST01.nsmap"])
    game.bar("게임", "테스트 전투")
    game.briefing()
    game.picture("briefing-korean")
    check("한국어 안내", "시험 섬 한국어 안내입니다." in " ".join(game.notices()))
    game.act("click", "Go!", 60)
    check("고친 시작 자금", game.rows()["raw_sp"][0][1] == "7777")
    before = (game.maps / "TEST01.nsmap").read_bytes()
    game.bar("게임", "편집으로 돌아가기")
    game.editor()
    check("Test Battle은 파일을 바꾸지 않는다", before == (game.maps / "TEST01.nsmap").read_bytes())
    check("원래 지도가 그대로다", (game.maps / "TEST01.fort").read_bytes() == nsmap.read_folder(options.game / "d")["test01"]["fort"].read_bytes())
    check("정상 종료", game.close() == 0)
    game = Game(options, "edit", "english")
    game.edit("TEST01")
    game.editor()
    game.bar("Game", "Test Battle")
    game.briefing()
    game.picture("briefing-english")
    check("영어 안내", "Test Isle English briefing." in " ".join(game.notices()))
    check("정상 종료", game.close() == 0)


def case_files(options, check):
    """새 맵, 다른 이름으로 저장, 이름 중복, 손상, 새 버전을 확인한다. (2026-12-31 CP-NSMAP-3)"""
    maps = options.output.resolve() / "files" / "user" / "CustomMaps" / "D"
    maps.mkdir(parents=True)
    (maps / "yes1.nsmap").write_text("{broken", encoding="utf-8")
    text = (nsmap.SAMPLES / "valid" / "basic.nsmap").read_text(encoding="utf-8")
    (maps / "AA_NEWER.nsmap").write_text(text.replace('"formatVersion": 1', '"formatVersion": 9'), encoding="utf-8")
    game = Game(options, "files")
    game.edit("yes1")
    check("손상된 맵은 열지 않는다", "yes1.nsmap 맵이 손상되어" in " ".join(game.notices()))
    game.picture("damaged")
    game.act("click", "확인", 10)
    game.edit("AA_NEWER")
    check("새 버전의 맵은 열지 않는다", "더 새로운 버전" in " ".join(game.notices()))
    game.act("click", "확인", 10)
    game.edit("MYMAP")
    game.editor()
    game.act("click", "screen:400,479", 20)  # 새 맵에서 먼저 뜨는 섬 추가 창을 닫는다.
    check("새 맵은 파일 하나다", game.files() == ["AA_NEWER.nsmap", "MYMAP.nsmap", "yes1.nsmap"] and not (maps / "MYMAP.fort").exists())
    first = (maps / "MYMAP.nsmap").read_bytes()
    game.bar("편집", "다른 이름으로 저장...")
    game.write("SECOND")
    game.act("click", "확인", 30)
    check("다른 이름으로 저장하면 원래 맵이 남는다", (maps / "SECOND.nsmap").exists() and (maps / "MYMAP.nsmap").read_bytes() == first and not (maps / "SECOND.fort").exists())
    game.bar("편집", "다른 이름으로 저장...")
    game.write("MYMAP")
    game.act("click", "확인", 20)
    game.picture("taken")
    check("있는 이름은 거부한다", (maps / "MYMAP.nsmap").read_bytes() == first and len(game.notices()) == 2)
    check("정상 종료", game.close() == 0)


def case_campaign(options, check):
    """사용자 제작 캠페인의 nsmap 미션과 공식 미션 보호를 확인한다. (2026-12-31 CP-NSMAP-4)"""
    maps = options.output.resolve() / "campaign" / "user" / "CustomMaps" / "D"
    maps.mkdir(parents=True)
    # 첫 맵은 새 이름, 둘째는 기존 맵과 같은 이름, 셋째는 공식 미션과 같은 이름이다.
    for source, name, title, following in (("TEST01", "UserOne", "첫 사용자 미션", "yes1"), ("yes1", "yes1", "대신한 미션", "yes2"), ("yes1", "thewarbegins", "가짜 공식 미션", "yes1")):
        document = legacy(options, source)
        body = next(item for item in nsmap.MARK.findall(document.scenario) if item.startswith("a.body"))
        document.texts["korean"] = {body: f"<h2>{title}</h2>"}
        document.scenario = re.sub(r"(?m)^\$Button=\{t:a\.button1\}[^\n]*", "$Button=NEXT,MissionBegin," + following, document.scenario, count=1)
        (maps / f"{name}.nsmap").write_bytes(nsmap.serialize(document))
    (maps / "Broken.nsmap").write_text("{}", encoding="utf-8")
    game = Game(options, "campaign")

    def begin(name):
        """미션이 바뀌고 첫 안내가 뜰 때까지 기다려 안내 글자를 준다."""
        game.wait(lambda state: state.get("mission", [[""]])[0][0].lower() == name and "raw_html_body" in state, name)
        game.frames(20)
        return " ".join(game.notices())

    game.act("script-command", "MissionBegin,UserOne", 10)
    check("새 이름의 미션", "첫 사용자 미션" in begin("userone"))
    game.picture("first")
    game.act("click", "NEXT", 20)
    check("기존 맵 대신 nsmap", "대신한 미션" in begin("yes1"))
    game.act("script-command", "MissionRestart,0", 20)
    check("다시 시작", "대신한 미션" in begin("yes1"))
    game.act("click", "NEXT", 20)
    check("nsmap이 없으면 기존 파일", "Jumble" in begin("yes2"))
    game.act("script-command", "MissionBegin,thewarbegins", 10)
    check("공식 미션은 그대로", "전쟁의 시작" in begin("thewarbegins"))
    game.act("script-command", "MissionBegin,Broken", 20)
    check("손상된 미션은 시작하지 않는다", "Broken.nsmap 맵이 손상되어" in game.notices()[0] and game.rows()["mission"][0][0].lower() == "thewarbegins")
    check("사용자 폴더에 `.fort`를 만들지 않는다", not list(maps.glob("*.fort")))
    check("정상 종료", game.close() == 0)


def case_guide(options, check):
    """docs/formats/nsmap.md의 사용자 제작 캠페인 예제를 맵 폴더에 넣어 목록에 나오고 그 단추로 nsmap 미션이 시작되는지 본다. 같은 이름이면 맵 폴더 것을 쓰는지, 많이 넣어도 창이 열리는지도 본다. (2026-12-31 CP-NSMAP-7, CM-GUIDE-1)"""
    maps, many = (options.output.resolve() / name / "user" / "CustomMaps" / "D" for name in ("guide", "many"))
    maps.mkdir(parents=True)
    many.mkdir(parents=True)
    example = re.search(r"```text\n(.*?)```", (ROOT / "docs/formats/nsmap.md").read_text(encoding="utf-8"), re.S)[1]
    (maps / "Guide00Mine.english").write_text(example, encoding="utf-8-sig")
    (maps / "GuideBattle.english").write_text(example.replace("나의 캠페인", "바꾼 캠페인"), encoding="utf-8-sig")  # 게임 폴더에도 있는 이름이다.
    (maps / "MYMAP.nsmap").write_bytes(nsmap.serialize(legacy(options, "TEST01")))
    for number in range(40):  # 게임 폴더의 67개와 합쳐 원본의 목록 한도 80개를 넘긴다.
        (many / f"GuideMany{number:02}.english").write_text(example.replace("나의 캠페인", f"많은 캠페인 {number:02}"), encoding="utf-8-sig")

    def listing(game, picture):
        """캠페인 창에서 사용자 제작 목록을 열고 그 글자를 돌려준다."""
        game.act("click", "캠페인", 40)
        game.pick("사용자 제작", 40)
        game.picture(picture)
        return " ".join(game.notices())

    game = Game(options, "guide")
    text = listing(game, "list")
    check("맵 폴더의 캠페인이 목록에 나온다", "나의 캠페인" in text)
    check("같은 이름이면 맵 폴더 것을 쓴다", "바꾼 캠페인" in text and "The Great Battle" not in text)
    game.act("click", "screen:300,297" if sys.platform == "win32" else "screen:260,282", 40)  # 파일 이름이 숫자로 시작해 목록의 첫 줄이다. Linux는 글꼴 폭이 달라 창 자리가 다르다.
    game.picture("guide")
    check("예제의 안내", "첫 번째 섬을 지키세요." in " ".join(game.notices()))
    game.act("click", "시작", 20)
    game.wait(lambda state: state.get("mission", [[""]])[0][0].lower() == "mymap" and "raw_html_body" in state, "MYMAP")
    game.frames(20)
    game.picture("mission")
    check("단추로 nsmap 미션이 시작된다", "TEST01" in " ".join(game.notices()))
    check("정상 종료", game.close() == 0)
    game = Game(options, "many")
    text = listing(game, "list")
    check("80개가 넘어도 내 캠페인이 모두 나온다", all(f"많은 캠페인 {number:02}" in text for number in range(40)))
    check("많은 목록의 단추", game.buttons() == ["뒤로"])
    check("많은 목록 뒤 정상 종료", game.close() == 0)


def case_merge(options, check):
    """저장하지 않고 나가기, 합치지 못한 번역 알림, 긴 본문 편집을 확인한다. (2026-12-31 CP-NSMAP-3)"""
    game = Game(options, "merge")
    game.edit("guildmaster")
    game.editor()
    game.bar("게임", "메인 메뉴")
    game.act("click", "아니오", 20)
    game.home()
    check("저장하지 않으면 파일이 없다", game.files() == [])
    game.edit("guildmaster")
    game.editor()
    game.bar("게임", "메인 메뉴")
    game.act("click", "예", 40)
    check("합치지 못한 언어를 알린다", "Deutsch" in " ".join(game.notices()) and game.files() == ["guildmaster.nsmap"])
    game.picture("merged")
    game.act("click", "확인", 20)
    game.home()
    game.edit("sw_m51")
    game.editor()
    game.bar("편집", "시나리오...")
    game.pick("메시지")
    game.pick("미션 브리핑")
    game.pick("본문")
    game.pick("문구 편집")
    game.act("text", "ZZ")
    game.picture("long")
    game.act("click", "확인", 10)
    game.pick("이전")
    game.pick("이전")
    game.pick("이전")
    game.pick("변경 저장", 20)
    saved = nsmap.parse((game.maps / "sw_m51.nsmap").read_bytes())
    check("긴 본문을 고쳐도 잘리지 않는다", saved.texts["korean"]["a.body1"] == saved.texts["english"]["a.body1"] + "ZZ")
    check("정상 종료", game.close() == 0)


def content(fort):
    """비교할 지도 내용이다. 원본 저장은 할 때마다 물체 목록의 순서를 바꾸므로 구역마다 바이트를 정렬하고, 난수가 든 자금·영역·덱 구역은 길이만 본다. (2026-12-31 CP-NSMAP-7)"""
    parts, at = [], 2
    # 이름이 있는 구역만 길이를 따라간다.
    for index in range(35):
        if at >= len(fort):
            break
        length = int.from_bytes(fort[at:at + 2], "little")
        parts.append(sorted(fort[at + 2:at + length]) if index in (4, 5, 7, 9) or index >= 15 else length)
        at += length
    return parts


def case_cross(options, check):
    """다른 판본이 저장한 맵(--maps 폴더)을 열어 다시 저장해도 시나리오·번역·지도 내용이 같은지 본다. (2026-12-31 CP-NSMAP-7)"""
    maps = options.output.resolve() / "cross" / "user" / "CustomMaps" / "D"
    maps.mkdir(parents=True)
    before = {}
    # 맵만 복사하고 저장 전 내용을 기억한다.
    for file in sorted(options.maps.glob("*.nsmap")):
        (maps / file.name).write_bytes(file.read_bytes())
        before[file.stem] = nsmap.parse(file.read_bytes())
    game = Game(options, "cross")
    # 맵마다 열고, 저장하고 나가 파일을 비교한다.
    for name, old in before.items():
        game.edit(name)
        game.editor()
        game.bar("게임", "메인 메뉴")
        game.act("click", "예", 40)
        game.home()
        new = nsmap.parse((maps / f"{name}.nsmap").read_bytes())
        check(name + " 지도 내용", content(new.fort) == content(old.fort))
        new.fort = old.fort
        check(name + " 시나리오와 번역", nsmap.serialize(new) == nsmap.serialize(old))
    check("맵이 있다", bool(before))
    check("정상 종료", game.close() == 0)


# 실행할 수 있는 확인의 이름이다. cross는 --maps가 있을 때만 실행한다. (2026-12-31 CP-NSMAP-3)
CASES = {"edit": case_edit, "files": case_files, "campaign": case_campaign, "guide": case_guide, "merge": case_merge, "cross": case_cross}


def main():
    """한 경우를 실행하거나, 모든 경우를 프로세스로 나눠 동시에 실행한다. (2026-12-31 CP-NSMAP-3)"""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--case", choices=CASES)
    parser.add_argument("--maps", type=Path, help="cross에서 열 맵이 든 폴더")
    parser.add_argument("--exe", type=Path, default=ROOT / "cpppj/build/bin/Release/Netstorm.exe")
    parser.add_argument("--game", type=Path, default=ROOT / "assets/game-data")
    options = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    if not options.case:
        options.output.mkdir(parents=True, exist_ok=False)
        command = [sys.executable, "-X", "utf8", __file__, "--output", str(options.output), "--exe", str(options.exe), "--game", str(options.game)]
        running = [subprocess.Popen(command + ["--case", name], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8") for name in CASES if name != "cross"]
        texts = [process.communicate()[0] for process in running]
        print("\n".join(text.strip() for text in texts))
        return int(any(process.returncode for process in running))
    failures = []

    def check(name, passed):
        """확인 하나의 결과를 출력하고 실패를 모은다."""
        print(("통과" if passed else "실패"), options.case, name, flush=True)
        if not passed:
            failures.append(name)

    CASES[options.case](options, check)
    return int(bool(failures))


if __name__ == "__main__":
    sys.exit(main())
