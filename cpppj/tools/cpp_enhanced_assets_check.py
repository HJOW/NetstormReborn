# -*- coding: utf-8 -*-
"""「향상된 에셋 사용」을 켜도 게임의 논리 화면이 그대로인지, 두 배 그림이 dotnetpj와 같은지 실제 창으로 확인한다(CP-ENH-2·3).

사용(저장소 루트): python -X utf8 cpppj/tools/cpp_enhanced_assets_check.py [--only thewarbegins,demo:hotspot] [--dn <검사용 DN 실행본>] [--out extracted/cp-enh] [--jobs 2]
  경로마다 같은 고정 시각으로 끔·켬을 한 번씩 돌려 정한 프레임의 논리 화면을 화소 단위로 견준다. 켠 실행은 2560×1440 출력이 논리 화면의 단순 확대와 다른지도 본다.
  --old로 변경 전 실행본을 주면 끔 쪽에 그것을 써서 변경 전과 견준다.
  --dn을 주면 dotnetpj도 켠 채 돌려 논리 화면과 두 배 그림(2560×1440 출력)을 견준다. 그 실행본은 snapshot마다 두 배 합성 결과를
  <그림>.2x(RGBA)로 함께 쓰도록 고친 검사용이어야 한다. 실제 창이 뜬다. 2026-12-30 CP1594에서 추가했다.
"""
import argparse, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

# 저장소 루트 경로이다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'dotnetpj/tools'))
from l2_compare import DEMOS, MISSIONS, entry_args  # 34경로와 두 판본의 진입 인자는 L2 도구와 같다.
from l4a_mission_batch import entry_steps

# 검사할 cpppj 실행 파일 경로이며 EXP_CPP_EXE 환경 변수로 바꿀 수 있다.
CPP = Path(os.environ.get('EXP_CPP_EXE', ROOT / 'cpppj/build/bin/Release/Netstorm.exe'))
# cpppj에 넘기는 게임 자료 폴더이며 EXP_CPP_GAME 환경 변수로 바꿀 수 있다.
GAME = Path(os.environ.get('EXP_CPP_GAME', ROOT / 'assets/game-data'))
FRAMES = (60, 240)  # 진입 직후와 전투가 움직이기 시작한 뒤다.
OPTIONS = 'SCREENW=2560;SCREENH=1440;WelcomeGiven=1;autoDemo=0;tellTips=0;currentLanguage=english'


def run(engine, exe, mission, demo, enhanced, folder):
    """한 경로를 한 상태로 실행하고 (종료 코드, 합성 시간 줄)을 돌려준다. 화면은 folder에 남는다."""
    folder.mkdir(parents=True, exist_ok=True)
    text = entry_steps('cpp' if engine == 'cp' else 'dn', FRAMES, demo, mission).replace('{OUT}', folder.as_posix())
    if engine == 'cp': text = ''.join(line + '\n' + (line.replace('\tsnapshot\t', '\tsnapshot-output\t').replace('.bmp', '-out.bmp') + '\n' if '\tsnapshot\t' in line else '') for line in text.splitlines())
    (folder / 'steps.tsv').write_text(text, encoding='utf-8')
    args = [str(exe)] + (['--run', str(GAME)] if engine == 'cp' else []) + entry_args('cpp' if engine == 'cp' else 'dn', mission, demo)
    args += ['--window', '--mute-audio', '--frames', str(max(FRAMES) + 10), '--fixed-frame-ms', '25', '--fixed-unix-seconds', '1760000000',
             '--set', f'{OPTIONS};enhancedAssets={int(enhanced)}', '--ui-script', str(folder / 'steps.tsv'), '--ui-report', str(folder / 'report.tsv')]
    env = dict(os.environ, NETSTORM_USER_DATA=str(folder / 'user'), NETSTORM_DATA=str(GAME))
    with open(folder / 'console.txt', 'wb') as log: code = subprocess.run(args, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT, timeout=600).returncode
    found = re.search(r'향상된 에셋 합성 .*', (folder / 'console.txt').read_text(encoding='utf-8', errors='replace'))
    return code, found.group(0) if found else ''


def pixels(path):
    """BMP를 RGB 배열로 읽는다. 없으면 None이다."""
    return np.asarray(Image.open(path).convert('RGB')) if path.exists() else None


def differ(a, b):
    """두 그림의 다른 화소 수다. 없거나 크기가 다르면 -1이다."""
    return -1 if a is None or b is None or a.shape != b.shape else int((a != b).any(axis=2).sum())


def check(route, args):
    """한 경로의 결과를 (이름, 통과, 설명)으로 돌려준다."""
    mission, demo = route; name = ('demo:' if demo else '') + mission; base = (ROOT / args.out / name.replace(':', '-')).resolve()
    results = {key: run('cp', args.old if key == 'off' and args.old else CPP, mission, demo, key == 'on', base / key) for key in ('off', 'on')}
    if args.dn: results['dn'] = run('dn', args.dn, mission, demo, True, base / 'dn')
    notes = []; matched = 0; good = all(code == 0 for code, _ in results.values())
    # 두 캡처 프레임마다 끔·켬 화면의 차이와 두 배 그림의 변화를 검사한다.
    for frame in FRAMES:
        off, on, out = (pixels(base / place) for place in (f'off/f{frame}.bmp', f'on/f{frame}.bmp', f'on/f{frame}-out.bmp'))
        count = differ(off, on); good &= count == 0; notes.append(f'f{frame} 끔/켬 {count}')
        doubled = on is not None and out is not None and out.shape == (on.shape[0] * 2, on.shape[1] * 2, 3)
        changed = differ(out, on.repeat(2, 0).repeat(2, 1)) if doubled else -1; good &= changed > 0; notes.append(f'두 배로 바뀐 화소 {changed}')
        if args.dn:
            twin = pixels(base / f'dn/f{frame}.bmp'); logical = differ(on, twin); raw = base / f'dn/f{frame}.bmp.2x'
            other = np.frombuffer(raw.read_bytes(), np.uint8).reshape(out.shape[0], out.shape[1], 4)[..., :3] if doubled and raw.exists() and raw.stat().st_size == out.shape[0] * out.shape[1] * 4 else None
            # 두 판본의 논리 화면이 이미 다르면(시계 표시, 움직이는 그림의 단계) 그 칸과 둘레 4칸은 두 배 그림의 비교에서 뺀다.
            # 논리 차이가 시계 표시 정도(300화소 미만)인 프레임으로 판정한다. 그런 프레임이 하나도 없으면 장면이 달라 견줄 수 없다고 보고 실패로 알린다.
            near = np.asarray(Image.fromarray((on != twin).any(axis=2)).convert('L').filter(ImageFilter.MaxFilter(9))).repeat(2, 0).repeat(2, 1) > 0 if logical >= 0 else None
            large = -1 if other is None or near is None else int(((out != other).any(axis=2) & ~near).sum()); close = 0 <= logical < 300; good &= logical >= 0 and (not close or large == 0); matched += close and large == 0; notes.append(f'DN 논리 {logical} 두 배 {large}')
            if large > 0: Image.fromarray(np.hstack([out, other, np.where((out != other).any(axis=2)[..., None], (255, 0, 0), out // 3).astype(np.uint8)])).save(base / f'diff{frame}.png')
    if args.dn: good &= matched > 0; notes.append(f'DN과 두 배 그림이 같은 프레임 {matched}/{len(FRAMES)}')
    return name, good, ', '.join(notes) + f' | 종료 {[code for code, _ in results.values()]} | {results["on"][1]}'


def main():
    """경로마다 확인하고 하나라도 다르면 1로 끝낸다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--only', default='', help='쉼표로 구분한 미션 키(데모는 demo:키)')
    parser.add_argument('--out', default='extracted/cp-enh', help='산출물 폴더(저장소 상대, 비어 있어야 한다)')
    parser.add_argument('--dn', help='두 배 합성 결과를 함께 쓰는 검사용 dotnetpj 실행본')
    parser.add_argument('--old', help='끔 쪽에 쓸 이전 cpppj 실행본(변경 전과 견줄 때)')
    parser.add_argument('--frames', default='', help='견줄 프레임(쉼표로 구분, 기본 60,240)')
    parser.add_argument('--jobs', type=int, default=2, help='동시에 돌릴 경로 수. 한꺼번에 많이 시작하면 색 캐시 파일을 열지 못해 게임이 끝날 수 있다')
    args = parser.parse_args()
    args.dn, args.old = (str((ROOT / path).resolve()) if path else None for path in (args.dn, args.old))  # 상대 경로는 저장소 기준이다.
    if (ROOT / args.out).exists(): parser.error(f'산출물 폴더가 이미 있다: {args.out}')
    routes = [(m, False) for m in MISSIONS] + [(m, True) for m in DEMOS]
    if args.frames: global FRAMES; FRAMES = tuple(int(frame) for frame in args.frames.split(','))
    if args.only: wanted = set(args.only.split(',')); routes = [r for r in routes if ('demo:' if r[1] else '') + r[0] in wanted]
    with ThreadPoolExecutor(args.jobs) as pool: rows = list(pool.map(lambda route: check(route, args), routes))
    # 경로별 확인 결과를 돌며 통과·실패, 경로 이름, 비고를 한 줄씩 출력한다.
    for name, good, note in rows: print('통과' if good else '실패', name, note)
    print(f'{sum(row[1] for row in rows)}/{len(rows)} 통과'); return 0 if rows and all(row[1] for row in rows) else 1


if __name__ == '__main__': sys.exit(main())
