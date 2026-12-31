# -*- coding: utf-8 -*-
"""커스텀 맵 목록 창을 실제 창에서 MCP로 누르며 확인한다(CP-MAPLIST-3, DN-MAPLIST-2). cpppj와 dotnetpj를 같은 순서로 본다.

사용(저장소 루트): python -X utf8 tools/editor_map_list_smoke.py --engine cp|dn [--out extracted/map-list] [--size 640x480] [--language korean] [--dn-args "..."]
  페이지 이동, 버튼 자리, 검색, 결과 없음, 새 맵 이름 창과 취소, 손상된 맵, 닫기와 다시 열기, 맵 열기를 차례로 본다. 결과 폴더에 화면을 남긴다.
  실행본은 환경 변수 EXP_CPP_EXE·EXP_CPP_GAME·EXP_DN_EXE로 바꾼다. 사용자 폴더는 결과 폴더 안을 쓴다. 실제 창이 뜬다. 2027-01-01 CP1609에서 추가했다.
"""
import argparse, json, sys, time
from pathlib import Path

# 저장소 루트 경로다.
ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'dotnetpj/tools')); sys.path.insert(0, str(ROOT / 'tools'))
from exp_mcp import Game  # 두 판본을 같은 MCP 입력으로 조종한다.
from editor_map_list_cases import rows as page_rows, view  # 기대하는 페이지는 공통 표본과 같은 계산으로 구한다.

# 창의 여섯 언어 문구다.
TEXTS = json.loads((ROOT / 'shared/editor-map-list/texts.json').read_text(encoding='utf-8'))


class List:
    """맵 목록 창 하나를 읽고 누르는 도우미다."""

    # 조종할 게임과 문구, 한 페이지의 줄 수를 기억한다.
    def __init__(self, game, texts, rows): self.game, self.texts, self.rows = game, texts, rows

    def open(self):
        """메인 메뉴의 Edit 버튼을 눌러 목록 창을 연다. 버튼은 화면 언어와 무관한 열쇠로 찾는다."""
        item = next(item for menu in json.loads(self.game.call('netstorm_view'))['menus'] for item in menu['items'] if item['key'] == 'Edit'); self.game.click(item['x'], item['y'], wait=20); return self.top()

    def windows(self):
        """떠 있는 창을 위에서부터 준다."""
        return json.loads(self.game.call('netstorm_dialog'))['dialogs']

    def top(self, kind='mapList', tries=60):
        """맨 위 창이 원하는 종류가 될 때까지 기다려 돌려준다."""
        for _ in range(tries):  # 첫 실행은 맵을 가져오느라 오래 걸린다.
            found = self.windows()
            if found and found[0]['kind'] == kind: return found[0]
            self.game.wait(10)
        raise AssertionError(f'{kind} 창이 열리지 않음: {json.dumps(found, ensure_ascii=False)[:600]}')

    def names(self, window):
        """목록에 보이는 맵 이름이다."""
        return [item['label'] for item in window['buttons'] if item['kind'] == 'menuItem']

    def button(self, window, key):
        """이름표가 key이거나 열쇠가 key인 버튼이다."""
        return next(item for item in window['buttons'] if key in (item['key'], item['label']) and item['kind'] == 'button')

    def press(self, key):
        """버튼을 실제 마우스 입력으로 누르고 바뀐 창을 준다."""
        item = self.button(self.top(), key); self.game.click(item['x'], item['y'], wait=6); return self.top()

    def key(self, name):
        """키 하나를 눌렀다 떼고 바뀐 창을 준다. 모르는 키면 멈춘다. 실제 키보드처럼 떼는 사건도 보내야 두 번 처리되는 결함이 드러난다."""
        reply = self.game.act(('key', name), ('keyup', name), wait=6); assert 'Unknown' not in reply, reply[:300]; return self.top()

    def type(self, text): self.game.act(('text', text), wait=6); return self.top()

    def clear(self, count): self.game.act(*[('key', 'backspace')] * count, wait=6); return self.top()

    def check(self, window, names, query, page, what):
        """보이는 줄, 페이지, 두 화살표가 기대한 계산과 같은지 본다."""
        want = view(names, query, page, self.rows); shown = self.names(window)
        assert shown == [names[index] for index in want['rows']], (what, shown[:4], [names[index] for index in want['rows']][:4], len(shown), len(want['rows']))
        assert (window['page'], window['pages'], window['found']) == (want['page'] + 1, want['pages'], want['found']), (what, window['page'], window['pages'], window['found'], want['page'], want['pages'], want['found'])
        assert self.button(window, 'previousPage')['enabled'] == (want['page'] > 0) and self.button(window, 'nextPage')['enabled'] == (want['page'] + 1 < want['pages']), what
        assert f"{want['page'] + 1} / {want['pages']}" in window['text'], (what, window['text'])


def places(window): return [(item['key'], item['x'], item['y']) for item in window['buttons'] if item['kind'] == 'button']


def main():
    """단계마다 기대한 상태를 확인하고 하나라도 다르면 멈춘다."""
    parser = argparse.ArgumentParser(description=__doc__); parser.add_argument('--engine', choices=('cp', 'dn'), required=True); parser.add_argument('--out', type=Path, default=ROOT / 'extracted/map-list')
    parser.add_argument('--size', default='1280x720'); parser.add_argument('--language', default='korean', choices=TEXTS); parser.add_argument('--maps', type=int, default=30); parser.add_argument('--extra', default='', help='게임에 더할 인자(공백으로 나눔)'); args = parser.parse_args()
    width, height = map(int, args.size.split('x')); out = args.out.resolve() / f'{args.engine}-{args.size}-{args.language}'; folder = out / 'user/CustomMaps/D'; folder.mkdir(parents=True)
    source = (ROOT / 'assets/game-data/d/sw_m1.fort').read_bytes(); texts = TEXTS[args.language]
    for index in range(args.maps): (folder / f'Zz Battle_Map {index + 1:03d}.fort').write_bytes(source)  # 원래 맵들 뒤에 나오는 사용자 맵이다.
    (folder / 'Zz broken.nsmap').write_bytes(b'{broken')
    with Game(args.engine, out, lang=args.language, extra=args.extra.split(), size=(width, height)) as game:
        ui = List(game, texts, page_rows(height)); game.wait(60); window = ui.open(); game.shot('1-first')
        # 처음부터 끝까지 넘기며 전체 이름을 모은다. 버튼 자리는 움직이지 않아야 한다.
        names, spots, started = ui.names(window), places(window), time.perf_counter()
        for page in range(1, window['pages']): window = ui.press('nextPage'); assert places(window) == spots, '버튼 자리가 움직임'; names += ui.names(window)
        (out / 'names.json').write_text(json.dumps(names, ensure_ascii=False), encoding='utf-8')  # 다른 판본의 목록과 견줄 때 쓴다.
        seconds = time.perf_counter() - started; assert len(names) == window['found'] and len(set(names)) == len(names), (len(names), window['found']); ui.check(window, names, '', window['pages'] - 1, '마지막 페이지'); game.shot('2-last')
        for item in window['buttons']: assert 0 <= item['x'] < width and 0 <= item['y'] < height, item  # 모든 버튼이 화면 안에 있다.
        item = ui.button(window, 'nextPage'); game.click(item['x'], item['y'], wait=6); ui.check(ui.top(), names, '', 99, '꺼진 화살표'); print(f'{len(names)}개 맵, {window["pages"]}페이지, 페이지당 {1000 * seconds / max(1, window["pages"] - 1):.0f}ms')
        ui.check(ui.press('previousPage'), names, '', window['pages'] - 2, '앞 페이지'); ui.check(ui.key('pageup'), names, '', window['pages'] - 3, 'Page Up'); ui.check(ui.key('pagedown'), names, '', window['pages'] - 2, 'Page Down')
        # 글자를 칠 때마다 걸러지고, 지우면 전체 목록의 첫 페이지로 돌아온다.
        query = ''
        for part in ('bat', 'TLE', ' m'): query += part; window = ui.type(part); ui.check(window, names, query, 0, f'검색 {query}'); assert window['inputs'][0]['value'] == query and places(window) == spots, window['inputs']
        game.shot('3-search'); ui.check(ui.clear(1), names, query[:-1], 0, '한 글자 지움'); ui.check(ui.clear(len(query)), names, '', 0, '모두 지움')
        window = ui.type('no such map'); assert not ui.names(window) and window['found'] == 0 and texts['empty'] in window['text'] and places(window) == spots, window['text']; game.shot('4-empty'); ui.check(ui.clear(12), names, '', 0, '결과 없음 뒤 지움')
        window = ui.key('enter'); ui.check(window, names, '', 0, 'Enter')
        # 새 맵 이름 창은 목록 위에 뜨고, 취소하면 목록이 그대로다.
        item = ui.button(window, texts['create']); game.click(item['x'], item['y'], wait=10); window = ui.top('saveName'); game.shot('5-create'); assert ui.windows()[1]['kind'] == 'mapList'
        item = ui.button(window, 'cancel'); game.click(item['x'], item['y'], wait=10); ui.check(ui.top(), names, '', 0, '새 맵 취소'); ui.check(ui.type('broken'), names, 'broken', 0, '취소 뒤 검색')
        # 손상된 맵은 이유를 알리고 목록으로 돌아온다.
        item = next(item for item in ui.top()['buttons'] if item['label'].startswith('Zz broken')); game.click(item['x'], item['y'], wait=15); window = ui.top('message'); game.shot('6-broken'); item = window['buttons'][0]; game.click(item['x'], item['y'], wait=10); ui.check(ui.top(), names, 'broken', 0, '손상 안내 뒤')
        # 취소와 Esc로 닫으면 메인 메뉴이고, 다시 열면 검색 칸이 비어 있다.
        item = ui.button(ui.top(), 'cancel'); game.click(item['x'], item['y'], wait=10); assert not ui.windows(), ui.windows()
        ui.check(ui.open(), names, '', 0, '다시 열기'); game.act(('esc', ''), wait=10); assert not ui.windows(), 'Esc로 닫히지 않음'
        # 찾은 맵을 눌러 편집 화면으로 들어간다.
        ui.open(); window = ui.type('map 007'); item = next(item for item in window['buttons'] if item['label'].startswith('Zz Battle')); assert item['key'].endswith(':Zz Battle_Map 007'), item; game.click(item['x'], item['y'], wait=10)
        for _ in range(40):  # 지도를 읽는 동안 기다린다.
            if not ui.windows() and ('raw_object' if args.engine == 'dn' else 'Zz Battle_Map 007') in game.call('netstorm_report'): break  # dotnetpj의 보고에는 맵 이름이 없다. 누른 줄의 명령에 그 이름이 들어 있는지로 본다.
            game.wait(10)
        else: raise AssertionError('편집 화면이 열리지 않음')
        game.wait(60); game.shot('7-editor')
    assert game.exit == 0, game.exit; print(args.engine, args.size, args.language, '통과')


if __name__ == '__main__': main()
