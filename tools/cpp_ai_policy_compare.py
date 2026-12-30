#!/usr/bin/env python3
"""cpppj 20차 개선 AI(CP-AI20): 기존(legacy)과 개선(improved) 전략을 같은 초기 조건으로 반복 비교한다.

`tools/cpp_campaign_autoplay.py`(테스트 전용 자동 플레이)를 미션 × 가상 시각(난수 시드) × 아군 전략 판본마다 한 번씩 실행하고,
각 실행의 승패·첫 유효 공격 시점·다리/사격 시설 수·적 핵심 표적 잔존·SP·개선 전략 관측 횟수를 한 표로 모은다.
승리한 실행만 고르지 않고 상한 도달(미결)과 패배도 모두 표에 남긴다.

사용법(저장소 최상위에서):
    python -X utf8 tools/cpp_ai_policy_compare.py --missions TheWarBegins,SaveTheIsland --seeds 946684800,946684801 --frames 48000 --out extracted/cp-ai20/compare1
    python -X utf8 tools/cpp_ai_policy_compare.py --collect extracted/cp-ai20/compare1     # 이미 끝난 실행 폴더에서 표만 다시 만든다

- 게임 창이 뜨는 작업이다. AGENTS.md의 실행 확인 규칙을 따른다(예외 호스트가 아니면 실행 전에 사용자 확인).
- 사용자 저장은 실행 도구가 출력 폴더의 user-data로 격리한다. 출력 폴더(extracted/)는 커밋하지 않는다.
- 적 AI 전략은 --enemy-policy로 고정할 수 있다. 비우면 난이도 규칙(어려움/아주 어려움만 개선)이다.
(2026-12-24 신규)
"""
import argparse
import json
import struct
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

# 저장소 최상위 경로다.
ROOT = Path(__file__).resolve().parents[1]
# 표적 분류에 쓰는 TYPE flags2 비트다(cpppj o/AiImprovedStrategy.cpp의 ClassifyAiTarget과 같은 규칙).
IGNORED = 0x2 | 0x4 | 0x100 | 0x400 | 0x1000 | 0x2000 | 0x8000 | 0x80000 | 0x100000 | 0x400000 | 0x1000000 | 0x2000000 | 0x10000000 | 0x40000000
# 비교할 전략 판본 이름이다.
POLICIES = ('legacy', 'improved')


def classify(flags2):
    """TYPE flags2에서 표적 종류 이름을 돌려준다. 공격 계획의 표적이 아니면 다리만 따로 구별하고 나머지는 None이다."""
    if flags2 & 0x4:
        return 'bridge'
    if flags2 & IGNORED:
        return None
    # 사제는 걷는 유닛 비트도 가지므로 먼저 검사한다.
    for bit, name in ((0x200000, 'priest'), (0x200, 'temple'), (0x4000, 'workshop'), (0x80000000, 'altar'), (0x30000, 'carrier'), (0x800, 'supply'), (0x4000000, 'blocker'), (0x28000000, 'gun'), (0x40000, 'generic')):
        if flags2 & bit:
            return name
    return None


def load_types(exe, game):
    """`Netstorm.exe --dump-types`로 TYPE 번호별 종류 이름을 읽는다(게임 창을 띄우지 않는 목록 출력이다)."""
    output = subprocess.run([exe, '--dump-types', game], cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace').stdout
    kinds = {}
    # 각 행은 번호·이름·해시·flags1·flags2·...의 탭 구분이다.
    for line in output.splitlines():
        row = line.split('\t')
        if len(row) >= 5 and row[0].isdigit():
            kinds[int(row[0])] = classify(int(row[4], 16))
    return kinds


def read_dump(path, kinds):
    """session-dump 한 파일에서 소유자별 종류 개수·체력 합·SP·개선 전략 관측을 읽는다."""
    frame, counts, health, sp, plans = None, {}, {}, {}, {}
    # 탭 구분 행을 첫 열 이름으로 나눠 필요한 행만 해석한다.
    for line in path.read_text(encoding='ascii', errors='replace').splitlines():
        row = line.split('\t')
        if row[0] == 'frame' and len(row) >= 2:
            frame = int(row[1])
        elif row[0] == 'object' and len(row) >= 9:
            # 지도 위에 실제로 놓인(free·dead·void·contained가 아닌) 객체만 센다.
            if int(row[3]) & 0x0f:
                continue
            kind = kinds.get(int(row[2]))
            if kind is None:
                continue
            owner = int(row[4])
            counts.setdefault(owner, {}).setdefault(kind, 0)
            counts[owner][kind] += 1
            if kind != 'bridge':
                health[owner] = health.get(owner, 0) + struct.unpack('<i', struct.pack('<I', int(row[8]) & 0xFFFFFFFF))[0]
        elif row[0] == 'sp' and len(row) >= 12 and row[1] == '1':
            # 값 칸은 소유자 0~8의 float 비트다.
            for owner, value in enumerate(row[3:12]):
                sp[owner] = round(struct.unpack('<f', struct.pack('<I', int(value) & 0xFFFFFFFF))[0])
        elif row[0] == 'aiplan' and len(row) == 22:
            names = ('foothold', 'target', 'x', 'y', 'score', 'rescue', 'evaluations', 'selections', 'reached', 'failed', 'losses', 'bridge_ticks', 'adjusted', 'covered', 'vetoed_repeats', 'deployments', 'targets', 'holds')
            plan = {'policy': row[2], 'reason': row[3]}
            plan.update(zip(names, map(int, row[4:22])))
            plans[int(row[1])] = plan
    return {'frame': frame, 'counts': counts, 'health': health, 'sp': sp, 'plans': plans}


def measure(out_dir, kinds):
    """실행 폴더 하나의 summary.json과 덤프들에서 비교 지표를 만든다. 실행이 없으면 None이다."""
    summary_path = out_dir / 'summary.json'
    if not summary_path.exists():
        return None
    summary = json.loads(summary_path.read_text(encoding='utf-8'))
    dumps = [read_dump(path, kinds) for path in sorted(out_dir.glob('dump-*.tsv'))]
    dumps = [item for item in dumps if item['frame'] is not None]
    if not dumps:
        return {'outcome': summary.get('outcome'), 'outcome_frame': summary.get('outcome_frame'), 'exit_code': summary.get('exit_code'), 'dumps': 0}
    last = dumps[-1]
    plans = last['plans']
    # 로컬 소유자는 테스트 아군 AI가 붙은 Player 1이다(캠페인 1-1~1-5와 스커미시 공통). 다른 소유자는 동맹 AI일 수도 있으므로 표에는 소유자 번호를 그대로 적는다.
    local = 1
    first_attack = None
    previous = None
    # 덤프를 시간 순서로 보며 적(로컬 외 소유자)의 체력 합이 처음 줄어든 프레임을 찾는다.
    for item in dumps:
        hostile = sum(value for owner, value in item['health'].items() if owner not in (0, local))
        if previous is not None and hostile < previous and first_attack is None:
            first_attack = item['frame']
        previous = hostile

    def peak(kind):
        """로컬 소유자의 해당 종류 개수의 최댓값이다."""
        return max((item['counts'].get(local, {}).get(kind, 0) for item in dumps), default=0)

    def final(owner, kind):
        """마지막 덤프에서 owner의 해당 종류 개수다."""
        return last['counts'].get(owner, {}).get(kind, 0)

    others = sorted(owner for owner in last['counts'] if owner not in (0, local))
    result = {
        'outcome': summary.get('outcome'), 'outcome_frame': summary.get('outcome_frame'), 'exit_code': summary.get('exit_code'),
        'ai_diagnostics': summary.get('ai_diagnostics'), 'error_logs': len(summary.get('logs', [])), 'dumps': len(dumps), 'last_frame': last['frame'],
        'first_attack_frame': first_attack, 'bridges_peak': peak('bridge'), 'guns_peak': peak('gun'), 'guns_final': final(local, 'gun'), 'supply_peak': peak('supply'),
        'local_sp_final': last['sp'].get(local), 'other_core_final': {owner: {kind: final(owner, kind) for kind in ('temple', 'workshop', 'priest', 'gun')} for owner in others},
        'other_health_first': {owner: dumps[0]['health'].get(owner, 0) for owner in others}, 'other_health_final': {owner: last['health'].get(owner, 0) for owner in others},
        'local_plan': plans.get(local), 'policies': {owner: plan['policy'] for owner, plan in sorted(plans.items())},
    }
    return result


def run_one(mission, seed, policy, args, out_root):
    """실행 하나를 자동 플레이 도구로 돌린다. 이미 summary.json이 있으면 다시 실행하지 않는다."""
    out_dir = out_root / f'{mission}-s{seed}-{policy}'
    if (out_dir / 'summary.json').exists():
        return out_dir, 0
    command = [sys.executable, '-X', 'utf8', str(ROOT / 'tools/cpp_campaign_autoplay.py'), '--frames', str(args.frames), '--dump-every', str(args.dump_every),
               '--ally-ai', args.ally_ai, '--enemy-ai', args.enemy_ai, '--ally-policy', policy, '--unix-seconds', str(seed), '--timeout', str(args.timeout), '--out', str(out_dir), '--exe', args.exe, '--no-follow']
    command += ['--skirmish', '--skirmish-ai-count', str(args.skirmish_ai_count)] if mission == 'skirmish' else ['--mission', mission]
    if args.enemy_policy:
        command += ['--enemy-policy', args.enemy_policy]
    if args.start_sp is not None:
        command += ['--start-sp', str(args.start_sp)]
    if args.enemy_start_sp is not None:
        command += ['--enemy-start-sp', str(args.enemy_start_sp)]
    out_root.mkdir(parents=True, exist_ok=True)
    with (out_root / f'{out_dir.name}.runner.txt').open('w', encoding='utf-8') as log:
        completed = subprocess.run(command, cwd=ROOT, stdout=log, stderr=subprocess.STDOUT)
    return out_dir, completed.returncode


def write_table(out_root, rows):
    """모은 지표를 compare.json과 사람이 읽는 compare.md로 쓴다."""
    (out_root / 'compare.json').write_text(json.dumps(rows, ensure_ascii=False, indent=2), encoding='utf-8')
    lines = ['| 미션 | 시드 | 아군 전략 | 결과 | 확정 프레임 | 첫 유효 공격 | 다리 최대 | 사격 시설 최대/끝 | 공급 최대 | 끝 SP | 적 체력 처음→끝 | 적 핵심(신전/워크샾/사제) 끝 | 개선 관측(선택/도달/실패/손실/감점/반복거부) | 종료 | AI 진단 |',
             '| --- | --- | --- | --- | ---: | ---: | ---: | --- | ---: | ---: | --- | --- | --- | ---: | ---: |']
    # 실행 순서(미션→시드→판본)대로 한 줄씩 쓴다.
    for row in rows:
        metrics = row.get('metrics') or {}
        plan = metrics.get('local_plan') or {}
        health = ' / '.join(f"{owner}:{metrics['other_health_first'][owner]}→{metrics['other_health_final'][owner]}" for owner in sorted(metrics.get('other_health_final', {}), key=int))
        core = ' / '.join(f"{owner}:{value['temple']}/{value['workshop']}/{value['priest']}" for owner, value in sorted(metrics.get('other_core_final', {}).items(), key=lambda item: int(item[0])))
        observed = f"{plan.get('selections')}/{plan.get('reached')}/{plan.get('failed')}/{plan.get('losses')}/{plan.get('covered')}/{plan.get('vetoed_repeats')}" if plan else '-'
        lines.append(f"| {row['mission']} | {row['seed']} | {row['policy']} | {metrics.get('outcome')} | {metrics.get('outcome_frame')} | {metrics.get('first_attack_frame')} | {metrics.get('bridges_peak')} | "
                     f"{metrics.get('guns_peak')}/{metrics.get('guns_final')} | {metrics.get('supply_peak')} | {metrics.get('local_sp_final')} | {health} | {core} | {observed} | {metrics.get('exit_code')} | {metrics.get('ai_diagnostics')} |")
    (out_root / 'compare.md').write_text('\n'.join(lines) + '\n', encoding='utf-8')
    return lines


def main():
    """명령줄을 해석해 비교 실행을 돌리고 표를 출력한다."""
    parser = argparse.ArgumentParser(description='cpppj 20차 개선 AI: 기존/개선 전략 반복 비교')
    parser.add_argument('--missions', default='TheWarBegins,MasterOfWhirligigs,SaveTheIsland,FragileFortune,ThunderingPower', help="미션 키 쉼표 목록. 'skirmish'를 넣으면 스커미시를 실행한다")
    parser.add_argument('--seeds', default='946684800', help='가상 유닉스 초(난수 시드) 쉼표 목록')
    parser.add_argument('--frames', type=int, default=48000, help='실행당 총 프레임 (고정 25ms 기준 게임 시간 1200초)')
    parser.add_argument('--dump-every', type=int, default=2000, help='덤프 주기 (프레임)')
    parser.add_argument('--ally-ai', default='hard', help='아군 AI 난이도')
    parser.add_argument('--enemy-ai', default='easy', help='적 AI 난이도')
    parser.add_argument('--enemy-policy', default='', choices=['', 'legacy', 'improved'], help='적 AI 전략 판본 고정 (비우면 난이도 규칙)')
    parser.add_argument('--start-sp', type=int, default=None, help='로컬 시작 SP (기본: 미션 값). 보조 조건이므로 주 비교에는 쓰지 않는다')
    parser.add_argument('--enemy-start-sp', type=int, default=None, help='적 시작 SP (기본: 미션 값)')
    parser.add_argument('--skirmish-ai-count', type=int, default=1, help="'skirmish' 실행의 AI 수")
    parser.add_argument('--workers', type=int, default=3, help='동시에 실행할 게임 수')
    parser.add_argument('--timeout', type=int, default=2400, help='실행당 제한 시간 (초)')
    parser.add_argument('--exe', default=str(ROOT / 'cpppj/build/bin/Release/Netstorm.exe'), help='Netstorm.exe 경로')
    parser.add_argument('--game', default=str(ROOT / 'assets/game-data'), help='게임 자료 폴더')
    parser.add_argument('--out', default='', help='출력 폴더 (기본: extracted/cp-ai20/compare-<시각>)')
    parser.add_argument('--collect', default='', help='이미 끝난 출력 폴더에서 표만 다시 만든다')
    args = parser.parse_args()

    out_root = Path(args.collect or args.out or (ROOT / 'extracted/cp-ai20' / f'compare-{time.strftime("%Y%m%d%H%M%S")}'))
    kinds = load_types(args.exe, args.game)
    missions = [item.strip() for item in args.missions.split(',') if item.strip()]
    seeds = [int(item) for item in args.seeds.split(',') if item.strip()]
    jobs = [(mission, seed, policy) for mission in missions for seed in seeds for policy in POLICIES]
    if args.collect:
        # 폴더 이름(<미션>-s<시드>-<판본>)에서 실행 목록을 되살린다.
        jobs = []
        # 출력 폴더 이름에서 미션, 시드, 판본을 읽어 실행 목록을 만든다.
        for path in sorted(out_root.iterdir()):
            parts = path.name.rsplit('-', 2)
            if path.is_dir() and len(parts) == 3 and parts[1].startswith('s') and parts[2] in POLICIES:
                jobs.append((parts[0], int(parts[1][1:]), parts[2]))
    else:
        with ThreadPoolExecutor(max_workers=max(1, args.workers)) as pool:
            futures = {pool.submit(run_one, mission, seed, policy, args, out_root): (mission, seed, policy) for mission, seed, policy in jobs}
            # 끝나는 대로 진행 상황을 한 줄씩 알린다.
            for done, future in enumerate(as_completed(futures), 1):
                mission, seed, policy = futures[future]
                print(f'[{done}/{len(jobs)}] {mission} seed={seed} {policy}: runner exit {future.result()[1]}', flush=True)
    rows = []
    # 실행 목록 순서대로 지표를 모은다. 실행이 없거나 실패한 항목도 빈 지표로 남긴다.
    for mission, seed, policy in jobs:
        rows.append({'mission': mission, 'seed': seed, 'policy': policy, 'metrics': measure(out_root / f'{mission}-s{seed}-{policy}', kinds)})
    print('\n'.join(write_table(out_root, rows)))
    print(f'출력 폴더: {out_root}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
