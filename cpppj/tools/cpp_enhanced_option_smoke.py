# -*- coding: utf-8 -*-
"""「향상된 에셋 사용」 옵션을 실제 창에서 누르며 확인한다(CP-ENH-3).

사용(저장소 루트): python -X utf8 cpppj/tools/cpp_enhanced_option_smoke.py [--exe <실행본>] [--game <게임 자료>] [--out extracted/cp-enh-option]
  메인 메뉴와 미션 중 Options에서 켜고 끄기, 바로 적용, 저장과 재실행, 손상·없는 묶음, Reset All을 차례로 본다.
  1920×1080 출력에서 켜기 전·뒤의 실제 출력을 견준다. 사용자 폴더는 결과 폴더 안을 쓴다. 실제 창이 뜬다. 2026-12-30 CP1594에서 추가했다.
"""
import argparse, os, re, shutil, subprocess, sys
from pathlib import Path
import numpy as np
from PIL import Image

# 저장소 루트 경로이다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
sys.path.insert(0, str(ROOT / 'dotnetpj/tools'))
from l4a_mission_batch import entry_steps  # 시작 대화를 닫는 진입 대본은 L2 도구와 같다.
from nscfg import decode_file  # options.cfg의 난독화를 푼다.

# 옵션 화면에서 누르고 표시 여부를 확인하는 향상된 에셋 옵션 행의 글자다.
ROW = 'Use Enhanced Assets'
# 시험용 사용자 폴더의 options.cfg에 써 넣는 기본 설정 문자열이다. 화소까지 견주므로 여러 화면을 모으는 기본값 FSR 3.1 대신 FSR 1.0을 고른다(2027-01-01 CP1608).
BASE = 'SCREENW=1920;SCREENH=1080;autoDemo=0;tellTips=0;intro=1;WelcomeGiven=1;currentLanguage=english;upscaler=fsr1'


def play(args, name, steps, user, frames, extra=(), pack=None):
    """대본 하나를 실행하고 결과 폴더와 콘솔 글을 돌려준다. 종료 코드가 0이 아니면 멈춘다."""
    folder = args.out / name; folder.mkdir()
    (folder / 'steps.tsv').write_text(''.join(f'{f}\t{op}\t{arg.replace("{OUT}", folder.as_posix())}\n' for f, op, arg in steps), encoding='utf-8')
    env = dict(os.environ, NETSTORM_USER_DATA=str(user))
    if pack: env['NETSTORM_ENHANCED_DIR'] = str(pack)
    command = [str(args.exe), '--run', str(args.game), '--window', '--mute-audio', '--frames', str(frames), '--fixed-frame-ms', '25', '--fixed-unix-seconds', '1760000000',
               '--set', BASE, *extra, '--ui-script', str(folder / 'steps.tsv'), '--ui-report', str(folder / 'report.tsv')]
    with open(folder / 'console.txt', 'wb') as log: code = subprocess.run(command, cwd=ROOT, env=env, stdout=log, stderr=subprocess.STDOUT, timeout=300).returncode
    text = (folder / 'console.txt').read_text(encoding='utf-8', errors='replace')
    if code: raise SystemExit(f'{name}: 종료 코드 {code}\n{text[-800:]}')
    return folder, text


# 저장 폴더의 화면 캡처 BMP를 읽어 차이를 비교할 수 있는 정수 RGB 배열로 돌려준다.
def shot(folder, name): return np.asarray(Image.open(folder / f'{name}.bmp').convert('RGB')).astype(int)


def saved(user):
    """options.cfg에 저장된 값이다. 키가 없으면 None이다."""
    path = user / 'Saves/options.cfg'
    found = re.search(r'enhancedAssets\s*=\s*"?(\d)', decode_file(path)) if path.exists() else None
    return found and found.group(1)


def main():
    """단계마다 기대한 상태를 확인하고 하나라도 다르면 멈춘다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--exe', type=Path, default=ROOT / 'cpppj/build/bin/Release/Netstorm.exe'); parser.add_argument('--game', type=Path, default=ROOT / 'assets/game-data')
    parser.add_argument('--out', type=Path, default=ROOT / 'extracted/cp-enh-option'); args = parser.parse_args()
    args.exe, args.game, args.out = args.exe.resolve(), args.game.resolve(), args.out.resolve(); args.out.mkdir(parents=True); user = args.out / 'user'; user.mkdir()
    out = lambda name: ('snapshot-output', '{OUT}/' + name + '.bmp')

    # 1. 메인 메뉴에서 켠다. 같은 화면이 바로 선명해지고 저장된다.
    folder, text = play(args, 'menu', [(30, *out('off')), (34, 'click', 'Options'), (44, 'report', 'options'), (46, *out('list')), (48, 'click', ROW), (70, *out('on')),
                                       (72, 'click', 'Options'), (82, 'report', 'again'), (84, 'click', ROW), (106, *out('off2')), (108, 'click', 'Options'), (118, 'click', ROW)], user, 140)
    changed = (shot(folder, 'off') != shot(folder, 'on')).any(axis=2).mean(); assert changed > 0.2, f'메뉴 출력이 바뀌지 않음 {changed}'
    assert (shot(folder, 'off') == shot(folder, 'off2')).all(), '다시 껐을 때 처음과 다름'
    assert ROW in (folder / 'report.tsv').read_text(encoding='utf-8'), '옵션 행 없음'; assert saved(user) == '1', saved(user)
    print(f'메인 메뉴: 켜면 {changed:.0%}의 화소가 바뀌고, 끄면 처음과 같고, 저장값 1')

    # 2. 다시 실행하면 켜진 채 시작한다. 미션 중 Options에서도 끄고 켤 수 있다.
    folder2, text = play(args, 'restart', [(30, *out('on'))], user, 40)
    assert (shot(folder, 'on') == shot(folder2, 'on')).all(), '재실행 화면이 켠 화면과 다름'; assert '향상된 에셋 합성' in text
    print('재실행: 켜진 채 시작,', re.search('향상된 에셋 합성.*', text).group(0))
    entry = [tuple(line.split('\t')) for line in entry_steps('cpp', (), False, 'thewarbegins').splitlines()]  # 시작 대화를 닫는 공통 앞부분이다.
    mission, text = play(args, 'mission', [(int(f), op, arg) for f, op, arg in entry] + [(100, *out('on')), (104, 'esc', ''), (112, 'click', 'Options'), (122, 'report', 'options'), (124, *out('options')), (126, 'click', ROW),
                                           (150, 'esc', ''), (170, 'esc', ''), (190, *out('off')), (194, 'esc', ''), (202, 'click', 'Options'), (212, 'click', ROW), (240, *out('on2'))], user, 250, ['--mission', 'thewarbegins'])
    assert ROW in (mission / 'report.tsv').read_text(encoding='utf-8'), '미션 옵션 행 없음'
    # 섬 아래쪽 절벽은 움직이지 않으므로 그림이 켬·끔에 따라서만 바뀐다.
    place = (slice(590, 635), slice(975, 1045)); on, off, again = (shot(mission, name)[place] for name in ('on', 'off', 'on2'))
    assert (on == again).all() and (on != off).any(axis=2).mean() > 0.3, '미션 중 전환이 그림에 반영되지 않음'; print('미션 중 Options: 끄면 원본 그림, 다시 켜면 처음과 같은 두 배 그림')
    assert saved(user) == '1', f'미션에서 껐다 켠 뒤 저장값 {saved(user)}'

    # 3. 손상된 묶음은 원본 그림으로 계속하고 이유를 남긴다. 묶음이 없으면 행이 나오지 않는다.
    broken = args.out / 'broken-pack'; shutil.copytree(args.game.parent / 'enhanced/pack-2x', broken)
    data = bytearray((broken / 'shapes.nsep').read_bytes()); data[-2] ^= 1; (broken / 'shapes.nsep').write_bytes(data)
    options = [(30, *out('off')), (34, 'click', 'Options'), (44, 'report', 'options')]
    # 손상된 묶음과 묶음 없음 두 경우를 실행해 원본 그림이 나오고 옵션 행이 숨는지 확인한다.
    for name, pack in (('broken', broken), ('missing', args.out / 'no-pack')):
        folder3, text = play(args, name, options, user, 50, pack=pack)
        assert (shot(folder, 'off') == shot(folder3, 'off')).all(), f'{name}: 원본 그림과 다름'; assert ROW not in (folder3 / 'report.tsv').read_text(encoding='utf-8'), f'{name}: 옵션 행이 보임'
    logs = '\n'.join(path.read_text(encoding='utf-8', errors='replace') for path in user.rglob('*.log'))
    assert '묶음 파일 손상: shapes.nsep' in logs and '묶음 없음' in logs, logs[-600:]
    print('손상·없음: 원본 그림, 행 숨김, 이유 기록')

    # 4. Reset All 뒤에는 꺼진 채 시작한다.
    assert saved(user) == '1'; play(args, 'reset', [(30, 'click', 'Options'), (40, 'click', 'Reset All'), (52, 'report', 'confirm'), (54, *out('confirm')), (56, 'click', 'Reset All')], user, 400)
    folder4, text = play(args, 'after-reset', [(30, *out('off'))], user, 40)
    assert (shot(folder, 'off') == shot(folder4, 'off')).all() and saved(user) in (None, '0') and '향상된 에셋 합성' not in text, saved(user)
    print('Reset All: 꺼짐으로 돌아감'); print('통과')


if __name__ == '__main__': main()
