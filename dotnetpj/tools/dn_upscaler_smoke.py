# -*- coding: utf-8 -*-
"""FSR 3.1과 DLSS를 쓸 수 있을 때와 없을 때의 「업스케일링 방법」 저장값을 두 그래픽 모드의 실제 창에서 확인한다(DN-FSR31-6, DN-DLSS-2).

사용(저장소 루트): python -X utf8 dotnetpj/tools/dn_upscaler_smoke.py [--app <실행 폴더>] [--out extracted/dn-upscaler]
  DLL이 있을 때, 없을 때, 망가져 실행 중에 실패할 때, 두 GPU 모드가 모두 실패해 OpenGL로 내려갔을 때를 본다.
  실행 폴더는 하드 링크로 복제하므로 원래 폴더의 DLL은 건드리지 않는다. 사용자 폴더는 결과 폴더 안을 쓴다. 실제 창이 뜬다. 2027-01-01 DN 2.521에서 추가했다.
  DLSS 단계는 이 PC에서 DLSS를 쓸 수 있을 때만 하고, 아니면 게임이 남긴 이유를 적고 건너뛴다. 2027-01-02 DN 2.527에서 추가했다.
"""
import argparse, os, re, shutil, subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image

# 저장소 루트 경로다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
from nscfg import decode_file, encode_text, set_value  # options.cfg의 난독화를 풀고 다시 쓴다.

# 그래픽 모드의 설정 값과 그 모드가 쓰는 AMD DLL이다.
DLLS = {'vulkan': 'amd_fidelityfx_vk.dll', 'directx12': 'amd_fidelityfx_dx12.dll'}
# 두 그래픽 모드가 함께 쓰는 NVIDIA DLL이다.
DLSS = 'nvngx_dlss.dll'
# FSR 3.1로 확대하는 출력 크기를 고른 공통 설정이다.
BASE = 'SCREENW=1920;SCREENH=1080;autoDemo=0;tellTips=0;intro=1;WelcomeGiven=1;currentLanguage=english'
# 1280×720 논리 화면의 영어 옵션 메뉴에서 「Upscaling Method」 글자가 있는 자리(왼쪽, 위, 오른쪽, 아래)다. 첫 실행에서 글자 모양을 뜬다.
ROW = (692, 330, 794, 345)


def saved(user):
    """options.cfg에 저장된 방법이다. 키가 없으면 None이다."""
    path = user / 'Saves/options.cfg'
    found = re.search(r'(?im)^\s*upscaler\s*=\s*"?(\w+)', decode_file(str(path))) if path.exists() else None
    return found and found.group(1)


def letters(folder, box=None):
    """메뉴 화면에서 거의 흰 화소만 참인 배열을 돌려준다."""
    image = Image.open(folder / 'menu.bmp').convert('RGB')
    return (np.asarray(image.crop(box) if box else image) > 230).all(axis=2)


def has_row(folder, shape):
    """옵션 메뉴의 어느 높이에든 같은 글자 모양이 있는지 본다. 행이 숨으면 메뉴의 높이와 자리가 달라진다."""
    screen = letters(folder)[:, ROW[0]:ROW[2]]
    return any((screen[top:top + len(shape)] == shape).all() for top in range(len(screen) - len(shape) + 1))


def choose(user, value, source):
    """게임이 만든 설정을 본떠, 옵션에서 방법을 골라 저장한 사용자 폴더를 만든다. --set은 파일에 적히지 않아 쓰지 않는다."""
    (user / 'Saves').mkdir(parents=True)
    (user / 'Saves/options.cfg').write_bytes(encode_text(set_value(decode_file(str(source / 'Saves/options.cfg')), 'upscaler', value)))


def play(args, name, app, user, api, settings='', extra=None):
    """게임을 90화면 돌리고 (콘솔 글, 옵션 메뉴에 행이 보였는지)를 돌려준다. 종료 코드가 0이 아니면 멈춘다."""
    folder = args.out / name; folder.mkdir()
    (folder / 'steps.tsv').write_text(f'60\tclick\tOptions\n75\tsnapshot\t{folder.as_posix()}/menu.bmp\n', encoding='utf-8')
    command = [str(app / 'Netstorm.exe'), '--window', '--mute-audio', '--frames', '90', '--fixed-frame-ms', '25', '--fixed-unix-seconds', '1760000000',
               '--set', f'{BASE};graphicsApi={api}{settings}', '--ui-script', str(folder / 'steps.tsv')]
    env = dict(os.environ, NETSTORM_USER_DATA=str(user), NETSTORM_GFX_DIAG='1', NETSTORM_DATA=str(args.game), **(extra or {}))
    done = subprocess.run(command, cwd=app, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=120)
    try: text = done.stdout.decode('utf-8')
    except UnicodeDecodeError: text = done.stdout.decode('oem', 'replace')  # Windows 콘솔 코드 페이지로 쓴 경우다.
    (folder / 'console.txt').write_text(text, encoding='utf-8')
    if done.returncode: raise SystemExit(f'{name}: 종료 코드 {done.returncode}\n{text[-800:]}')
    if args.shape is None: args.shape = letters(folder, ROW); assert args.shape.sum() > 100, '메뉴 글자를 찾지 못함'
    return text, has_row(folder, args.shape)


def main():
    """단계마다 기대한 저장값과 메뉴를 확인하고 하나라도 다르면 멈춘다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--app', type=Path, default=ROOT / 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0'); parser.add_argument('--game', type=Path, default=ROOT / 'assets/game-data')
    parser.add_argument('--out', type=Path, default=ROOT / 'extracted/dn-upscaler'); args = parser.parse_args()
    args.app, args.game, args.out = args.app.resolve(), args.game.resolve(), args.out.resolve(); args.out.mkdir(parents=True); args.shape = None
    ignore = lambda folder, names: {'extracted', 'win-x64'} & set(names) if Path(folder) == args.app else set()  # 맨 위에 남은 이전 산출물은 복제하지 않는다. runtimes/win-x64는 필요하다.

    # 결과 폴더 안에 빈 사용자 폴더를 만든다.
    def user(name): path = args.out / f'user-{name}'; path.mkdir(); return path

    # 두 그래픽 모드에서 같은 순서로 본다.
    for api, dll in DLLS.items():
        bare = args.out / f'app-{api}'; shutil.copytree(args.app, bare, copy_function=os.link, ignore=ignore)
        for name in (dll, DLSS): (bare / name).unlink(missing_ok=True)  # 이 모드가 쓰는 DLL만 뺀다.
        keep, never, broken = (user(f'{api}-{kind}') for kind in ('saved', 'never', 'broken'))

        # 1. DLL이 있으면 고른 적 없는 상태도, 저장된 FSR 3.1도 그대로다.
        text, shown = play(args, f'{api}-default', args.app, never, api); assert 'FSR 3.1 사용' in text and shown and saved(never) is None, (saved(never), text[-600:])
        excluded = None if (args.app / DLSS).exists() and 'DLSS 4.5 선택 불가' not in text else next((line for line in text.splitlines() if 'DLSS 4.5 선택 불가' in line), 'DLSS 파일 없음')
        choose(keep, 'fsr31', never); choose(broken, 'fsr31', never); assert saved(keep) == saved(broken) == 'fsr31'
        text, shown = play(args, f'{api}-ready', args.app, keep, api); assert 'FSR 3.1 사용' in text and '업스케일링 방법 변경' not in text and saved(keep) == 'fsr31', (saved(keep), text[-600:])

        # 2. DLL이 없으면 저장된 FSR 3.1만 FSR 1.0으로 바뀐다. 고른 적이 없으면 적지 않고, DLL이 돌아오면 기본값으로 돌아온다.
        text, shown = play(args, f'{api}-missing', bare, keep, api); assert '업스케일링 방법 변경: fsr1' in text and 'FSR 3.1 사용' not in text and not shown and saved(keep) == 'fsr1', (saved(keep), text[-600:])
        text, shown = play(args, f'{api}-missing-again', bare, keep, api); assert '업스케일링 방법 변경' not in text and saved(keep) == 'fsr1', text[-600:]
        text, shown = play(args, f'{api}-back', args.app, keep, api); assert 'FSR 3.1 사용' not in text and shown and saved(keep) == 'fsr1', text[-600:]
        text, shown = play(args, f'{api}-never-missing', bare, never, api); assert '업스케일링 방법 변경' not in text and not shown and saved(never) is None, (saved(never), text[-600:])
        text, shown = play(args, f'{api}-never-back', args.app, never, api); assert 'FSR 3.1 사용' in text and saved(never) is None, text[-600:]

        # 3. DLL이 망가져 첫 확대에서 실패해도 그 실행 안에서 바뀌고 저장된다.
        (bare / dll).write_bytes(b'broken')
        text, shown = play(args, f'{api}-broken', bare, broken, api); assert 'FSR 3.1 대신 FSR 1.0 사용' in text and '업스케일링 방법 변경: fsr1' in text and not shown and saved(broken) == 'fsr1', (saved(broken), text[-600:])
        print(f'{api}: 사용 가능·DLL 없음·DLL 복귀·실행 중 실패 통과', flush=True)

        # 4. DLSS도 같은 규칙을 따른다. 쓸 수 없는 PC에서는 건너뛴다.
        if excluded: print(f'{api}: DLSS 건너뜀 - {excluded}', flush=True); continue
        chosen = user(f'{api}-dlss'); choose(chosen, 'dlss', never); only = args.out / f'app-{api}-dlss'; shutil.copytree(args.app, only, copy_function=os.link, ignore=ignore); (only / dll).unlink()
        text, shown = play(args, f'{api}-dlss', args.app, chosen, api); assert 'DLSS 4.5 사용' in text and 'FSR 3.1 사용' not in text and shown and saved(chosen) == 'dlss', (saved(chosen), text[-600:])
        text, shown = play(args, f'{api}-dlss-only', only, chosen, api); assert 'DLSS 4.5 사용' in text and shown and saved(chosen) == 'dlss', (saved(chosen), text[-600:])  # FSR 3.1만 없어도 DLSS는 된다.
        (only / DLSS).unlink(); (only / DLSS).write_bytes(b'broken')
        text, shown = play(args, f'{api}-dlss-broken', only, chosen, api); assert 'DLSS 4.5 사용' not in text and '업스케일링 방법 변경: fsr1' in text and not shown and saved(chosen) == 'fsr1', (saved(chosen), text[-600:])
        (only / DLSS).unlink(); missing = user(f'{api}-dlss-missing'); choose(missing, 'dlss', never)
        text, shown = play(args, f'{api}-dlss-missing', only, missing, api); assert '업스케일링 방법 변경: fsr1' in text and not shown and saved(missing) == 'fsr1', (saved(missing), text[-600:])
        print(f'{api}: DLSS 사용·FSR 3.1 없이 사용·DLL 망가짐·DLL 없음 통과', flush=True)

    # 5. 두 GPU 모드가 모두 실패해 OpenGL로 내려가도 같다.
    last = user('opengl'); choose(last, 'fsr31', args.out / 'user-vulkan-never'); text, shown = play(args, 'opengl', args.app, last, 'vulkan', extra={'NETSTORM_GFX_FAIL': 'vulkan,directx12'})
    assert '업스케일링 방법 변경: fsr1' in text and saved(last) == 'fsr1', (saved(last), text[-600:]); print('OpenGL 대체: 저장값 변경 통과')

    # 6. 이번 실행에만 덧씌운 값(--set)이어도 변경은 한 번만 한다.
    text, shown = play(args, 'overlay', args.out / 'app-vulkan', user('overlay'), 'vulkan', ';upscaler=fsr31'); count = text.count('업스케일링 방법 변경'); assert count == 1, count; print('--set 덧씌움: 한 번만 변경'); print('통과')


if __name__ == '__main__': main()
