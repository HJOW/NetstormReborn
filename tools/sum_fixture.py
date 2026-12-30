"""fixture 의 절 구성과 열 개수를 요약한다 (작업용 도구)."""
import sys
from collections import Counter
from pathlib import Path

# 저장소 루트 폴더 경로이다.
root = Path(__file__).resolve().parents[1]
# 인자로 받은 fixture 이름마다 요약을 출력한다.
for name in sys.argv[1:]:
    # 이름에 해당하는 x86 fixture TSV 경로이다.
    path = root / "cpppj" / "tests" / "fixtures" / f"{name}-x86.tsv"
    # 시작 섬 후보 (Fort 이름, 영역 번호, 가로, 세로) 목록이다.
    rows = []
    # 주석을 뺀 줄을 탭으로 나눠 행으로 모은다.
    for line in path.read_text(encoding="utf-8").splitlines():
        if line and not line.startswith("#"):
            rows.append(line.split("\t"))
    print(f"===== {name} : {len(rows)} rows =====")
    # 첫 두 열(절, 판본)별 행 수를 센다.
    counter = Counter((r[0], r[1]) for r in rows)
    # 절·판본 조합별 행 수를 출력한다.
    for key, count in sorted(counter.items()):
        print(f"  section={key[0]!r} edition={key[1]!r} rows={count}")
    # 행마다의 열 개수 분포를 센다.
    widths = Counter(len(r) for r in rows)
    print(f"  columns: {dict(widths)}")
    # 절·판본 조합마다 견본 행 하나를 보여 준다.
    for key in sorted(set((r[0], r[1]) for r in rows)):
        # 해당 조합의 첫 행을 견본으로 고른다.
        sample = next(r for r in rows if (r[0], r[1]) == key)
        print(f"  --- sample {key} ---")
        # 견본 행의 열을 번호와 함께 출력한다.
        for i, cell in enumerate(sample):
            # 70자가 넘는 칸은 앞부분과 전체 길이만 보인다.
            text = cell if len(cell) <= 70 else cell[:70] + f"...(len {len(cell)})"
            print(f"    [{i}] {text}")
        break
