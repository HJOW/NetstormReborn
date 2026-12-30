#!/usr/bin/env python3
"""실제 CPP 창에서 메인 메뉴 도움말의 「지식」과 시작 팁을 확인한다.

사용: python tools/cpp_main_menu_knowledge_smoke.py --output extracted/<새 폴더> [--exe Netstorm.exe] [--game 게임 폴더] [--size 1024x768] [--languages english,korean]
사용자 폴더는 결과 폴더 안에 따로 만든다. 2026-12-30 CP1593(CP-TIP-1·CP-KNOW-2) 확인용으로 추가했다.
"""
import argparse
import json
import os
from pathlib import Path
import re
import subprocess

# 제품과 자산을 찾는 저장소 루트이며 결과는 extracted 에만 저장한다.
ROOT = Path(__file__).resolve().parents[1]
# 도움말 메뉴의 세 행과 지식 행의 명령 번호다.
HELP, KNOWLEDGE, TECHNICAL, TELL = 0x02000017, 0x020000a0, 0x02000049, 0x02000095
# 언어별 「지식」 행의 글이다.
LABELS = {'english': 'Knowledge', 'korean': '지식', 'japanese': '知識', 'german': 'Wissen', 'french': 'Connaissance', 'spanish': 'conocimiento'}

# 도움말 창의 「뒤로」 단추 글이다.
BACK = {'english': 'Back', 'korean': '뒤로', 'japanese': '戻る', 'german': 'Zurück', 'french': 'Retour', 'spanish': 'Volver'}


def blocks(path):
    """보고 이름마다 (열쇠, 값 목록) 행을 순서대로 모은다."""
    result = {}
    for block in re.split(r'(?m)^frame\t', path.read_text(encoding='utf-8'))[1:]:  # 관측 하나씩 나눈다.
        header, body = block.split('\n', 1)
        result[header.split('\t', 1)[1]] = [line.split('\t') for line in body.splitlines()]
    return result


def visible_items(rows):
    """보이는 메뉴 항목의 명령 번호, 인자, 흐림 여부를 돌려준다."""
    return [(int(row[4]), int(row[5]), bool(int(row[3]) & 0x200)) for row in rows if row[0] == 'raw_menu_item' and row[-2] == '1']


def value(rows, key):
    """첫 번째로 나온 열쇠의 값 목록이다. 없으면 빈 목록이다."""
    return next((row[1:] for row in rows if row[0] == key), [])


def main():
    """언어마다 별도 프로세스로 열기, 유닛 도움말 왕복, 바깥 클릭, ESC, 첫 팁을 차례로 실행한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--exe', type=Path, default=ROOT/'cpppj/build/bin/Release/Netstorm.exe')
    parser.add_argument('--game', type=Path, default=ROOT/'assets/game-data')
    parser.add_argument('--size', default='1024x768')
    parser.add_argument('--languages', default='english,korean')
    args = parser.parse_args()
    output, (width, height) = args.output.resolve(), map(int, args.size.split('x'))
    if not output.is_relative_to(ROOT/'extracted') or output.exists():
        parser.error('존재하지 않는 extracted 하위 경로가 필요합니다')
    output.mkdir(parents=True)
    # 바람 줄의 첫 유닛 카드 가운데다: 카드 폭 71.5, 간격 2, 줄 높이 106(RawKnowledgeMenu 의 배치 식).
    card = (int(width // 2 - 65 * 8.8 * 0.5) + 74 + 36, 106 - 212 - 18 + height // 2 + 40)
    outside = (20, height - 20)
    results = {}
    for language in args.languages.split(','):  # 언어마다 새 사용자 폴더를 쓴다.
        folder = output/language; folder.mkdir()
        label, shot = LABELS[language], lambda name: str(folder/f'{name}.bmp')
        steps = [(20, 'report', 'main'), (24, 'click', 'Help'), (32, 'report', 'help'), (32, 'snapshot', shot('help')),
                 (36, 'click', label), (48, 'report', 'opened'), (48, 'snapshot', shot('opened')),
                 (52, 'click', f'screen:{card[0]},{card[1]}'), (64, 'report', 'unit'), (64, 'snapshot', shot('unit')),
                 (68, 'click', BACK[language]), (80, 'report', 'back'), (80, 'snapshot', shot('back')),
                 (84, 'click', f'screen:{outside[0]},{outside[1]}'), (94, 'report', 'closed'), (94, 'snapshot', shot('closed')),
                 (98, 'click', 'Help'), (104, 'click', label), (114, 'report', 'again'), (118, 'esc', ''), (126, 'report', 'escaped'),
                 (130, 'script-command', 'Tell,Tips'), (140, 'report', 'tip'), (140, 'snapshot', shot('tip'))]
        plan = folder/'steps.tsv'; plan.write_text(''.join(f'{frame}\t{op}\t{arg}\n' for frame, op, arg in steps), encoding='utf-8', newline='\n')
        settings = f'WelcomeGiven=1;tellTips=0;tipNumber=0;autoDemo=0;intro=1;passedDiags=1;maxFPS=40;SCREENW={width};SCREENH={height};currentLanguage={language}'
        command = [str(args.exe.resolve()), '--run', str(args.game.resolve()), '--window', '--no-audio', '--frames', '150', '--set', settings, '--ui-script', str(plan), '--ui-report', str(folder/'report.tsv')]
        with (folder/'client.log').open('wb') as log:
            run = subprocess.run(command, cwd=ROOT, env=dict(os.environ, NETSTORM_USER_DATA=str(folder/'user')), stdout=log, stderr=log, timeout=75, creationflags=subprocess.CREATE_NO_WINDOW)
        report = blocks(folder/'report.tsv') if (folder/'report.tsv').exists() else {}
        items = {name: visible_items(rows) for name, rows in report.items()}
        # 유닛 카드의 행이다. 보유하지 않은 유닛은 이름 줄이 흐리다.
        units = {name: [(number, dim) for command, number, dim in rows if command == HELP and 0 < number < 256] for name, rows in items.items()}
        # 화면 버튼 수와 등록된 부품 수다. 닫은 뒤 처음과 같아야 남은 카드가 없다.
        buttons = {name: value(rows, 'RawButtons')[:2] for name, rows in report.items()}
        tip = '\n'.join('\t'.join(row) for row in report.get('tip', []) if row[0].startswith('raw_html'))
        checks = {
            'exit': run.returncode == 0,
            'order': [command for command, _, _ in items.get('help', [])] == [HELP, KNOWLEDGE, TECHNICAL, TELL],
            'opened': len({number for number, _ in units.get('opened', [])}) > 20 and not any(dim for _, dim in units['opened']),
            'unitHelp': value(report.get('unit', []), 'raw_help')[:1] not in ([], ['0']) and not units.get('unit'),
            'back': bool(units.get('back')) and units['back'] == units.get('opened'),
            'closed': not units.get('closed') and buttons.get('closed') == buttons.get('main'),
            'again': bool(units.get('again')) and units['again'] == units.get('opened'),
            'escaped': not units.get('escaped') and buttons.get('escaped') == buttons.get('main'),
            'firstTip': 'F2' in tip and 'HJOW' not in tip,
        }
        results[language] = dict(checks=checks, units=len({number for number, _ in units.get('opened', [])}))
        print(language, results[language], flush=True)
    (output/'result.json').write_text(json.dumps(results, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    return int(not all(all(row['checks'].values()) for row in results.values()))


if __name__ == '__main__':
    raise SystemExit(main())
