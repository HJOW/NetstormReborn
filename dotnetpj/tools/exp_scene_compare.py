# -*- coding: utf-8 -*-
"""같은 미션·같은 입력·같은 고정 시각으로 두 판본을 돌려 화면과 소리를 장면별로 비교한다.

사용: python -X utf8 dotnetpj/tools/exp_scene_compare.py <결과 폴더> [장면 이름,...] [--lang korean] [--only dn|cp]
  장면마다 입력 대본을 만들어 두 실행 파일에 주고, 정한 간격으로 찍은 논리 화면의 다른 화소 수와 자리, 소리 기록을 견준다.
  다른 화면은 <결과 폴더>/<장면>/diff-<프레임>.png(왼쪽 DN, 가운데 cpppj, 오른쪽 차이)로 남긴다. 실제 창이 뜬다.
  고정 시각이라 체감(실제 시계의 매끄러움)은 볼 수 없다. 그것은 exp_mcp.py를 쓰는 다른 도구로 본다.
  cpppj는 exp-trace-cpppj.patch를 붙인 실행본을 EXP_CPP_EXE로 준다. 2026-12-27 DN 2.486(DN-EXP-T-01)에서 추가했다.
"""
import argparse, os, subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image

# 저장소 루트 디렉터리를 가리키는 경로이다.
ROOT = Path(__file__).resolve().parents[2]
# 판본별 게임 실행 파일 경로이며 환경 변수로 바꿀 수 있다.
EXE = {'dn': Path(os.environ.get('EXP_DN_EXE', ROOT / 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe')),
       'cp': Path(os.environ.get('EXP_CPP_EXE', ROOT / 'cpppj/build/bin/Release/Netstorm.exe'))}
START = 130  # 시작 대화를 닫은 뒤 장면을 시작하는 프레임이다.
# 미션마다 시작 대화를 닫는 자리다(1024x768, 한국어).
DISMISS = {'thewarbegins': '592,485', 'bc6mows76': '612,573', 'finalconfrontation': '593,471'}
# 언어마다 안내 글 길이가 달라 단추 자리도 다르다. 여기 없는 언어는 DISMISS를 쓴다. 자리가 틀리면 대화가 안 닫혀 가짜 0이 나온다.
DISMISS_LANG = {('thewarbegins', 'english'): '620,499', ('thewarbegins', 'german'): '636,507', ('thewarbegins', 'spanish'): '630,500'}


def intro(mission, lang='korean'):
    """시작 대화를 닫는 공통 앞부분이다. 두 판본에 떠 있는 같은 프레임에서만 누른다."""
    spot = DISMISS_LANG.get((mission, lang), DISMISS.get(mission))
    if spot is None: return []  # 시작 대화를 그대로 두는 장면이다(아군 AI 전투처럼 입력이 없는 비교).
    return [(40, 'pointer', '0,' + spot), (42, 'click', 'screen:' + spot), (50, 'pointer', '0,620,300')]


def at(frame, spot, button='click'):
    """커서를 옮긴 다음 프레임에 누른다."""
    return [(frame, 'pointer', '0,' + spot), (frame + 2, button, 'screen:' + spot)]


def hover(frame, *spots, stay=40):
    """여러 자리에 차례로 커서를 올려 둔다."""
    return [(frame + index * stay, 'pointer', '0,' + spot) for index, spot in enumerate(spots)]


# 장면 정의에서 시작 단계 목록을 짧게 가리키는 별칭이다.
S = START
# 「전쟁의 시작」의 처음 화면에서 읽은 자리다.
PRIEST, TEMPLE, GEYSER, ISLET, WORKSHOP, GROUND, SKY = '520,383', '385,430', '634,345', '586,530', '867,745', '720,340', '500,650'
GOLEM_CARD, BRIDGE_CARD, SPOT = '42,181', '60,43', '560,370'
# 골렘을 덱에서 골라 신전 옆 땅에 놓는 공통 입력이다. 완성되면 SPOT에 선다.
GOLEM = at(S, GOLEM_CARD) + at(S + 10, SPOT) + [(S + 20, 'pointer', '0,' + SKY)]
# 장면 이름 → (미션, 입력 목록, 끝 프레임, 촬영 간격[, 더할 실행 인자])
SCENES = {
    'idle': ('thewarbegins', [], S + 1500, 25),  # 날씨·간헐천·물결·적 AI
    'deck': ('thewarbegins', hover(S, '42,10', '20,43', '60,43', '20,78', '60,78', '42,181', '42,300', '40,730'), S + 340, 5),  # 짧은 도움말
    'names': ('thewarbegins', hover(S, PRIEST, TEMPLE, GEYSER, ISLET, WORKSHOP, GROUND, SKY), S + 300, 5),  # 이름표·체력 막대
    'priest': ('thewarbegins', at(S, PRIEST) + at(S + 60, GROUND) + at(S + 300, PRIEST), S + 420, 5),  # 선택과 이동
    'golem': ('thewarbegins', GOLEM, S + 1000, 10),  # 골렘 생산
    'collect': ('thewarbegins', GOLEM + at(S + 900, '553,358') + at(S + 920, GEYSER) + [(S + 940, 'pointer', '0,' + SKY)], S + 2600, 20),  # 채취 왕복
    'bridge': ('thewarbegins', at(S, BRIDGE_CARD) + hover(S + 10, '520,440', '500,450', '560,440', SKY, '540,435', stay=20) + at(S + 120, '540,435') + [(S + 140, 'pointer', '0,' + SKY)], S + 500, 5),  # 다리 미리보기와 놓기
    'menus': ('thewarbegins', at(S, PRIEST, 'right') + [(S + 40, 'esc', '')] + at(S + 60, TEMPLE, 'right') + [(S + 100, 'esc', '')] + at(S + 120, GEYSER, 'right') + [(S + 160, 'esc', '')]
              + at(S + 180, WORKSHOP, 'right') + [(S + 220, 'esc', '')] + at(S + 240, GROUND, 'right'), S + 300, 5),  # 객체 메뉴
    'minimap': ('thewarbegins', [(S, 'pointer', '0,40,728'), (S + 2, 'down', 'screen:40,728'), (S + 10, 'pointer', '0,55,735'), (S + 20, 'pointer', '0,25,715'), (S + 30, 'pointer', '0,60,750'), (S + 40, 'up', 'screen:60,750'),
                                 (S + 60, 'pointer', '0,500,400')], S + 100, 2),
    'latency': ('thewarbegins', at(S, PRIEST) + at(S + 12, GROUND), S + 40, 1),  # 누른 뒤 표시가 바뀌는 프레임
    'pickup': ('thewarbegins', at(S, GOLEM_CARD) + [(S + 10, 'pointer', '0,' + SPOT), (S + 20, 'pointer', '0,' + SKY), (S + 30, 'pointer', '0,' + GOLEM_CARD), (S + 40, 'pointer', '0,40,300'), (S + 50, 'pointer', '0,' + SKY), (S + 60, 'right', 'screen:' + SKY)], S + 70, 1),  # 덱에서 집기·옮기기·취소
    'drag': ('thewarbegins', [(S, 'pointer', '0,40,728'), (S + 2, 'down', 'screen:40,728'), (S + 10, 'pointer', '0,55,735'), (S + 20, 'pointer', '0,25,715'), (S + 30, 'up', 'screen:25,715')], S + 40, 1),  # 미니맵 끌기의 프레임별 이동
    'esc': ('thewarbegins', [(S, 'esc', '')] + [(S + 30 * index, 'pointer', f'0,{x},8') for index, x in enumerate((40, 120, 200, 280, 360, 440), 1)] + [(S + 220, 'pointer', '0,140,60')], S + 260, 5),  # 가로 메뉴
    'keys': ('thewarbegins', [(S + 5, 'text', 't'), (S + 60, 'text', 'n'), (S + 120, 'text', 'p'), (S + 150, 'text', 'r'), (S + 180, 'text', 'h'), (S + 210, 'text', 't'), (S + 230, 'key', 'left'), (S + 235, 'keyup', 'left')], S + 260, 5),
    'topmenu': ('thewarbegins', [(S, 'esc', '')] + at(S + 10, '100,7') + hover(S + 20, '110,30', '110,60', '110,90', stay=15) + at(S + 70, '157,7') + [(S + 90, 'pointer', '0,165,40')] + at(S + 110, '213,7') + [(S + 130, 'pointer', '0,220,60')]
                + at(S + 150, '300,7') + [(S + 170, 'pointer', '0,310,40')], S + 200, 5),  # 가로 메뉴의 펼친 목록
    'about': ('thewarbegins', at(S, PRIEST, 'right') + at(S + 20, '556,452') + [(S + 80, 'esc', '')] + at(S + 100, GEYSER, 'right') + at(S + 120, '662,352'), S + 200, 5),  # 정보 창
    'cast': ('thewarbegins', at(S, PRIEST, 'right') + [(S + 20, 'pointer', '0,560,402')] + hover(S + 40, '700,402', '700,415', stay=10) + at(S + 60, '700,402') + [(S + 80, 'pointer', '0,' + GROUND)] + at(S + 100, GROUND)
             + [(S + 120, 'pointer', '0,' + SKY)], S + 1300, 20),  # 사제의 건설 메뉴·배치·건설 진행
    'poor': ('thewarbegins', at(S, GOLEM_CARD) + at(S + 60, BRIDGE_CARD) + [(S + 80, 'pointer', '0,' + SKY)], S + 200, 2, ['--test-start-sp', '10']),  # 금액 부족 점멸
    'salvage': ('thewarbegins', GOLEM + at(S + 900, '553,358', 'right') + hover(S + 920, '590,440', '590,455', '590,470', stay=15), S + 1000, 5),  # 골렘 메뉴
    'battle': ('thewarbegins', [], 7000, 50, ['--test-ally-ai', 'normal', '--test-ally-policy', 'legacy']),  # 아군 AI 전투: 유닛 이동·투사체·폭발·파괴·날씨
    'whirl': ('masterofwhirligigs', [], 6000, 50, ['--test-ally-ai', 'normal', '--test-ally-policy', 'legacy']),  # 훨리기그 전투
    'golems': ('bc6mows76', at(S, '152,395') + at(S + 20, '170,345') + at(S + 60, '152,437') + at(S + 80, '740,430') + at(S + 200, '200,505') + [(S + 220, 'right', 'screen:740,460'), (S + 240, 'esc', '')]
               + at(S + 260, '240,455') + at(S + 280, '900,300') + at(S + 300, '520,383') + at(S + 320, '700,440'), S + 700, 5),  # 골렘 채취·이동·취소, 빈 하늘 거부, 사제 이동
    'factory': ('bc6mows76', at(S, '500,465') + hover(S + 20, '42,10', '20,43', '42,181', '42,230', '42,280', '42,330') + at(S + 280, '500,465', 'right') + [(S + 310, 'esc', '')] + at(S + 320, '400,460', 'right') + [(S + 350, 'esc', '')]
                + at(S + 360, '635,460', 'right') + [(S + 390, 'esc', '')] + at(S + 400, '445,398', 'right') + [(S + 430, 'esc', '')] + at(S + 440, '552,402', 'right') + [(S + 470, 'esc', '')], S + 500, 5),  # 생산 건물·워크샵·제네레이터·방어물의 선택과 메뉴
    'archer': ('finalconfrontation', at(S, '727,265') + at(S + 30, '880,265') + at(S + 60, '741,300', 'right') + [(S + 100, 'esc', '')] + at(S + 110, '758,335') + [(S + 120, 'pointer', '0,960,540')] + at(S + 150, '535,290', 'right') + [(S + 180, 'esc', '')]
               + at(S + 190, '518,385') + at(S + 210, '640,300'), S + 400, 5),  # 발사기의 선택·사거리·메뉴와 바람 신전
    'salvageall': ('bc6mows76', at(S, '200,505', 'right') + at(S + 20, '250,526') + at(S + 60, '330,490', 'right') + at(S + 80, '380,500') + at(S + 120, '520,383', 'right') + [(S + 140, 'pointer', '0,560,403')], S + 260, 5),  # 골렘과 제네레이터 회수, 사제의 건설 하위 메뉴
    'build': ('bc6mows76', at(S, '520,383', 'right') + at(S + 20, '560,403') + hover(S + 40, '740,403', '740,418', '740,433', stay=15) + at(S + 90, '740,437') + hover(S + 110, '650,360', '780,430', stay=20) + at(S + 150, '780,430') + [(S + 170, 'pointer', '0,600,650')], S + 900, 10),  # 사제의 건설: 하위 메뉴, 배치 미리보기, 짓기
    'mowidle': ('bc6mows76', [], S + 300, 10),  # 건물과 유닛이 많은 미션의 처음 장면
    'finalidle': ('finalconfrontation', [], S + 300, 10),
    'chat': ('thewarbegins', [(S + 5, 'key', 'enter'), (S + 20, 'text', 'hello'), (S + 40, 'key', 'enter')], S + 700, 10),
}


def run(which, out, scene, lang):
    """한 판본에서 장면 하나를 실행하고 결과 폴더를 돌려준다."""
    mission, steps, end, every, *extra = SCENES[scene]
    folder = (Path(out) / scene / which).resolve(); user = folder / 'user'
    if folder.exists():
        import shutil; shutil.rmtree(folder)
    user.mkdir(parents=True)
    lines = intro(mission, lang) + steps + [(frame, 'snapshot', (folder / f'{frame:05d}.bmp').as_posix()) for frame in range(S, end, every)]
    script = folder / 'steps.tsv'
    script.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame, op, arg in sorted(lines, key=lambda row: row[0])), encoding='utf-8')
    args = [str(EXE[which])] + (['--run', str(ROOT / 'assets/game-data')] if which == 'cp' else ['--handle', 'Youpson'])
    args += ['--mission', mission, '--window', '--mute-audio', '--frames', str(end + 5), '--fixed-frame-ms', '25', '--fixed-unix-seconds', '1798700000',
             '--set', f'SCREENW=1024;SCREENH=768;WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;currentLanguage={lang}', '--ui-script', str(script)] + [item for item in (extra[0] if extra else []) if not (which == 'dn' and item == 'normal')]  # 아군 AI의 난이도 값은 cpppj만 받는다.
    env = dict(os.environ, NETSTORM_USER_DATA=str(user), NETSTORM_EXP_TRACE=str(folder / 'trace.tsv'))
    with open(folder / 'console.txt', 'wb') as log: code = subprocess.run(args, cwd=EXE[which].parent, env=env, stdout=log, stderr=subprocess.STDOUT, timeout=600).returncode
    if code: print(which, scene, '종료 코드', code, (folder / 'console.txt').read_text(encoding='utf-8', errors='replace')[-400:])
    return folder


def sounds(folder):
    """소리 기록을 (프레임, 이름, 인자) 목록으로 읽는다."""
    path = folder / 'trace.tsv'
    rows = path.read_text(encoding='utf-8', errors='replace').split('\n') if path.exists() else []
    return [tuple(row.split('\t')[1:]) for row in rows if row.startswith('SND')]


def compare(out, scene):
    """찍은 화면과 소리를 견줘 한 장면의 결과를 찍는다."""
    base = Path(out) / scene; worst = []; total = 0
    # 이전 실행에서 남은 차이 그림을 지운다.
    for old in base.glob('diff-*.png'): old.unlink()
    # 같은 프레임의 두 그림을 화소 단위로 견준다.
    for left in sorted((base / 'dn').glob('*.bmp')):
        right = base / 'cp' / left.name
        if not right.exists(): continue
        total += 1
        a, b = (np.asarray(Image.open(path).convert('RGB')).astype(int) for path in (left, right))
        mask = (a != b).any(axis=2)
        if mask.any():
            y, x = np.nonzero(mask); worst.append((int(mask.sum()), left.stem, (int(x.min()), int(y.min()), int(x.max()) + 1, int(y.max()) + 1), a, b, mask))
    if not total: print(f'[{scene}] 견줄 화면이 없습니다. 위의 종료 코드를 보세요.'); return
    print(f'[{scene}] 화면 {total}장 중 다른 화면 {len(worst)}장')
    # 처음 다른 장면과 가장 많이 다른 장면을 그림으로 남긴다.
    for count, stem, box, a, b, mask in {row[1]: row for row in worst[:2] + sorted(worst, key=lambda row: -row[0])[:2]}.values():
        print('   프레임', stem, '다른 화소', count, '자리', box)
        Image.fromarray(np.hstack([a, b, np.where(mask[..., None], (255, 0, 0), a // 3)]).astype('uint8')).save(base / f'diff-{stem}.png')
    dn, cp = (sounds(base / which) for which in ('dn', 'cp'))
    print(f'   소리 DN {len(dn)}건, cpppj {len(cp)}건', '같음' if dn == cp else '다름')
    if dn != cp:
        import difflib
        # 두 판본의 소리 기록이 다르면 차이 줄을 앞에서 14개까지 출력한다.
        for line in [l for l in difflib.unified_diff(['\t'.join(r) for r in cp], ['\t'.join(r) for r in dn], 'cpppj', 'DN', lineterm='', n=0) if not l.startswith('@@')][:14]: print('     ', line)


if __name__ == '__main__':
    # 출력 폴더와 장면 목록을 받는 명령줄 해석기이다.
    parser = argparse.ArgumentParser(); parser.add_argument('out'); parser.add_argument('scenes', nargs='?', default=','.join(SCENES))
    parser.add_argument('--lang', default='korean'); parser.add_argument('--only')
    # 해석한 명령줄 옵션 값이다.
    options = parser.parse_args()
    # 고른 장면마다 실행과 비교를 한다.
    for name in options.scenes.split(','):
        # 한 장면을 지정한 판본 또는 두 판본 모두에서 실행한다.
        for side in ([options.only] if options.only else ['dn', 'cp']): run(side, options.out, name, options.lang)
        compare(options.out, name); sys.stdout.flush()
