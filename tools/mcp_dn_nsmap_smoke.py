#!/usr/bin/env python3
"""실제 dotnetpj 창에서 커스텀 맵 새 포맷 nsmap(22차)의 편집·저장·Test Battle·사용자 캠페인을 확인한다.

사용: python tools/mcp_dn_nsmap_smoke.py --output extracted/<새 폴더> [--case 이름] [--maps 맵 폴더] [--exe Netstorm.exe]
확인할 경우는 tools/mcp_cpp_nsmap_smoke.py와 같고, 화면 조회만 dotnetpj의 MCP 도구(netstorm_view·netstorm_dialog)로 바꾼다.
게임 창이 뜨므로 AGENTS.md의 실행 확인 규칙(예외 호스트 또는 사용자 확인)을 따른다. (2026-12-31 DN-NSMAP-4 확인용으로 추가)
"""
import json
import os
import subprocess
import sys
import threading
from pathlib import Path

import mcp_cpp_nsmap_smoke as base
from mcp_cpp_smoke import McpClient


class DnGame(base.Game):
    """MCP로 조작하는 dotnetpj 창 하나이다. 시각을 고정하지 않고 실제 시계로 돈다. (2026-12-31 DN-NSMAP-4)"""

    def __init__(self, options, name, language="korean"):
        """따로 둔 사용자 폴더로 게임을 켜고 메인 메뉴가 나올 때까지 기다린다."""
        self.output = options.output.resolve() / name
        self.user, self.maps = self.output / "user", self.output / "user" / "CustomMaps" / "D"
        self.output.mkdir(parents=True, exist_ok=True)
        settings = f"currentLanguage={language};WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;sound=0;music=0"
        self.client = McpClient([str(options.exe.resolve()), "--mcp", "--window", "--set", settings], dict(os.environ, NETSTORM_USER_DATA=str(self.user)))
        self.watchdog = threading.Timer(150, self.client.process.kill)  # 응답이 멈추면 이번에 연 게임만 끝낸다.
        self.watchdog.start()
        self.client.request("initialize", {"protocolVersion": "2024-11-05", "capabilities": {}, "clientInfo": {"name": "nsmap", "version": "1"}})
        self.client.notify("notifications/initialized")
        self.home()

    def data(self, tool):
        """조회 도구의 JSON 결과이다."""
        return json.loads(self.call(tool)["content"][0]["text"])

    def items(self):
        """열린 메뉴와 창의 단추·행이다. 위의 창과 펼친 메뉴가 앞에 온다."""
        view, dialog = self.data("netstorm_view"), self.data("netstorm_dialog")
        return [item for box in dialog["dialogs"] for item in box["buttons"]] + [item for menu in reversed(view.get("menus") or []) for item in menu["items"]]

    def rows(self):
        """cpppj의 보고와 같은 이름으로 필요한 상태만 모은다."""
        view, dialog, status = self.data("netstorm_view"), self.data("netstorm_dialog"), self.data("netstorm_status")
        items = self.items()
        result = {"phase": [[str(status["phase"])]], "control": [[item["label"]] for item in items], "raw_menu_item": [[item["label"]] for item in items if item["kind"] == "menuItem"],
                  "raw_html_button": [[item["label"]] for item in items if item["kind"] == "button"], "raw_world_modes": [["1" if status["mission"] and not view["mission"] else "0"]]}  # 편집 화면에는 월드만 있고 미션 대본이 없다.
        if view["phase"] == "menu" and not dialog["open"]:
            result["page"] = [["main"]]
        if view["mission"]:
            result["mission"], result["raw_sp"] = [[view["mission"]]], [["1", str(int(view.get("stormPower") or 0))]]
        # 접속 진행 창에는 취소 단추만 있다. 미션의 안내 창과 구별한다.
        if any(box["buttons"] and box["buttons"][0]["label"] not in ("Cancel", "취소") for box in dialog["dialogs"]):
            result["raw_html_body"] = [["1"]]
        return result

    def act(self, operation, argument="", frames=8):
        """입력 하나를 보낸다. 글자로 누를 때는 조회한 행의 화면 좌표를 쓴다."""
        if operation == "click" and not argument.startswith("screen:"):
            found = next(item for item in self.items() if item["label"] == argument and item["enabled"])
            argument = f"screen:{found['x']},{found['y']}"
        super().act(operation, argument, frames)

    def edit(self, name):
        """메인 메뉴에서 맵을 골라 편집 화면까지 간다. 손상 안내를 닫은 뒤처럼 맵 목록이 이미 떠 있으면 그대로 쓴다."""
        if not any(item["kind"] == "mapList" for item in json.loads(self.call("netstorm_dialog")["content"][0]["text"])["dialogs"]):
            self.act("click", next(item["label"] for item in self.items() if item["label"] in ("편집", "Edit")), 60)
        self.act("script-command", "ReadFort," + name, 20)


def main():
    """cpppj 도구의 확인을 dotnetpj 창으로 실행한다. (2026-12-31 DN-NSMAP-4)"""
    base.Game = DnGame
    arguments = sys.argv[1:]
    if "--exe" not in arguments:
        arguments += ["--exe", str(base.ROOT / "dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe")]
    if "--case" not in arguments:
        output = Path(arguments[arguments.index("--output") + 1])
        output.mkdir(parents=True, exist_ok=False)
        running = [subprocess.Popen([sys.executable, "-X", "utf8", __file__, *arguments, "--case", name], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8") for name in base.CASES if name != "cross"]
        texts = [process.communicate()[0] for process in running]
        print("\n".join(text.strip() for text in texts))
        return int(any(process.returncode for process in running))
    sys.argv[1:] = arguments
    return base.main()


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
