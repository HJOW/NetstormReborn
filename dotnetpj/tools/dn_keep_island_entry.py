# -*- coding: utf-8 -*-
"""21차 캠페인의 여섯 스테이지에 들어가 시작 자금·간헐천 거리·첫 적의 이동을 확인한다. 승리나 패배까지 가지 않는다.

사용: python -X utf8 dotnetpj/tools/dn_keep_island_entry.py <새 결과 폴더> [korean|english]. 실행 파일은 EXP_DN_EXE로 고른다.
  실제 창을 띄우며 사용자 폴더는 결과 폴더로 격리한다. 고정 시각 25ms로 돌리고 MCP 입력만 쓴다. 기대 값은 assets/keep-your-island/stages.json에서 읽는다.
  2026-12-29 DN 2.504(DN-KYIS-07)에서 추가했다.
"""
import json, math, sys
from pathlib import Path
from exp_mcp import Game
from dn_ally_ai_run import answer

STAGES = json.loads((Path(__file__).resolve().parents[2] / 'assets/keep-your-island/stages.json').read_text(encoding='utf-8'))  # 세 판본이 함께 쓰는 자료다.


def run(stage, out, language):
    """스테이지 하나에 들어가 문제 목록을 돌려준다."""
    problems = []
    with Game('dn', Path(out) / stage['id'], mission=stage['id'], lang=language, extra=('--fixed-frame-ms', '25')) as game:
        game.wait(200); answer(game, 60); view = json.loads(game.call('netstorm_view', limit=1000)); game.shot('start')
        geysers = json.loads(game.call('netstorm_view', type='geyser', limit=100))['objects']; right, bottom = stage['temple']
        near = min(math.hypot(item['cellX'] - 1 - right + 3.5, item['cellY'] - 1 - bottom + 3.5) for item in geysers)
        if view['stormPower'] != STAGES['rules']['startMoney']: problems.append(f"시작 자금 {view['stormPower']}")
        if len(geysers) != len(stage['geysers']) or near < 48: problems.append(f'간헐천 {len(geysers)}개, 가장 가까운 거리 {near:.0f}')
        # 처음부터 올려 두는 워크샾의 저장 레벨이다. 0이 화면의 레벨 I이다. 2026-12-29 DN 2.507(DN-KYIS-09)에서 추가했다.
        shops = {item['type']: game.state()[1][item['sid']][11] >> 5 for item in view['objects'] if item['type'] in stage['workshops'] and item['relation'] == 'self'}
        if shops != {name: STAGES['rules']['workshopLevels'].get(name, 1) - 1 for name in stage['workshops']}: problems.append(f'워크샾 레벨 {shops}')
        # 첫 카운트다운 180초(7,200프레임)를 기다린 뒤 첫 적이 가려진 구역을 벗어날 때까지 본다.
        game.wait(7300); seen = []
        # 적이 가려진 구역 밖으로 나올 때까지 100프레임씩 지켜본다.
        for _ in range(20):
            game.wait(100); seen = [item for item in json.loads(game.call('netstorm_view', relation='enemy', limit=1000))['objects'] if item.get('mobile')]
            if any(item['cellY'] > stage['hiddenRows'] + 2 for item in seen): break
        else: problems.append('첫 적이 보이는 곳까지 나오지 않음')
        game.shot('enemy'); print(stage['id'], 'SP', view['stormPower'], '간헐천', len(geysers), f'최소 {near:.0f}칸', '적', [(item['type'], round(item['cellX']), round(item['cellY'])) for item in seen][:3], problems, flush=True)
    return problems + ([f'종료 코드 {game.exit}'] if game.exit else [])


if __name__ == '__main__':
    # 모든 스테이지를 점검해 문제 목록을 모으고 결과를 종료 코드로 알린다.
    failed = [problem for stage in STAGES['stages'] for problem in run(stage, sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else 'korean')]
    print('문제', failed); sys.exit(bool(failed))
