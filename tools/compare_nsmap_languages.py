#!/usr/bin/env python3
"""cpppj와 dotnetpj의 시나리오 편집 화면을 언어별로 나란히 열어 행 글자와 저장 결과를 비교한다.

사용: python tools/compare_nsmap_languages.py --output extracted/<새 폴더> --language german
게임 창 두 개가 뜨므로 AGENTS.md의 실행 확인 규칙을 따른다. 화면 사진은 결과 폴더에 남는다. (2026-12-31 DN-NSMAP-3 확인용으로 추가)
"""
import argparse
import json
import re
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import mcp_cpp_nsmap_smoke as base
from mcp_dn_nsmap_smoke import DnGame

COLUMNS = ("english", "korean", "japanese", "german", "french", "spanish")  # cpppj 문구 표의 언어 순서이다.


def words(language):
    """cpppj의 문구 표에서 이 언어의 글자를 이름으로 찾는다."""
    source = (base.ROOT / "cpppj/src/client/EditorScenarioText.cpp").read_text(encoding="utf-8")
    return {name: json.loads(f"[{row}]")[COLUMNS.index(language)] for row, name in re.findall(r"^\s*\{\{(.*)\}\},? *// (\w+)", source, re.M)}


def walk(kind, options):
    """한 판본의 창을 열어 비교 자료를 모은다. 중간에 실패해도 창을 닫는다."""
    kind.home = lambda self: (self.wait(lambda state: state.get("page") == [["main"]], "메인 메뉴"), self.frames(30))
    game = kind(options, kind.__name__, options.language)
    try:
        pages, files, saved = visit(game, words(options.language))
    except Exception:
        game.picture("failed")
        print(kind.__name__, options.language, "마지막 행", game.menu())
        game.close()
        raise
    return pages, files, saved, game.close()


def visit(game, text):
    """화면을 차례로 열어 행을 모으고 고친 맵을 저장한다."""
    pages = {}

    def page(name):
        """지금 화면의 행과 사진을 남긴다."""
        pages[name] = game.menu()
        game.picture(name)

    game.act("script-command", "AskEditFort,0", 60)
    game.act("script-command", "ReadFort,TEST01", 20)
    game.editor()
    # 메뉴 막대가 나올 때까지 연다. 막대의 둘째가 편집이고 그 안에서 "..."로 끝나는 마지막 행이 시나리오이다.
    for _ in range(4):
        if len(game.menu()) >= 5:
            break
        game.act("esc")
    game.pick(game.menu()[1], 10)
    game.pick([row for row in game.menu() if row.endswith("...")][-1], 15)
    page("scenario")
    # 하위 화면 네 개는 보고 돌아온다.
    for name in ("PlayerStart", "General", "AiCommon", "Languages"):
        game.pick(text[name])
        page(name)
        game.pick(text["Back"])
    game.pick(text["Messages"])
    page("Messages")
    game.pick(text["AddMessage"])
    page("AddMessage")
    game.pick(text["Victory"])
    page("Victory")
    for _ in range(2):
        game.pick(text["Back"])
    game.pick(text["PlayerStart"])
    game.pick("myStartMoney")
    game.write("7777")
    game.act("key", "enter", 10)
    page("PlayerStart-changed")
    game.pick(text["Back"])
    game.pick(text["SaveChanges"], 30)
    files, saved = game.files(), json.loads((game.maps / "TEST01.nsmap").read_text(encoding="utf-8"))
    return pages, files, {key: value for key, value in saved.items() if key != "map"}


def main():
    """두 판본을 동시에 돌려 비교한다."""
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--language", choices=COLUMNS, required=True)
    parser.add_argument("--cpp", type=Path, default=base.ROOT / "cpppj/build/bin/Release/Netstorm.exe")
    parser.add_argument("--game", type=Path, default=base.ROOT / "assets/game-data")
    parser.add_argument("--dn", type=Path, default=base.ROOT / "dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe")
    options = parser.parse_args()
    cpp = argparse.Namespace(output=options.output, language=options.language, game=options.game, exe=options.cpp)
    net = argparse.Namespace(output=options.output, language=options.language, exe=options.dn)
    with ThreadPoolExecutor(2) as pool:
        left, right = pool.submit(walk, base.Game, cpp), pool.submit(walk, DnGame, net)
        left, right = left.result(), right.result()
    failed = 0
    # 화면마다 행 글자를 비교한다.
    for name in left[0]:
        same = bool(left[0][name]) and left[0][name] == right[0][name]
        failed += not same
        print("통과" if same else "실패", options.language, name, len(left[0][name]), "" if same else f"\n  cpp {left[0][name]}\n  dn  {right[0][name]}")
    for name, index in (("파일", 1), ("저장한 시나리오와 번역", 2), ("정상 종료", 3)):
        failed += left[index] != right[index]
        print("통과" if left[index] == right[index] else "실패", options.language, name)
    return int(bool(failed))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main())
