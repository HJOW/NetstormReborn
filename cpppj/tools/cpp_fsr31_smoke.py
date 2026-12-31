# -*- coding: utf-8 -*-
"""「업스케일링 방법」(FSR 3.1 / FSR 1.0)을 실제 창에서 누르며 확인한다(CP-FSR31-3~5).

사용(저장소 루트): python -X utf8 cpppj/tools/cpp_fsr31_smoke.py [--exe <실행본>] [--game <게임 자료>] [--out extracted/cp-fsr31] [--time]
  메인 메뉴와 미션 중 Options의 전환, 바로 적용, 저장과 재실행, 세 출력 크기, 함께 쓸 수 없는 옵션, DLL이 없을 때, Reset All을 본다.
  --time을 주면 확인 대신 세 크기에서 두 방법의 화면당 시간을 잰다. 사용자 폴더는 결과 폴더 안을 쓴다. 실제 창이 뜬다. 2026-12-31 CP1607에서 추가했고 2027-01-01 CP1608에서 기본값을 FSR 3.1로 바꿨다.
"""
import argparse, os, re, shutil, subprocess, sys, time
from pathlib import Path
import numpy as np
from PIL import Image

# 저장소 루트 경로다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
sys.path.insert(0, str(ROOT / 'dotnetpj/tools'))
from l4a_mission_batch import entry_steps  # 시작 대화를 닫는 진입 대본은 L2 도구와 같다.
from nscfg import decode_file  # options.cfg의 난독화를 푼다.

# 옵션 행과 두 선택지의 글자다.
ROW, NEW, OLD = 'Upscaling Method', 'FSR 3.1', 'FSR 1.0'
# 실행 파일 옆에 두는 AMD DLL의 이름이다.
DLL = 'amd_fidelityfx_dx12.dll'
# 출력 크기만 바꿔 쓰는 공통 설정이다.
BASE = 'SCREENW={};SCREENH={};autoDemo=0;tellTips=0;intro=1;WelcomeGiven=1;currentLanguage=english'


def play(args, name, steps, user, frames, extra=(), size=(1920, 1080), settings='', exe=None):
    """대본 하나를 실행하고 결과 폴더, 콘솔 글, 걸린 초를 돌려준다. 종료 코드가 0이 아니면 멈춘다."""
    folder = args.out / name; folder.mkdir()
    (folder / 'steps.tsv').write_text(''.join(f'{f}\t{op}\t{arg.replace("{OUT}", folder.as_posix())}\n' for f, op, arg in steps), encoding='utf-8')
    env = dict(os.environ, NETSTORM_USER_DATA=str(user), NETSTORM_GFX_DIAG='1')
    command = [str(exe or args.exe), '--run', str(args.game), '--window', '--mute-audio', '--frames', str(frames), '--fixed-frame-ms', '25', '--fixed-unix-seconds', '1760000000',
               '--set', BASE.format(*size) + settings, *extra, '--ui-script', str(folder / 'steps.tsv'), '--ui-report', str(folder / 'report.tsv')]
    started = time.perf_counter()
    with open(folder / 'console.txt', 'wb') as log: code = subprocess.run(command, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT, timeout=300).returncode
    seconds = time.perf_counter() - started; text = (folder / 'console.txt').read_text(encoding='utf-8', errors='replace')
    if code: raise SystemExit(f'{name}: 종료 코드 {code}\n{text[-800:]}')
    assert 'FSR 3.1 오류' not in text and 'FSR 3.1 경고' not in text, text[-800:]
    return folder, text, seconds


# 저장 폴더의 화면 BMP를 차이를 셀 수 있는 정수 RGB 배열로 읽는다.
def shot(folder, name): return np.asarray(Image.open(folder / f'{name}.bmp').convert('RGB')).astype(int)


# 화면 하나를 파일로 남기는 대본 단계다.
def out(name): return ('snapshot-output', '{OUT}/' + name + '.bmp')


def states(folder):
    """보고마다 (FSR 3.1을 쓸 차례인지, 실제로 썼는지, 쓸 수 없는 이유)를 돌려준다."""
    result, label = {}, None
    # 보고의 머리 줄로 이름을 잡고 그 안의 upscaler 줄만 읽는다.
    for line in (folder / 'report.tsv').read_text(encoding='utf-8', errors='replace').splitlines():
        cells = line.split('\t')
        if cells[0] == 'frame' and len(cells) > 2: label = cells[2]
        elif cells[0] == 'upscaler': result[label] = tuple(cells[1:4])
    return result


def saved(user):
    """options.cfg에 저장된 방법이다. 키가 없으면 None이다."""
    path = user / 'Saves/options.cfg'
    found = re.search(r'upscaler\s*=\s*"?(\w+)', decode_file(path)) if path.exists() else None
    return found and found.group(1)


def entry():
    """미션의 시작 대화를 닫는 공통 앞부분이다."""
    return [(int(f), op, arg) for f, op, arg in (line.split('\t') for line in entry_steps('cpp', (), False, 'thewarbegins').splitlines())]


def measure(args):
    """세 출력 크기에서 두 방법의 화면당 시간을 잰다. 시작 비용을 빼려고 짧은 실행과 긴 실행의 차이를 쓴다."""
    # 크기마다 두 방법을 번갈아 재어 다른 작업의 영향을 고르게 나눈다.
    for size in ((1920, 1080), (2560, 1440), (3840, 2160)):
        row = []
        for method in ('fsr1', 'fsr31'):  # 같은 미션을 같은 화면 수만큼 돌린다.
            runs = []
            for frames in (150, 450):  # 앞 150화면에는 적재와 진입이 들어 있다.
                user = args.out / f'user-{size[0]}-{method}-{frames}'; user.mkdir()
                runs.append(play(args, f'{size[0]}-{method}-{frames}', entry(), user, frames, ['--mission', 'thewarbegins', '--test-autoplay'], size, f';upscaler={method}'))
            row.append((runs[1][2] - runs[0][2]) * 1000 / 300); text = runs[1][1]
        print(f'{size[0]}x{size[1]}: FSR 1.0 {row[0]:.1f}ms, FSR 3.1 {row[1]:.1f}ms,', re.search('FSR 3.1 입력.*', text).group(0), flush=True)


def main():
    """단계마다 기대한 상태를 확인하고 하나라도 다르면 멈춘다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--exe', type=Path, default=ROOT / 'cpppj/build/bin/Release/Netstorm.exe'); parser.add_argument('--game', type=Path, default=ROOT / 'assets/game-data')
    parser.add_argument('--out', type=Path, default=ROOT / 'extracted/cp-fsr31'); parser.add_argument('--time', action='store_true'); args = parser.parse_args()
    args.exe, args.game, args.out = args.exe.resolve(), args.game.resolve(), args.out.resolve(); args.out.mkdir(parents=True)
    if args.time: return measure(args)
    user = args.out / 'user'; user.mkdir()

    # 0. 저장한 적이 없으면 FSR 3.1로 그리고, 기본값을 쓴 것만으로는 설정 파일에 적지 않는다.
    first = args.out / 'user-default'; first.mkdir(); folder, text, _ = play(args, 'default', [(90, *out('new')), (91, 'report', 'state')], first, 100)
    assert states(folder)['state'] == ('1', '1', '') and saved(first) is None, (states(folder), saved(first)); default = shot(folder, 'new'); print('첫 실행: 기본 FSR 3.1, 저장값 없음')

    # 1. FSR 1.0을 저장해 둔 사용자는 그대로다. 메인 메뉴에서 3.1을 고르면 바로 바뀌고, 멈춘 화면은 떨리지 않고, 되돌리면 처음과 같다.
    choose = lambda frame, name: [(frame, 'click', 'Options'), (frame + 10, 'click', ROW), (frame + 20, 'click', name)]
    folder, text, _ = play(args, 'menu', [(30, *out('old')), (31, 'report', 'old'), (34, 'click', 'Options'), (44, 'report', 'options'), (46, 'click', ROW), (56, 'report', 'rows'), (57, *out('rows')), (60, 'click', NEW),
                                          (120, *out('new')), (121, 'report', 'new'), (135, *out('still')), *choose(140, OLD), (190, *out('old2')), (191, 'report', 'old2'), *choose(194, NEW)], user, 230, settings=';upscaler=fsr1')
    seen = states(folder); assert seen['old'][:2] == seen['old2'][:2] == ('0', '0') and seen['new'] == ('1', '1', ''), seen
    report = (folder / 'report.tsv').read_text(encoding='utf-8'); assert all(word in report for word in (ROW, NEW, OLD)), '옵션 행 없음'
    old, new = shot(folder, 'old'), shot(folder, 'new'); difference = np.abs(old - new); assert 0.5 < difference.mean() < 12, difference.mean()
    assert (new == shot(folder, 'still')).all(), '멈춘 화면이 계속 바뀜'; assert (old == shot(folder, 'old2')).all(), '되돌린 화면이 처음과 다름'; assert saved(user) == 'fsr31', saved(user)
    assert np.abs(default - new).mean() < 1.2, '기본 화면이 고른 화면과 다름'
    print(f'메인 메뉴: 저장한 FSR 1.0 유지, 바꾸면 바로 적용(평균 차이 {difference.mean():.1f}/255), 멈춘 화면 고정, 되돌리면 처음과 같음, 저장값 fsr31')

    # 2. 다시 실행해도 유지된다. 미션 중 Options에서도 바꿀 수 있다.
    folder, text, _ = play(args, 'restart', [(90, *out('new')), (91, 'report', 'new')], user, 100); assert states(folder)['new'] == ('1', '1', '') and np.abs(shot(folder, 'new') - new).mean() < 1.2
    print('재실행: FSR 3.1 유지,', re.search('FSR 3.1 입력.*', text).group(0))
    folder, text, _ = play(args, 'mission', entry() + [(100, *out('new')), (101, 'report', 'new'), (104, 'esc', ''), (112, 'click', 'Options'), (122, 'click', ROW), (132, 'click', OLD), (150, 'esc', ''), (170, 'esc', ''), (190, *out('old')), (191, 'report', 'old')],
                           user, 200, ['--mission', 'thewarbegins'])
    seen = states(folder); assert seen['new'] == ('1', '1', '') and seen['old'][:2] == ('0', '0') and saved(user) == 'fsr1', (seen, saved(user)); print('미션 중 Options: FSR 1.0으로 바로 바뀌고 저장됨')

    # 3. 세 출력 크기와 AA, 화면이 움직이는 전투에서 이어진다.
    for size in ((1920, 1080), (2560, 1440), (3840, 2160), (2560, 2048)):  # 마지막은 5:4 화면비다.
        folder, text, _ = play(args, f'size-{size[0]}-{size[1]}', entry() + [(260, *out('new')), (261, 'report', 'new')], args.out / 'user-size', 270, ['--mission', 'thewarbegins', '--test-autoplay'], size, ';upscaler=fsr31;antiAliasing=' + ('1' if size[0] == 1920 else '0'))
        assert states(folder)['new'] == ('1', '1', '') and shot(folder, 'new').shape == (size[1], size[0], 3), states(folder); print(f'{size[0]}x{size[1]}: FSR 3.1로 표시')

    # 4. 확대가 없거나 이전 화면과 맞춰 볼 수 없는 옵션에서는 FSR 1.0으로 그리고 선택은 남긴다.
    for name, size, settings in (('native', (1280, 720), ''), ('frame', (1920, 1080), ';frameQuality=1'), ('enhanced', (1920, 1080), ';enhancedAssets=1')):
        user2 = args.out / f'user-{name}'; user2.mkdir(); folder, text, _ = play(args, name, [(40, 'report', 'state')], user2, 50, (), size, settings + ';upscaler=fsr31')
        assert states(folder)['state'][:2] == ('0', '0'), (name, states(folder))
    print('1280×720, 출력 프레임 향상, 향상된 에셋 사용: FSR 3.1을 쓰지 않음')

    # 5. DLL이 없으면 행이 숨고 저장값이 FSR 1.0으로 바뀐다.
    bare = args.out / 'no-dll'; bare.mkdir(); shutil.copy2(args.exe, bare)
    for path in args.exe.parent.glob('*.dll'):  # 게임이 쓰는 다른 DLL은 그대로 둔다.
        if path.name.lower() != DLL: shutil.copy2(path, bare)
    user4 = args.out / 'user-bare-default'; user4.mkdir(); folder, text, _ = play(args, 'missing-default', [(30, *out('old')), (31, 'report', 'state')], user4, 50, exe=bare / args.exe.name)
    assert states(folder)['state'][:2] == ('0', '0') and saved(user4) is None and (shot(folder, 'old') == old).all(), (states(folder), saved(user4)); print('DLL 없음, 저장값 없음: FSR 1.0으로 표시하고 적지 않음')
    folder, text, _ = play(args, 'dll-back', [(90, 'report', 'state')], user4, 100); assert states(folder)['state'] == ('1', '1', ''), states(folder); print('DLL이 돌아오면: 기본 FSR 3.1')
    user3 = args.out / 'user-bare'; user3.mkdir()
    folder, text, _ = play(args, 'missing', [(30, *out('old')), (34, 'click', 'Options'), (44, 'report', 'options')], user3, 50, settings=';upscaler=fsr31', exe=bare / args.exe.name)
    assert ROW not in (folder / 'report.tsv').read_text(encoding='utf-8') and saved(user3) == 'fsr1' and (shot(folder, 'old') == old).all(), saved(user3); print('DLL 없음: 행 숨김, FSR 1.0으로 표시하고 저장')

    # 6. Reset All 뒤에는 기본값으로 돌아간다.
    play(args, 'choose', choose(30, OLD), user, 70); assert saved(user) == 'fsr1', saved(user)
    play(args, 'reset', [(30, 'click', 'Options'), (40, 'click', 'Reset All'), (56, 'click', 'Reset All')], user, 400)
    folder, text, _ = play(args, 'after-reset', [(40, 'report', 'state')], user, 50); assert states(folder)['state'] == ('1', '1', '') and saved(user) is None, (states(folder), saved(user)); print('Reset All: 기본 FSR 3.1로 돌아감'); print('통과')


if __name__ == '__main__': main()
