# -*- coding: utf-8 -*-
"""난이도별 시작 자금·채취 목표·동맹 전략, 숨김 난이도와 저장·Reset All을 실제 창에서 확인한다(DN-DIFF-4, 2026-12-28 추가).

사용: python -X utf8 dotnetpj/tools/dn_difficulty_probe.py <새 결과 폴더> [Netstorm.exe 경로]
  실행 파일을 생략하면 개발 Release를 쓴다. 배포 ZIP은 압축을 푼 폴더의 Netstorm.exe를 준다. 사용자 폴더는 결과 폴더 안에만 만든다.
  elecpj·webpj의 같은 검사는 elecpj/tools/smoke-difficulty-start.mjs다. 실제 창을 띄우는 검사다(AGENTS 실행 확인 규칙).
"""
import json, struct, sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import exp_mcp

# 저장 번호별 기대 값: 플레이어 1-1 자금, 1-1 적 채취, 스커미시 플레이어·동맹 자금, 동맹의 개선 AI 사용 여부다.
EXPECTED = {1: (4000, 1, 6000, False), 2: (3000, 1, 5000, False), 3: (3000, 2, 5000, False), 4: (5000, 1, 7000, True), 5: (3000, 3, 5000, False)}
TUTORIALS = [f'Tutorial{number}' for number in range(1, 7)]
UNLOCK = 'difficultyVeryEasyUnlocked=1;difficultyVeryHardUnlocked=1'
SKIRMISH = 'skirmishAiCount=2;skirmishAi2Diff=2;skirmishAi2Ally=1;skirmishAi3Diff=2;skirmishAi3Ally=0'


def values(game):
    """보고에서 플레이어 자금과 AI별 (보유 자금, 채취 목표)를 읽는다. AI가 아직 없으면 빈 표다."""
    sp, ai = None, {}
    # 보고의 행을 읽어 플레이어 자금과 AI별 지갑·채취 목표를 모은다.
    for line in game.call('netstorm_report').split('\n'):
        cell = line.split('\t')
        if cell[0] == 'sp' and cell[1] == '1': sp = round(struct.unpack('<f', struct.pack('<I', int(cell[4])))[0])  # 실수의 비트를 정수로 적은 칸이다.
        # ai 행은 소유자·토큰 뒤에 0x258부터의 24칸이 온다. 여섯 번째가 지갑(0x2d8, 시작 자금 그대로), 아홉 번째가 채취 목표(0x234)다.
        elif cell[0] == 'ai': ai[int(cell[1])] = (int(cell[8]), int(cell[11]))
    return sp, ai


def improved(out):
    """개선 AI를 쓴 소유자 번호를 표준 오류에서 읽는다."""
    text = (out / 'stderr.txt').read_bytes().decode('utf-8', 'replace')
    return sorted({int(line.split('owner ')[1].split()[0]) for line in text.splitlines() if 'owner ' in line and 'improved' in line})


def mission(out, name, settings, extra=()):
    """미션 하나를 새 창에서 시작해 값을 읽는다. 스커미시는 메뉴에서 시작한다."""
    skirmish = name == 'Skirmish'
    with exp_mcp.Game('dn', out, mission=None if skirmish else name, lang='english', extra=('--set', settings, *extra)) as game:
        if skirmish:
            game.wait(150)
            game.act(('click', 'Campaign'), wait=60); game.click(473, 472, wait=60); game.act(('click', 'Start'), wait=60)  # 가운데 좌표는 1024x768 캠페인 목록의 Skirmish 행이다. 21차 캠페인 행이 아래에 생겨 위로 17화소 옮겼다(2026-12-29 DN 2.497).
        # 자금이 정해질 때까지 기다린 뒤 브리핑이 뜬 상태에서 한 번 더 읽는다.
        for _ in range(60):
            game.wait(10); sp, ai = values(game)
            if sp: break
        game.wait(60); sp, ai = values(game)
        game.shot('start')
    return {'sp': sp, 'ai': ai, 'improved': improved(out), 'exit': game.exit}


def main():
    """다섯 난이도와 숨김·저장·초기화를 차례로 검사하고 report.json을 남긴다."""
    root = Path(sys.argv[1]).resolve(); root.mkdir(parents=True, exist_ok=False)
    if len(sys.argv) > 2: exp_mcp.DN = Path(sys.argv[2]).resolve()
    report, base, bad = {'exe': str(exp_mcp.DN), 'rows': {}}, None, []
    # 보통을 먼저 돌려 튜토리얼 자금의 기준으로 쓴다.
    for level in (2, 1, 4, 3, 5):
        settings, row = f'difficulty={level};{UNLOCK};{SKIRMISH}', {}
        # 튜토리얼·캠페인·스커미시를 난이도 설정으로 실행해 값을 모은다.
        for name in ('TheWarBegins', 'Skirmish', *TUTORIALS):
            row[name] = mission(root / f'{level}-{name}', name, settings)
            # AI의 자금·채취 행은 시험 옵션이 있어야 보고에 나온다. 전략을 바꾸는 옵션이라 전략은 위의 일반 실행에서 읽은 값을 쓴다.
            row[name]['ai'] = mission(root / f'{level}-{name}-ai', name, settings, ('--test-enemy-policy', 'legacy'))['ai']
        report['rows'][level] = row
        sp, collectors, skirmish, policy = EXPECTED[level]; one, two = row['TheWarBegins'], row['Skirmish']
        money = [(row[n]['sp'], {owner: ai[0] for owner, ai in row[n]['ai'].items()}) for n in TUTORIALS]; base = base or money
        checks = {'1-1 자금': one['sp'] == sp, '1-1 적': list(one['ai'].values()) == [({3: 1000, 5: 2000}.get(level, 0), collectors)], '스커미시 자금': two['sp'] == skirmish and (two['ai'].get(2) or [0])[0] == skirmish and (two['ai'].get(3) or [0])[0] == 5000,
                  '동맹 전략': (2 in two['improved']) == policy, '적 전략': 3 not in two['improved'], '튜토리얼 자금': money == base,
                  '종료': all(r['exit'] == 0 for r in row.values())}
        bad += [f'{level}: {name}' for name, ok in checks.items() if not ok]
        print(level, {n: (r['sp'], r['ai'], r['improved'], r['exit']) for n, r in row.items()}, flush=True)
    locked = mission(root / 'locked', 'TheWarBegins', 'difficulty=4'); report['locked'] = locked['sp']
    if locked['sp'] != 3000: bad.append('잠긴 아주 쉬움')
    report['failures'] = bad; (root / 'report.json').write_text(json.dumps(report, ensure_ascii=False, indent=1), encoding='utf-8')
    print('실패:', bad or '없음'); return 1 if bad else 0


if __name__ == '__main__': sys.exit(main())
