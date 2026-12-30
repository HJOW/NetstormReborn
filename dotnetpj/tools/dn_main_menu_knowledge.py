# -*- coding: utf-8 -*-
"""메인 메뉴 도움말의 「지식」과 첫 팁을 dotnetpj와 cpppj의 실제 창에 같은 입력으로 넣어 나란히 확인한다.

사용: python -X utf8 dotnetpj/tools/dn_main_menu_knowledge.py <새 결과 폴더> [언어,언어…] [너비x높이] [--mission]
  실행 파일은 EXP_DN_EXE·EXP_CPP_EXE로 고른다(배포 ZIP을 볼 때). 일반 실행(실제 시계)이며 사용자 폴더는 결과 폴더로 격리한다.
  --mission을 주면(영어만) 1-1에 들어가 F6을 열고 메인 메뉴로 돌아온 뒤에도 확인한다.
  2026-12-30 DN 2.510(DN-TIP-1·DN-KNOW-1·2)에서 추가했다.
"""
import json, sys, threading
from pathlib import Path
from PIL import Image, ImageChops
from exp_mcp import Game

# 언어별 도움말 버튼·메뉴 행·도움말 창 「뒤로」의 글이다. 버튼은 key(영어 이름)로 찾는다.
LABELS = {'english': ('Knowledge', 'Back'), 'korean': ('지식', '뒤로'), 'japanese': ('知識', '戻る'), 'german': ('Wissen', 'Zurück'), 'french': ('Connaissance', 'Retour'), 'spanish': ('conocimiento', 'Volver')}


class Probe:
    """판본 하나를 단계별로 몰며 본 것을 모은다."""

    # 판본·언어·화면 크기를 기억하고 해당 게임 창을 띄운다.
    def __init__(self, which, out, language, size):
        self.which, self.language, self.size, self.seen, self.problems = which, language, size, {}, []
        self.game = Game(which, Path(out) / f'{language}-{which}', lang=language, size=size, extra=() if which == 'dn' else ('--no-audio',), mute=which == 'dn')

    # 화면의 메뉴 정보를 MCP로 읽어 돌려준다.
    def view(self): return json.loads(self.game.call('netstorm_view', limit=1))

    # 열려 있는 대화 창의 종류 목록을 돌려준다.
    def dialogs(self): return [item['kind'] for item in json.loads(self.game.call('netstorm_dialog'))['dialogs']]

    def items(self):
        """메인 버튼을 뺀 열린 메뉴의 줄이다."""
        return [item for menu in self.view()['menus'] for item in menu['items'] if item.get('kind') != 'button']

    def button(self, key):
        """메인 메뉴 버튼 하나를 영어 이름으로 찾아 누른다."""
        found = [item for menu in self.view()['menus'] for item in menu['items'] if item.get('key') == key and item.get('kind') == 'button']
        if not found: self.problems.append(f'버튼 없음: {key}'); return
        self.game.click(found[0]['x'], found[0]['y'], 15)

    def check(self, name, value):
        """거짓이면 문제로 남긴다."""
        if not value: self.problems.append(name)

    # 마우스를 구석으로 치운 뒤 화면을 저장한다.
    def shot(self, name): self.game.pointer(3, self.size[1] - 3, 6); self.game.shot(name)

    def cards(self):
        """카드의 줄마다 (글, 활성)을 읽는다. 앞의 넷은 누를 수 없는 원소 제목이고 빈 줄은 도구가 넣지 않는다."""
        return [(item['label'], item['enabled']) for item in self.items()]

    def knowledge(self, prefix):
        """도움말 ▸ 지식을 열어 줄 목록과 모든 유닛이 밝은지 보고, 바깥 누름·ESC·유닛 도움말 왕복을 확인한다."""
        label, back = LABELS[self.language]
        self.button('Help'); rows = self.items(); self.seen[prefix + 'rows'] = [item['label'] for item in rows]; self.shot(prefix + 'help')
        self.check(prefix + '메뉴 순서', len(rows) == 4 and rows[1]['label'] == label)
        if len(rows) < 2: return
        self.game.click(rows[1]['x'], rows[1]['y'], 15); opened = self.cards(); self.seen[prefix + 'cards'] = opened; self.shot(prefix + 'opened')
        # 독일어는 원본 규칙상 카드에 이름 줄이 없다. 그때는 두 판본의 화면 비교로 본다.
        self.check(prefix + '모두 밝음', len(opened) == 4 if self.language == 'german' else len(opened) > 28 and all(enabled for _, enabled in opened[4:])); self.check(prefix + '창 종류', self.dialogs() == ['knowledge'])
        # 바람 줄의 첫 유닛 카드 가운데다: 카드 폭 71.5, 간격 2, 줄 높이 106(지식 창의 배치 식).
        width, height = self.size; self.game.click(int(width // 2 - 65 * 8.8 * 0.5) + 74 + 36, 106 - 212 - 18 + height // 2 + 40, 20); self.shot(prefix + 'unit')
        self.check(prefix + '유닛 도움말', self.dialogs() == ['help'] and not self.cards())
        buttons = [item for item in json.loads(self.game.call('netstorm_dialog'))['dialogs'][0]['buttons'] if item['label'] == back]; self.check(prefix + '뒤로 단추', len(buttons) == 1)
        if buttons: self.game.click(buttons[0]['x'], buttons[0]['y'], 20)
        self.check(prefix + '뒤로', self.cards() == opened)
        self.game.click(20, height - 20, 15); self.shot(prefix + 'closed'); self.check(prefix + '바깥 누름', self.dialogs() == [] and not self.cards())
        # 다시 열고 ESC로 닫는다.
        self.button('Help'); rows = self.items(); self.game.click(rows[1]['x'], rows[1]['y'], 15); self.check(prefix + '다시 열기', self.cards() == opened)
        self.game.act(('esc', ''), wait=15); self.check(prefix + 'ESC', self.dialogs() == [] and not self.cards())

    def tip(self):
        """새 설정의 첫 팁이 다리 연결 팁이고 지원 주소가 없는지 본다."""
        self.game.act(('script-command', 'Tell,Tips'), wait=20); dialogs = json.loads(self.game.call('netstorm_dialog'))['dialogs']; text = dialogs[0]['text'] if dialogs else ''
        self.seen['tip'] = text; self.shot('tip'); self.check('첫 팁', 'F2' in text and 'HJOW' not in text); self.game.act(('esc', ''), wait=15); self.check('팁 닫기', self.dialogs() == [])


def drive(probe, mission):
    """한 판본의 모든 단계다. 게임 오류도 문제 목록에 남긴다."""
    try:
        with probe.game as game:
            game.wait(20); probe.shot('main'); probe.knowledge('')
            if mission: visit(probe, game)
            probe.tip()
        if game.exit: probe.problems.append(f'종료 코드 {game.exit}')
    except Exception as error:  # 한 판본이 실패해도 다른 판본의 결과는 남긴다.
        probe.problems.append(f'{type(error).__name__}: {error}')


def visit(probe, game):
    """1-1에 들어가 F6 창에 흐린 유닛이 있는지 보고 메인 메뉴로 돌아와 다시 확인한다."""
    game.act(('script-command', 'MissionBegin,thewarbegins'), wait=60)
    for _ in range(40):  # 시작 안내 창을 모두 닫을 때까지 첫 단추를 누른다.
        dialogs = json.loads(game.call('netstorm_dialog'))['dialogs']
        if not dialogs and probe.view()['phase'] == 'mission': break
        buttons = [item for item in (dialogs[0]['buttons'] if dialogs else []) if item['enabled']]
        if buttons and dialogs[0]['kind'] != 'loading': game.click(buttons[0]['x'], buttons[0]['y'], 20)
        else: game.wait(20)
    game.act(('key', 'f6'), wait=20); cards = probe.cards(); probe.seen['mission'] = cards; probe.shot('mission-f6')
    probe.check('미션 F6', len(cards) > 28 and any(not enabled for _, enabled in cards[4:])); game.click(probe.size[0] - 200, probe.size[1] - 60, 20)
    game.act(('esc', ''), wait=15)
    for label in ('Game', 'Leave Mission', 'Main Menu'):  # 게임 메뉴와 확인 창의 단추를 눌러 떠난다.
        windows = json.loads(game.call('netstorm_dialog'))['dialogs']; found = [item for item in (windows[0]['buttons'] if windows else probe.items()) if item['label'].strip() == label]; probe.check('게임 메뉴 ' + label, found)
        if found: game.click(found[-1]['x'], found[-1]['y'], 20)
    for _ in range(20):  # 월드를 정리하고 메인 메뉴가 나올 때까지 기다린다.
        if probe.view()['phase'] == 'menu': break
        game.wait(20)
    probe.check('메인 메뉴 복귀', probe.view()['phase'] == 'menu'); probe.knowledge('after-'); probe.check('미션 전과 같음', probe.seen.get('after-cards') == probe.seen.get('cards'))


def compare(probes, out, names):
    """두 판본의 같은 장면에서 값이 다른 화소 수를 센다. 구름이 움직이는 장면도 있으므로 판정에는 쓰지 않고 적어만 둔다."""
    result = {}
    # 장면 이름마다 두 판본의 그림을 열어 다른 화소 수를 센다.
    for name in names:
        first, second = (Path(probe.game.out) / f'{name}.png' for probe in probes)
        if not first.exists() or not second.exists(): continue
        a, b = Image.open(first).convert('RGB'), Image.open(second).convert('RGB')
        if a.size != b.size: result[name] = f'크기 {a.size} {b.size}'; continue
        difference = ImageChops.difference(a, b).convert('L').point(lambda value: 255 if value else 0); result[name] = difference.histogram()[255]
        sheet = Image.new('RGB', (a.width * 2, a.height)); sheet.paste(a, (0, 0)); sheet.paste(b, (a.width, 0)); sheet.save(Path(out) / f'{probes[0].language}-{name}-pair.png')
    return result


def main():
    """언어마다 두 판본을 동시에 돌리고 결과를 result.json에 남긴다. 문제가 있으면 1이다."""
    values = [value for value in sys.argv[1:] if value != '--mission']; out = Path(values[0]).resolve(); out.mkdir(parents=True, exist_ok=False)
    languages = values[1].split(',') if len(values) > 1 else ['korean']; size = tuple(map(int, values[2].split('x'))) if len(values) > 2 else (1024, 768); report, failed = {}, False
    # 언어마다 두 판본을 몰아 문제와 관찰값의 일치 여부를 기록한다.
    for language in languages:
        probes = [Probe(which, out, language, size) for which in ('dn', 'cp')]; threads = [threading.Thread(target=drive, args=(probe, '--mission' in sys.argv)) for probe in probes]
        # 두 판본의 조작 스레드를 동시에 시작한다.
        for thread in threads: thread.start()
        # 두 조작 스레드가 끝날 때까지 기다린다.
        for thread in threads: thread.join()
        dn, cp = probes; same = {key: dn.seen.get(key) == cp.seen.get(key) for key in dn.seen | cp.seen}
        report[language] = {'problems': {probe.which: probe.problems for probe in probes}, 'same': same, 'differentPixels': compare(probes, out, ['main', 'help', 'opened', 'unit', 'closed', 'tip']), 'seen': dn.seen}
        failed |= bool(dn.problems or cp.problems or not all(same.values())); print(language, json.dumps({key: report[language][key] for key in ('problems', 'same', 'differentPixels')}, ensure_ascii=False), flush=True)
    (out / 'result.json').write_text(json.dumps(report, ensure_ascii=False, indent=1), encoding='utf-8'); return int(failed)


if __name__ == '__main__': sys.exit(main())
