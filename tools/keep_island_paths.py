# -*- coding: utf-8 -*-
"""21차 캠페인 "Twisted Tide"의 적 이동 경로를 실제 다리 조각을 이어 붙인 모양으로 만든다.

사용: python -X utf8 tools/keep_island_paths.py          → 만든 경로를 글자 그림으로만 보여 준다.
      python -X utf8 tools/keep_island_paths.py --write  → assets/keep-your-island 의 stages.json 과 endless.json 의 paths 와 stubs 를 바꾼다. 그 뒤 keep_island_check.py 로 검사한다.
큰 줄기(GUIDES)를 짧게 어긋난 걸음으로 잇고, 원본 조각 표의 T·십자 조각처럼 길 옆에 남는 곁가지(stubs)를 붙인다. 곁가지는 모양일 뿐 적은 지나지 않는다.
같은 씨앗이면 결과가 같다. (2026-12-29 CM-KYIS-12 사용자 요청으로 추가)
"""
import json
import random
import re
import sys
from pathlib import Path

DATA = Path(__file__).resolve().parents[1] / "assets/keep-your-island/stages.json"  # 바꿀 자료이다.
ENDLESS = DATA.with_name("endless.json")  # 무한 모드 스테이지의 자료이다. (2027-01-01 CM-KYIS-19)
END_CLEAR = 12  # 경로 끝에서 이만큼은 곁가지를 두지 않는다. 섬과 신전 앞이다.


def cells_of(points):
    """꼭짓점 사이의 모든 칸을 차례로 편다."""
    cells = [tuple(points[0])]
    # 이웃한 꼭짓점 쌍을 차례로 잇는다.
    for (x, y), (to_x, to_y) in zip(points, points[1:]):
        step = ((to_x > x) - (to_x < x), (to_y > y) - (to_y < y))
        # 목표 꼭짓점에 닿을 때까지 한 칸씩 움직여 칸을 더한다.
        while (x, y) != (to_x, to_y):
            x, y = x + step[0], y + step[1]
            cells.append((x, y))
    return cells


def around(cell):
    """상하좌우 이웃 네 칸이다."""
    x, y = cell
    return ((x, y - 1), (x + 1, y), (x, y + 1), (x - 1, y))


def wiggle(start, end, rng, amplitude, runs, pad):
    """곧은 구간 하나를 짧은 걸음으로 어긋나게 바꾼 꼭짓점이다. 양 끝 pad 칸은 곧게 두고 끝에서는 원래 줄로 돌아온다."""
    along = 1 if start[0] == end[0] else 0  # 나아가는 축이다(1 이면 세로).
    sign = 1 if end[along] > start[along] else -1
    length, done, offset, points = abs(end[along] - start[along]), 0, 0, [list(start)]

    def point(distance, aside):
        """나아간 거리와 옆으로 어긋난 칸 수를 지도 칸으로 바꾼다."""
        spot = [0, 0]
        spot[along], spot[1 - along] = start[along] + sign * distance, start[1 - along] + aside
        return spot

    done = pad + rng.randint(0, 2)
    # 남은 길이가 충분한 동안 옆으로 한 걸음, 앞으로 짧게 한 번씩 간다.
    while length - done > pad + runs[1]:
        choices = [step for step in (-2, -1, -1, 1, 1, 2) if abs(offset + step) <= amplitude]
        step = rng.choice(choices)
        points += [point(done, offset), point(done, offset + step)]
        offset += step
        done += rng.randint(*runs)
    if offset:
        points += [point(done, offset), point(done, 0)]
    return points + [list(end)]


def simplify(points):
    """같은 점과 한 줄에 놓인 가운데 점을 뺀다."""
    result = []
    # 점을 순서대로 보며 중복 점과 직선 중간 점을 없앤다.
    for spot in points:
        if result and result[-1] == spot:
            continue
        if len(result) > 1 and (result[-2][0] == result[-1][0] == spot[0] or result[-2][1] == result[-1][1] == spot[1]):
            result[-1] = spot
        else:
            result.append(spot)
    return result


def clear(cells, taken):
    """길이 자기 자신에게 붙거나(다른 길로 보인다) 이미 쓴 칸에 닿지 않는지이다."""
    order = {cell: index for index, cell in enumerate(cells)}
    if len(order) != len(cells):
        return False
    # 경로 칸이 막힌 칸이거나 자기 경로의 떨어진 부분에 닿는지 검사한다.
    for cell, index in order.items():
        if cell in taken:
            return False
        if any(near in order and abs(order[near] - index) != 1 for near in around(cell)):
            return False
    return True


def leg_path(guide, rng, style, pad):
    """큰 줄기의 구간을 모두 어긋나게 바꿔 이어 붙인다."""
    points = []
    # 안내선의 구간마다 충분히 길면 구불구불하게 바꿔 잇는다.
    for index, (start, end) in enumerate(zip(guide, guide[1:])):
        long = abs(start[0] - end[0]) + abs(start[1] - end[1])
        points += wiggle(start, end, rng, *style, pad) if long > 2 * pad + style[1][1] else [list(start), list(end)]
    return simplify(points)


def search(make, target, taken, rng, style, pad=3):
    """길이가 target(칸 수 하나 또는 허용하는 범위)에 들고 아무것에도 닿지 않는 길이 나올 때까지 다시 만든다."""
    allowed = range(target, target + 1) if isinstance(target, int) else target
    # 조건에 맞는 경로가 나올 때까지 최대 40만 번 새로 만든다.
    for _ in range(400000):
        points = leg_path(make(rng), rng, style, pad)
        cells = cells_of(points)
        if len(cells) - 1 in allowed and clear(cells, taken):
            return points
    raise SystemExit("조건에 맞는 길을 찾지 못했습니다. GUIDES 의 폭을 조절하세요.")


def halo(cells):
    """칸과 그 이웃이다. 다른 길이 이 안에 들어오면 이어져 보인다."""
    return {near for cell in cells for near in (cell, *around(cell))}


def stubs(paths, solid, rng, spacing):
    """길 옆에 남는 조각의 팔이다. 꺾이는 곳에서 나아가던 쪽으로 더 뻗은 팔을 먼저 고르고, 다른 길이나 팔에는 닿지 않게 한다."""
    road = {cell for path in paths for cell in cells_of(path)}
    chosen, bases = [], []
    spots = []
    # 꼭짓점마다 들어오던 방향으로 계속 뻗는 팔(T 조각)과, 곧은 곳의 옆으로 뻗는 팔(십자 조각의 한쪽)을 후보로 모은다.
    for path in paths:
        cells = cells_of(path)
        # 경로가 꺾이는 곳을 곁가지 후보 자리로 모은다.
        for index in range(4, len(cells) - END_CLEAR):
            back, here, ahead = cells[index - 1], cells[index], cells[index + 1]
            came, goes = (here[0] - back[0], here[1] - back[1]), (ahead[0] - here[0], ahead[1] - here[1])
            if came != goes:
                spots.append((here, came, 3))
            else:
                spots += [(here, (goes[1], goes[0]), 1), (here, (-goes[1], -goes[0]), 1)]
    rng.shuffle(spots)
    spots.sort(key=lambda item: -item[2] + rng.random() * 2.5)
    # 후보 자리를 순서대로 보며 다른 곁가지와 떨어진 곳에 가지를 뻗는다.
    for here, (step_x, step_y), _ in spots:
        if any(abs(here[0] - x) + abs(here[1] - y) < spacing for x, y in bases):
            continue
        arm = [(here[0] + step_x * reach, here[1] + step_y * reach) for reach in range(1, rng.choice((1, 1, 2, 2, 3)) + 1)]
        others = road | set(chosen)
        # 팔의 칸은 비어 있어야 하고, 밑동 말고는 어떤 길에도 닿지 않아야 한다.
        if any(cell in others or cell in solid for cell in arm) or any(near in others and near != here for cell in arm for near in around(cell)):
            continue
        chosen += arm
        bases.append(here)
    return sorted(chosen, key=lambda cell: (cell[1], cell[0]))


def solid_cells(stage):
    """신전·워크샾·간헐천과 그 둘레 한 칸이다. 간헐천 밑의 받침도 같은 자리이다."""
    boxes = [(stage["temple"], 8, 8)] + [(spot, 8, 8) for spot in stage["workshops"].values()] + [(geyser[:2], 3, 5) for geyser in stage["geysers"]]
    return {(column, row) for (x, y), width, height in boxes for column in range(x - width, x + 2) for row in range(y - height, y + 2)}


def build(stage, seed):
    """스테이지 하나의 경로와 곁가지를 만든다. 줄기의 폭은 씨앗에 따라 조금씩 다르다."""
    rng, name = random.Random(seed), stage["id"]
    solid = solid_cells(stage)
    near_temple = halo([(column, row) for column in range(stage["temple"][0] - 8, stage["temple"][0] + 2) for row in range(stage["temple"][1] - 8, stage["temple"][1] + 2)])
    walls = solid - near_temple  # 길의 끝은 신전에 닿아야 하므로 신전 둘레는 막지 않는다.
    if name == "KeepIsland1":  # 어느 정도 구불구불하고 짧다.
        # KeepIsland1의 무작위 폭으로 짧게 굽는 안내선 꼭짓점을 만든다.
        def make(r):
            a, b = r.randint(4, 9), r.randint(3, 7)
            return [(132, 72), (132, 88), (132 + a, 88), (132 + a, 110), (132 - b, 110), (132 - b, 132), (132, 132), (132, 160)]
        paths = [search(make, 128, walls, rng, (4, (2, 4)))]
    elif name == "KeepIsland2":  # 구불구불하다.
        # KeepIsland2의 좌우로 여러 번 굽는 안내선 꼭짓점을 만든다.
        def make(r):
            a, b, c = r.randint(10, 17), r.randint(9, 15), r.randint(10, 17)
            return [(137, 31), (137, 49), (137 + a, 49), (137 + a, 71), (137 - b, 71), (137 - b, 93), (137 + c, 93), (137 + c, 115), (137, 115), (137, 159)]
        paths = [search(make, 256, walls, rng, (4, (2, 4)))]
    elif name == "KeepIsland3":  # 적당히 굽는다.
        # KeepIsland3의 크게 적당히 굽는 안내선 꼭짓점을 만든다.
        def make(r):
            a, b = r.randint(34, 46), r.randint(38, 52)
            return [(135, 10), (135, 36), (135 + a, 36), (135 + a, 76), (135 - b, 76), (135 - b, 116), (135, 116), (135, 162)]
        paths = [search(make, 384, walls, rng, (3, (3, 6)))]
    elif name == "KeepIsland4":  # 두 갈래가 신전 앞에서 합쳐진다.
        trunk = search(lambda r: [(135, 133), (135, 161)], range(32, 41), walls, rng, (2, (2, 4)), 4)
        joint = 256 - (len(cells_of(trunk)) - 1)
        paths, taken = [], walls | halo(cells_of(trunk)[2:])
        # 왼쪽과 오른쪽 갈래를 차례로 만든다.
        for side in (-1, 1):
            # KeepIsland4의 한쪽 갈래 안내선을 만든다. side는 좌우 방향이다.
            def make(r, side=side):
                d, e = r.randint(2, 9), r.randint(38, 46)
                return [(135 + side * 50, 17), (135 + side * 50, 41), (135 + side * (50 + d), 41), (135 + side * (50 + d), 82), (135 + side * e, 82), (135 + side * e, 133), (135, 133)]
            branch = search(make, joint, taken, rng, (3, (2, 5)), 4)
            taken = taken | halo(cells_of(branch)[:-3])
            paths.append(simplify(branch + trunk))
    elif name == "KeepIsland7":  # 무한 모드이다. 가운데에서 내려온 두 갈래가 크게 벌어졌다가 신전 앞에서 합쳐진다. (2027-01-01 CM-KYIS-19)
        trunk = search(lambda r: [(135, 136), (135, 162)], range(28, 37), walls, rng, (1, (2, 4)), 5)
        joint = 256 - (len(cells_of(trunk)) - 1)
        paths, taken = [], walls | halo(cells_of(trunk)[2:])
        # 왼쪽과 오른쪽 갈래를 차례로 만든다.
        for side in (-1, 1):
            # KeepIsland7의 한쪽 갈래 안내선을 만든다. side는 좌우 방향이다.
            def make(r, side=side):
                near, wide, back = r.randint(12, 16), r.randint(32, 40), r.randint(18, 26)
                return [(135 + side * near, 17), (135 + side * near, 46), (135 + side * wide, 46), (135 + side * wide, 92), (135 + side * back, 92), (135 + side * back, 136), (135, 136)]
            branch = search(make, joint, taken, rng, (3, (2, 5)), 4)
            taken = taken | halo(cells_of(branch)[:-3])
            paths.append(simplify(branch + trunk))
    elif name == "KeepIsland5":  # 거의 일직선이다. 조각을 이은 만큼만 어긋난다.
        # KeepIsland5의 거의 곧게 내려오는 안내선 꼭짓점을 만든다.
        def make(r):
            x, y = r.randint(126, 130), r.randint(86, 104)
            return [(x, 62), (x, y), (135, y), (135, 160)]
        paths = [search(make, 114, walls, rng, (1, (4, 9)))]
    else:  # 네 갈래가 신전 앞에서 합쳐진다.
        lower = search(lambda r: [(135, 138), (135, 162)], range(26, 33), walls, rng, (1, (2, 4)), 5)
        upper = search(lambda r: [(135, 114), (135, 138)], range(26, 33), walls, rng, (1, (2, 4)), 5)
        trunk = simplify(upper + lower)
        taken, routes = walls | halo(cells_of(upper)[2:-3]) | halo(cells_of(lower)[2:]), {}
        # 안쪽과 바깥쪽 네 갈래를 순서대로 만든다.
        for index, side in ((1, -1), (2, 1), (0, -1), (3, 1)):
            if index in (1, 2):
                # 안쪽 갈래의 안내선 꼭짓점을 만든다.
                def make(r, side=side):
                    d, e = r.randint(38, 44), r.randint(24, 32)
                    return [(135 + side * 18, 16), (135 + side * 18, 42), (135 + side * d, 42), (135 + side * d, 82), (135 + side * e, 82), (135 + side * e, 114), (135, 114)]
                tail, joint = trunk, 256 - (len(cells_of(trunk)) - 1)
            else:
                # 바깥쪽 갈래의 안내선 꼭짓점을 만든다.
                def make(r, side=side):
                    d = r.randint(2, 6)
                    return [(135 + side * 56, 18), (135 + side * 56, 52), (135 + side * (56 + d), 52), (135 + side * (56 + d), 138), (135, 138)]
                tail, joint = lower, 256 - (len(cells_of(lower)) - 1)
            branch = search(make, joint, taken, rng, (3, (2, 5) if index in (1, 2) else (3, 6)), 4)
            taken = taken | halo(cells_of(branch)[:-3])
            routes[index] = simplify(branch + tail)
        paths = [routes[index] for index in range(4)]
    return paths, stubs(paths, solid, rng, 7 if name != "KeepIsland3" else 11)


def picture(paths, arms):
    """경로(#)와 곁가지(o)를 두 칸씩 줄여 그린다."""
    road, side = {cell for path in paths for cell in cells_of(path)}, set(arms)
    every = road | side
    left, right, top, bottom = min(x for x, _ in every), max(x for x, _ in every), min(y for _, y in every), max(y for _, y in every)
    return "\n".join("".join("#" if (x, y) in road else "o" if (x, y) in side else " " for x in range(left, right + 1)).rstrip() for y in range(top, bottom + 1))


def main():
    """모든 스테이지를 만들고, --write 이면 자료에 쓴다."""
    # 여섯 스테이지와 무한 모드의 파일을 차례로 처리한다. 씨앗은 스테이지 번호로 정한다.
    for file, first in ((DATA, 1), (ENDLESS, 7)):
        rebuild(file, first)


def rebuild(file, first):
    """자료 파일 하나의 경로를 다시 만든다. first 는 그 파일의 첫 스테이지 번호이다. (2027-01-01 CM-KYIS-19 에서 main 에서 나눔)"""
    text = file.read_bytes().decode("utf-8")
    data = json.loads(text)
    stages = data["stages"] if "stages" in data else [data["stage"]]
    line = lambda cells: "[" + ", ".join(f"[{x}, {y}]" for x, y in cells) + "]"
    # 스테이지마다 고정 시드로 경로를 만들어 길이와 꺾임 수를 출력한다.
    for number, stage in enumerate(stages, first):
        paths, arms = build(stage, 2029 + number)
        print(stage["id"], "길이", [len(cells_of(path)) - 1 for path in paths], "꺾임", [len(path) - 2 for path in paths], "곁가지 칸", len(arms))
        if "--write" not in sys.argv:
            print(picture(paths, arms))
        begin = text.index('"paths"', text.index(f'"id": "{stage["id"]}"'))
        end = text.index('"waves"', begin)
        text = text[:begin] + '"paths": [\n' + ",\n".join("        " + line(path) for path in paths) + '\n      ],\n      "stubs": ' + line(arms) + ",\n      " + text[end:]
    if "--write" in sys.argv:
        json.loads(text)
        file.write_bytes(text.encode("utf-8"))


if __name__ == "__main__":
    main()
