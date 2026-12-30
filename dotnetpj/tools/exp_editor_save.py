# -*- coding: utf-8 -*-
"""편집기에서 유닛을 놓고 새 이름으로 저장한 뒤, 게임을 다시 켜 그 맵을 열어 놓은 유닛이 남아 있는지 확인한다.

사용: python -X utf8 dotnetpj/tools/exp_editor_save.py <새 결과 폴더>
  Windows와 Linux에서 같은 파일을 쓴다. 실행 파일은 EXP_DN_EXE로 고를 수 있다. 사용자 폴더는 결과 폴더 안에만 만든다.
  입력이 들어가는 프레임은 실행마다 조금 달라 맵 파일의 바이트까지 견주지는 않는다. 그 비교는 --ui-script로 한다(docs/dotnet-linux-2498-20261229.md). 실제 창을 띄우는 검사다(AGENTS 실행 확인 규칙).
  2026-12-29 DN 2.498(R10-03)에서 추가했다.
"""
import hashlib, sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from exp_mcp import Game

NAME, SPOT = 'AAMap', (430, 420)  # 저장할 이름(목록 첫 줄에 오도록 고름)과 썬더 제네레이터를 놓을 자리(1024x768의 Beginning 지도)다.
FIXED = ('--fixed-frame-ms', '25', '--fixed-unix-seconds', '1798700000')


def objects(game):
    """보고서의 raw_object 줄에서 (TYPE, 소유자)별 개수를 센다. 좌표는 보고서에 없어 화면으로 본다."""
    rows = (line.split('\t') for line in game.call('netstorm_report').split('\n') if line.startswith('raw_object\t'))
    return Counter((int(cell[2]), int(cell[3])) for cell in rows)


# 유닛을 놓아 새 이름으로 저장한 뒤 다시 열어 남아 있는지 확인한다.
def main():
    out = Path(sys.argv[1]).resolve(); out.mkdir(parents=True)
    # 1. Beginning을 열어 덱의 썬더 제네레이터(20,192)를 놓고 Edit ▸ Save as로 저장한다.
    with Game('dn', out, lang='english', extra=FIXED) as game:
        game.wait(150); game.act(('click', 'Edit'), wait=60); game.click(386, 440, wait=200); before = objects(game)
        game.click(20, 192, wait=20); game.pointer(*SPOT); game.click(*SPOT, wait=400); game.pointer(700, 650); placed = objects(game); game.shot('placed')
        game.act(('esc', ''), wait=20); game.click(152, 8, wait=20); game.click(170, 25, wait=40)
        game.act(('text', NAME), wait=20); game.click(483, 419, wait=120); game.shot('saved')
    first = game.exit
    maps = sorted(path for path in (out / 'user').rglob('*') if path.is_file() and path.name.lower().startswith(NAME.lower()))
    # 2. 새로 켠 게임의 목록에서 방금 저장한 맵을 연다.
    with Game('dn', out, lang='english', extra=FIXED) as game:
        game.wait(150); game.act(('click', 'Edit'), wait=60); game.shot('list'); game.click(545, 202, wait=200); game.shot('reopened'); again = objects(game)
    added = placed - before
    print('종료', first, game.exit); print('객체 수', sum(before.values()), sum(placed.values()), sum(again.values())); print('놓은 것 (TYPE, 소유자)', dict(added), '다시 열었을 때', {key: again[key] for key in added})
    # 저장된 맵 파일의 상대 경로, 크기, 해시 앞부분을 출력한다.
    for path in maps: print(path.relative_to(out).as_posix(), path.stat().st_size, hashlib.sha256(path.read_bytes()).hexdigest()[:16])
    bad = [text for text, good in (('종료 코드', first == game.exit == 0), ('놓은 유닛 없음', bool(added)), ('저장 파일 없음', any(p.suffix == '.fort' for p in maps)), ('다시 연 맵에 유닛 없음', added and all(again[key] >= placed[key] for key in added))) if not good]
    print('실패', bad); return bool(bad)


if __name__ == '__main__': sys.exit(main())
