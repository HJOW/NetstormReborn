# -*- coding: utf-8 -*-
"""두 cpppj 실행 파일의 AI 진행을 같은 미션·시드·프레임에서 비교한다. 기본은 플레이어가 아무것도 하지 않고 적·동맹 AI만 움직인다.

사용: python -X utf8 tools/cpp_ai_progress_compare.py <기준 exe> <새 exe> <새 결과 폴더> [--missions 목록] [--frames 12000] [--enemy-policy improved|legacy] [--enemy-ai hard]
  legacy면 상태 덤프가 한 글자도 다르지 않아야 한다(기존 AI 불변). improved면 소유자별 건물·채집 유닛·다리·사제 수를 나란히 적는다.
  정해진 프레임에서 멈추므로 승패까지 가는 시험이 아니다. 게임 창이 뜨는 작업이라 AGENTS.md의 실행 확인 규칙을 따른다. 사용자 저장은 결과 폴더로 격리된다.
  2026-12-29 CP1592(CP-AISAFE-2·3)에서 추가했다.
"""
import argparse, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from cpp_ai_policy_compare import ROOT, load_types, read_dump

# 비교표에 적는 종류다(표적 분류 이름).
KINDS = ('temple', 'workshop', 'gun', 'supply', 'carrier', 'priest', 'bridge')


def run(exe, mission, out, args):
    """한 미션을 정해진 프레임까지 돌리고 결과 폴더를 돌려준다."""
    command = [sys.executable, '-X', 'utf8', str(ROOT / 'tools/cpp_campaign_autoplay.py'), '--mission', mission, '--exe', str(exe), '--out', str(out), '--frames', str(args.frames), '--dump-every', str(args.dump_every),
               '--ally-ai', args.ally_ai, *(['--ally-policy', args.enemy_policy] if args.ally_ai != 'none' else []), '--enemy-ai', args.enemy_ai, '--enemy-policy', args.enemy_policy, '--unix-seconds', str(args.seed), '--no-follow']
    log = subprocess.run(command, cwd=ROOT, capture_output=True, text=True, encoding='utf-8', errors='replace'); (out / 'run.log').write_text(log.stdout + log.stderr, encoding='utf-8'); return out


def dumps(out):
    """프레임 순서의 상태 덤프 파일이다."""
    return sorted(out.glob('dump-*.tsv'))


def stable(path):
    """실행마다 값이 바뀌는 칸(sp 행의 넷째 칸, 같은 실행 파일끼리도 다르다)을 뺀 덤프 본문이다."""
    return [row[:3] + row[4:] if row[0] == 'sp' else row for row in (line.split('\t') for line in path.read_text(encoding='ascii', errors='replace').splitlines())]


# 인수를 받아 두 실행 파일의 AI 진행을 미션별로 비교하는 진입점이다.
def main():
    parser = argparse.ArgumentParser(); parser.add_argument('base'); parser.add_argument('new'); parser.add_argument('out')
    parser.add_argument('--missions', default='TheWarBegins,MasterOfWhirligigs,SaveTheIsland,FragileFortune,ThunderingPower'); parser.add_argument('--frames', type=int, default=12000); parser.add_argument('--dump-every', type=int, default=2000)
    parser.add_argument('--enemy-policy', default='improved', choices=['improved', 'legacy']); parser.add_argument('--enemy-ai', default='hard'); parser.add_argument('--ally-ai', default='none', help='아군 AI 난이도. 기본은 아군 AI 없음이며, 자동 플레이는 사용자가 허락한 미션에만 쓴다'); parser.add_argument('--seed', type=int, default=946684800); parser.add_argument('--workers', type=int, default=3)
    args = parser.parse_args(); args.base, args.new = (str(Path(value).resolve()) for value in (args.base, args.new)); out = Path(args.out).resolve(); out.mkdir(parents=True); missions = args.missions.split(','); kinds = load_types(args.new, str(ROOT / 'assets/game-data')); different = 0
    # 미션마다 두 실행 파일을 같은 조건으로 돌린다.
    with ThreadPoolExecutor(args.workers) as pool: results = {(mission, side): pool.submit(lambda m=mission, s=side, e=exe: (lambda folder: (folder.mkdir(parents=True), run(e, m, folder, args))[1])(out / m / s)) for mission in missions for side, exe in (('base', args.base), ('new', args.new))}
    # 미션마다 두 실행의 상태 덤프를 견줘 같은 덤프 수를 출력한다.
    for mission in missions:
        left, right = (dumps(results[(mission, side)].result()) for side in ('base', 'new')); print(f'## {mission} 덤프 {len(left)}/{len(right)}')
        if not left or len(left) != len(right): different += 1; print('덤프 수가 다르거나 없음'); continue
        same = sum(stable(a) == stable(b) for a, b in zip(left, right)); print(f'같은 덤프 {same}/{len(left)}'); different += same != len(left)
        if args.enemy_policy == 'improved':
            # 덤프마다 AI가 있는 소유자의 개수를 기준 → 새 판으로 적는다.
            for before, after in zip(left, right):
                first, second = read_dump(before, kinds), read_dump(after, kinds)
                # 소유자별 객체 종류 수와 SP가 앞뒤 덤프에서 어떻게 변했는지 출력한다.
                for owner in sorted(second['plans']): print(f"  {second['frame']:>6} 소유자 {owner} " + ' '.join(f"{kind} {first['counts'].get(owner, {}).get(kind, 0)}→{second['counts'].get(owner, {}).get(kind, 0)}" for kind in KINDS) + f" SP {first['sp'].get(owner)}→{second['sp'].get(owner)}")
    sys.exit(1 if args.enemy_policy == 'legacy' and different else 0)


if __name__ == '__main__': main()
