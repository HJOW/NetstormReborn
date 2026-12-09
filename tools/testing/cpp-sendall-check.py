#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""cpppj 영어/한국어 실제 송금 메뉴를 격리 홈에서 검사한다(게임 창 실행)."""
import argparse
import os
from pathlib import Path
import shutil
import sys

# 기존 UI 입력 계획과 읽기 전용 상태 해석기를 함께 사용한다.
ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools'))
from cpp_bridge_ritual_runtime import GAME, execute, save, sha
from cpp_renderer_smoke import snapshots
from cpp_send_money_smoke import plan
from cpp_world_smoke import states
from cpp_production_panel_smoke import repeated

# 한국어 자산의 실제 표시 라벨만 바꾸며 명령 번호와 대상은 그대로 둔다.
KOREAN = {'Play Mission': '미션 시작', 'Players': '플레이어',
          'Send Money': '스톰파워 보내기', 'Yes': '예', 'No': '아니오',
          'Cancel': '취소', 'Game': '게임', 'Leave Mission': '미션 나가기',
          'Main Menu': '메인 메뉴', 'OK': '확인'}
# 정지 중의 원래 3000 SP에서 각 메뉴 입력으로 관측할 독립 잔액이다.
EXPECTED = {'after300': (2700, 300), 'after700': (2000, 1000),
            'after1000': (1000, 2000), 'afterX': (775, 2225),
            'afterCancel': (775, 2225), 'afterTooMuch': (775, 2225),
            'afterZero': (775, 2225), 'afterShort': (775, 2225),
            'afterNo': (775, 2225), 'afterAll': (0, 3000),
            'afterEmpty': (0, 3000)}


def check(folder, language):
    """현재 제품·자산 사본·독립 사용자 홈으로 입력→Tell Yes→잔액을 확인한다."""
    folder.mkdir(parents=True, exist_ok=False)
    data = folder / 'data'
    shutil.copytree(ROOT / 'assets/game-data', data)
    steps = plan(folder)
    if language == 'korean':
        # 명령 기반 메뉴 선택은 번역하지 않고 실제 클릭 라벨만 치환한다.
        steps = [(frame, op, KOREAN.get(arg, arg) if op == 'click' else arg)
                 for frame, op, arg in steps]
    script, report = folder / 'steps.tsv', folder / 'states.tsv'
    script.write_text(''.join(f'{f}\t{op}\t{arg}\n' for f, op, arg in steps),
                      encoding='utf-8', newline='\n')
    command = [str(GAME), '--run', str(data), '--window', '--no-audio',
               '--frames', '670', '--mission', 'thewarbegins', '--set',
               'SCREENW=1024;SCREENH=768;WelcomeGiven=1;autoDemo=0;tellTips=0;'
               'maxFPS=60;sleepPerLoop=8;useProductTimers=0;currentLanguage=' +
               language,
               '--ui-script', str(script), '--ui-report', str(report)]
    before = snapshots(ROOT / 'originals')
    data_before = snapshots(data)
    previous = os.environ.get('NETSTORM_USER_DATA')
    result = {}  # 실패 시에도 프로세스 결과를 남기는 기록이다.
    try:
        os.environ['NETSTORM_USER_DATA'] = str(folder / 'user')
        result = execute(command, folder, GAME, 120)
        assert result['returnCode'] == 0 and not result['timedOut'], result
        observed = states(report)
        buttons = repeated(report, 'raw_html_button')['allNoAsk']
        assert any(int(row[3]) == 0x02000118 and row[4] == '2' for row in buttons), buttons
        transfers = {}  # 실제 분산 SP와 AI 지갑을 별도로 읽는다.
        # 모든 사례에서 정지 시각을 유지해 AI 수입/소비를 송금과 구별한다.
        for label, expected in EXPECTED.items():
            row = observed[label]
            actual = (float(row['raw_sp'][1]), int(row['raw_ai_money'][2]))
            transfers[label] = actual
            assert actual == expected, (language, label, actual, expected)
            assert row['paused'] == ['1'] and row['time'][0] == observed['paused']['time'][0]
        assert observed['main']['phase'] == ['0']
        result.update(language=language, transfers=transfers, inputPlanSha256=sha(script),
                      allConfirmCommand='0x02000118', allConfirmTarget=2,
                      realAiWallet=True, directStateMutation=False)
    finally:
        if previous is None:
            os.environ.pop('NETSTORM_USER_DATA', None)
        else:
            os.environ['NETSTORM_USER_DATA'] = previous
        result.update(originalsUnchanged=snapshots(ROOT / 'originals') == before,
                      dataUnchanged=snapshots(data) == data_before)
        save(folder / 'summary.json', result)
    assert result['originalsUnchanged'] and result['dataUnchanged']
    return result


def main():
    """새 결과 경로만 사용하며 명시 언어의 실제 게임을 순차 실행한다."""
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    parser.add_argument('--language', choices=('english', 'korean'), action='append')
    args = parser.parse_args()
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=False)
    results = []  # 언어마다 별도 프로세스로 확인한 결과다.
    # 앞 게임이 끝난 뒤 다음 언어를 시작한다.
    for language in args.language or ('english', 'korean'):
        results.append(check(output / language, language))
    save(output / 'summary.json', {'binarySha256': sha(GAME), 'results': results})
    print('전체 보내기 실제 메뉴 검사 완료')


if __name__ == '__main__':
    main()
