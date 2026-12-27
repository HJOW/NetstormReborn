# -*- coding: utf-8 -*-
"""아군 AI로 전투를 돌려 두 판본의 소리를 종류별로 센다.

사용: python -X utf8 dotnetpj/tools/exp_sound_kinds.py <결과 폴더> [미션,...] [프레임 수] [--reuse]
  고정 시각이라도 전개가 난수로 갈라지므로 횟수가 아니라 종류와 인자(첫 칸=전역 여부, 음량·좌우의 범위, 결과)를 본다.
  한쪽에만 나온 소리와 첫 칸이 다른 소리를 따로 찍는다. 실제 창이 뜬다. 2026-12-27 DN 2.486(DN-EXP-S-09)에서 추가했다.
"""
import collections, os, subprocess, sys
from pathlib import Path
from exp_scene_compare import EXE, ROOT

names = [a for a in sys.argv[1:] if not a.startswith('--')]
out = Path(names[0]).resolve(); missions = (names[1] if len(names) > 1 else 'thewarbegins').split(','); frames = names[2] if len(names) > 2 else '8000'
total = {'dn': collections.defaultdict(list), 'cp': collections.defaultdict(list)}
# 미션마다 두 판본을 동시에 돌린다. 고정 시각이라 속도가 결과를 바꾸지 않는다.
for mission in missions:
    running = []
    for which in ('dn', 'cp'):
        folder = out / mission / which; trace = folder / 'trace.tsv'
        if '--reuse' in sys.argv and trace.exists(): continue
        (folder / 'user').mkdir(parents=True, exist_ok=True); trace.unlink(missing_ok=True)
        script = folder / 'steps.tsv'
        script.write_text(''.join(f'{f}\tclick-if\t{l}\n' for f in (30, 40, 50, 60) for l in ('More', 'MORE', 'OK', 'Play Mission', 'Lets do this!', 'Fight On')), encoding='utf-8')
        args = [str(EXE[which])] + (['--run', str(ROOT / 'assets/game-data')] if which == 'cp' else ['--handle', 'Youpson'])
        args += ['--mission', mission, '--window', '--mute-audio', *(['--test-ally-ai'] if which == 'dn' else ['--test-ally-ai', 'normal']), '--frames', frames, '--fixed-frame-ms', '25', '--fixed-unix-seconds', '1798700000',
                 '--set', 'SCREENW=1024;SCREENH=768;WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;currentLanguage=english', '--ui-script', str(script)]
        env = dict(os.environ, NETSTORM_USER_DATA=str(folder / 'user'), NETSTORM_EXP_TRACE=str(trace))
        running.append((which, subprocess.Popen(args, cwd=EXE[which].parent, env=env, stdout=open(folder / 'console.txt', 'wb'), stderr=subprocess.STDOUT)))
    for which, process in running: print(mission, which, '종료 코드', process.wait(560), flush=True)
    for which in ('dn', 'cp'):
        for line in (out / mission / which / 'trace.tsv').read_text(encoding='utf-8', errors='replace').split('\n'):
            cell = line.split('\t')
            if cell[0] == 'SND' and len(cell) >= 9: total[which][cell[2].lower()].append([int(value) for value in cell[3:9]] + [mission])


def shape(rows):
    """한 소리의 횟수와 인자 범위를 짧은 글로 만든다."""
    span = lambda index: f'{min(r[index] for r in rows)}~{max(r[index] for r in rows)}'
    return f'{len(rows)}회 첫칸{sorted({r[0] for r in rows})} 음량{span(1)} 좌우{span(2)} 결과{sorted({r[4] for r in rows})}'


both = sorted(set(total['dn']) & set(total['cp']))
print('양쪽에 나온 소리', len(both))
for name in both:
    a, b = total['dn'][name], total['cp'][name]
    print(('다름 ' if {r[0] for r in a} != {r[0] for r in b} or not 1 / 3 < len(a) / len(b) < 3 else '     ') + f'{name:32} DN {shape(a)} | cpppj {shape(b)}')
for which, other in (('dn', 'cp'), ('cp', 'dn')):
    print(which, '에만:', ', '.join(f'{n}({len(total[which][n])}, {total[which][n][0][-1]})' for n in sorted(set(total[which]) - set(total[other]))))
