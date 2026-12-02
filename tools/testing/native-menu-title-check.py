"""CPP/DN의 스플래시 클릭, 실제 메뉴 RGB, Options 복귀를 검사한다.

저장소 루트에서 python -X utf8 tools/testing/native-menu-title-check.py 로 실행한다.
Release 빌드와 Pillow가 필요하다. --color-cache로 기존 !color.dat 파일을 재사용할 수 있다.
실제 창을 띄우므로 AGENTS.md의 실행 확인/호스트 예외를 먼저 적용한다.
"""
import argparse
import json
import os
from pathlib import Path
import shutil
import time

from PIL import Image
from native_menu_start import run_menu

# 검사 대상은 저장소의 빌드이며 원본 게임과 일반 사용자 저장소를 열지 않는다.
ROOT = Path(__file__).resolve().parents[2]


def main():
    """각 판본을 새 사용자 경로에서 실행하고 마스터 RGB와 실제 캡처를 대조한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--project', choices=['cpp', 'dotnet', 'both'], default='both')
    parser.add_argument('--color-cache', type=Path)
    args = parser.parse_args()
    output = ROOT / 'extracted' / 'menu-title-native' / str(time.time_ns())  # 재실행 간 상태를 공유하지 않는다.
    master = Image.open(ROOT / 'assets/enhanced/titleMenu-1278.png').convert('RGB')  # 제품 디코더와 독립된 기대 색이다.
    results = []  # 종료 코드와 클릭/픽셀 관측이다.
    # 한 번에 하나의 창만 실행하여 실제 입력 대상이 섞이지 않게 한다.
    for project in (['cpp', 'dotnet'] if args.project == 'both' else [args.project]):
        folder = output / project  # 이번 검사만의 로그/화면/사용자 자료다.
        folder.mkdir(parents=True)
        steps = folder / 'steps.tsv'  # 메뉴 프레임에 도달한 뒤의 정상 입력이다.
        steps.write_text(f'5\tsnapshot\t{folder / "ready.bmp"}\n40\tsnapshot\t{folder / "menu.bmp"}\n45\tclick\tOptions\n50\tsnapshot\t{folder / "popup.bmp"}\n55\tesc\t\n60\tsnapshot\t{folder / "restored.bmp"}\n', encoding='utf-8')
        if args.color_cache:
            (folder / 'user/Cache').mkdir(parents=True)
            shutil.copyfile(args.color_cache, folder / 'user/Cache/!color.dat')
        command = ([str(ROOT / 'cpppj/build/bin/Release/Netstorm.exe'), '--run', str(ROOT / 'assets/game-data')]
                   if project == 'cpp' else [str(ROOT / 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe')])  # 실제 제품 진입점이다.
        command += ['--window', '--mute-audio', '--frames', '65', '--fixed-frame-ms', '25', '--set',
                    'SCREENW=1280;SCREENH=960;WelcomeGiven=1;autoDemo=0;tellTips=0;language=1', '--ui-script', str(steps)]
        with (folder / 'run.log').open('w', encoding='utf-8') as log:
            result = run_menu(command, cwd=ROOT, env={**os.environ, 'NETSTORM_USER_DATA': str(folder / 'user'),
                              'NETSTORM_DATA': str(ROOT / 'assets/game-data')}, log=log,
                              ready_file=folder / 'ready.bmp', physical_click=project == 'dotnet', timeout=120)
        # 첫 메뉴 도달과 팝업 닫기 뒤에도 같은 RGB가 남는지 실제 BMP를 검사한다.
        for shot in ['ready', 'menu', 'restored']:
            actual = Image.open(folder / f'{shot}.bmp').convert('RGB')  # 최종 표시 경로가 기록한 색이다.
            assert actual.size == (1280, 960), (project, shot, actual.size)
            differences = sum(actual.getpixel((x + 1, y)) != master.getpixel((x, y)) for y in range(150) for x in range(1278))  # UI 밖 191700픽셀이다.
            assert differences == 0, (project, shot, differences)
        result.update(project=project, compared=575100, differences=0, output=str(folder))
        results.append(result)
        print(json.dumps(result, ensure_ascii=False), flush=True)
    (output / 'report.json').write_text(json.dumps(results, ensure_ascii=False, indent=2), encoding='utf-8')


if __name__ == '__main__':
    main()
