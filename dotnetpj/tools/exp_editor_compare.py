# -*- coding: utf-8 -*-
"""편집기에서 좌클릭·Shift/Ctrl 클릭·선택 키의 결과를 두 판본에서 비교한다. 지도는 저장하지 않는다.

사용: python -X utf8 dotnetpj/tools/exp_editor_compare.py <결과 폴더> [dn,cp]
  Beginning 지도를 편집기로 열고 단계마다 카메라, 기록의 선택(SEL) 줄, 소유자·다리 품질이 바뀐 객체를 찍는다.
  실제 마우스·키보드를 쓰므로 실행하는 동안 PC를 만지지 않는다. 2026-12-27 DN 2.484(DN-EXP-I-07·I-08)에서 추가했다.
"""
import sys, time
from exp_mcp import Game
from exp_real_input import Window, key, tap

# (이름, 함께 누를 키, 클릭 좌표 또는 누를 키) 순서다. 좌표는 1024x768 화면에서 읽었다.
STEPS = [('사제 클릭', None, (520, 382)), ('땅 클릭', None, (450, 400)), ('선 제네레이터 클릭', None, (408, 325)), ('Shift+사제', 0x10, (520, 382)),
         ('Ctrl+썬더 제네레이터', 0x11, (905, 412)), ('다시 Ctrl', 0x11, (905, 412)), ('Ctrl+다리', 0x11, (535, 172)), ('Ctrl+다리 2', 0x11, (535, 172)), ('Ctrl+다리 3', 0x11, (535, 172)),
         ('Ctrl+적 신전', 0x11, (590, 390)), ('적 신전 클릭', None, (590, 390)), ('Ctrl+선 제네레이터', 0x11, (408, 325)), ('하늘 클릭', None, (900, 700)), ('N', None, 0x4e), ('P', None, 0x50), ('F5', None, 0x74), ('F6', None, 0x75), ('H', None, 0x48), ('F4', None, 0x73), ('R', None, 0x52)]


def objects(game):
    """보고서의 raw_object 줄에서 객체 번호→(TYPE, 소유자, 프레임)을 읽는다."""
    rows = (line.split('\t') for line in game.call('netstorm_report').split('\n') if line.startswith('raw_object\t'))
    return {int(cell[1]): tuple(map(int, cell[2:5])) for cell in rows}


# 편집기의 선택 동작을 두 판본에서 차례로 실행해 비교한다.
def main():
    # 판본마다 편집기에서 지도를 열어 시험한다.
    for which in (sys.argv[2] if len(sys.argv) > 2 else 'dn,cp').split(','):
        with Game(which, f'{sys.argv[1]}/{which}', lang='english') as g:
            g.wait(200); window = Window(g.process.pid); window.front()
            window.click(354 if which == 'dn' else 394, 343); g.wait(60); g.shot('list'); window.click(386, 440); g.wait(300); g.shot('start')
            before = objects(g); print(which, '다른 편 객체', {sid: cell for sid, cell in before.items() if cell[1] not in (0, 1)})
            # 수정 키를 누른 상태의 클릭과 선택 키 입력을 차례로 시험한다.
            for name, modifier, target in STEPS:
                _, line = g.note('')
                if modifier: key(modifier); time.sleep(.05)
                if isinstance(target, tuple): window.click(*target)
                else: tap(target)
                time.sleep(.1)
                if modifier: key(modifier, False)
                g.wait(30); camera, slots = g.state()[0], objects(g)
                # 애니메이션으로 바뀐 프레임은 빼고 소유자 변화와 다리(TYPE 82)의 품질 프레임만 본다.
                changed = [f'{sid} {before[sid]}→{cell}' for sid, cell in slots.items() if sid in before and (before[sid][1] != cell[1] or cell[0] == 82 and before[sid] != cell)]
                print(which, name, camera, [r[1:] for r in g.rows(line) if r[0] == 'SEL'][-1:], [r[2] for r in g.rows(line) if r[0] == 'SND'], changed[:4]); before = slots
            g.shot('end')
        print(which, 'exit', g.exit)


if __name__ == '__main__': main()
