"""사용자 제작 미션을 dotnetpj 실제 창에서 시작해 대본의 월드 명령이 실행되는지 보는 검사다(2026-12-25 DN 2.462).

사용: python dotnetpj/tools/smoke-user-missions.py --output <새 폴더> [--guide guidehades.overview] [--seconds 25] 미션...
미션마다 새 창과 새 사용자 폴더를 쓴다. 안내를 먼저 열어 미션 변수(sw_var1 등)를 정하고 시작한 뒤,
창을 닫아 가며 정한 시간만큼 진행한다. 결과 폴더에는 화면과 세션 덤프, 요약(summary.txt)을 남긴다. 실제 창이 뜬다.
"""
import argparse, collections, importlib.util, sys, time
from pathlib import Path

# 같은 폴더의 창 조작 도구를 빌린다. 파일 이름에 '-'가 있어 직접 읽는다.
spec = importlib.util.spec_from_file_location("guild_menu", Path(__file__).with_name("smoke-guild-menu.py"))
guild_menu = importlib.util.module_from_spec(spec); spec.loader.exec_module(guild_menu)


def types(path: Path) -> collections.Counter:
    """세션 덤프에서 TYPE별 객체 수를 센다. 덤프가 없으면 빈 값이다."""
    counts = collections.Counter()
    if path.exists():
        # 객체 행은 "slot<탭>번호<탭>50바이트 16진" 형식이며 +10이 타입, +11이 상태다.
        for line in path.read_text(encoding="utf8", errors="replace").splitlines():
            fields = line.split("\t")
            if fields[0] == "slot" and not int(fields[2][22:24], 16) & 3: counts[int(fields[2][20:22], 16)] += 1
    return counts


def run(out: Path, mission: str, guide: str, seconds: int) -> str:
    """미션 하나를 시작해 진행하고 한 줄 요약을 돌려준다."""
    out.mkdir(); dn = guild_menu.Dn(out)
    try:
        time.sleep(8)
        if guide:
            # 실제 순서처럼 사용자 캠페인 목록 → 안내를 연다.
            for page in ("UCampaign", "offical6.overview", guide): dn.send(f"script-command\tTell,{page}", 1)
        dn.send(f"script-command\tMissionBegin,{mission}", 18); dn.shot("briefing"); dn.send("command\t0x020000be", 2); dn.shot("start")
        dn.send(f"session-dump\t{out / 'start.tsv'}", 1)
        # 도중에 열리는 안내 창을 닫으며 진행한다.
        for part in range(max(1, seconds // 5)): time.sleep(4); dn.send("command\t0x020000be", 1)
        dn.shot("end"); dn.send(f"session-dump\t{out / 'end.tsv'}", 1)
        state = "진행"
    except SystemExit as error: state = str(error)
    finally:
        if dn.process.poll() is None: dn.process.kill(); dn.process.wait()
    notes = [line for path in (out / "user").rglob("*.log") for line in path.read_text(encoding="utf8", errors="replace").splitlines() if "대본" in line or "AddRandom" in line or "미연결" in line or "Exception" in line]
    before, after = types(out / "start.tsv"), types(out / "end.tsv")
    return f"{mission}\t{state}\t객체 {sum(before.values())}->{sum(after.values())}\t기록 {len(notes)}\n" + "".join(f"  {count}x {text}\n" for text, count in collections.Counter(line[-160:] for line in notes).most_common(12))


def main():
    """인자를 읽고 미션을 차례로 돌린다."""
    parser = argparse.ArgumentParser(); parser.add_argument("--output", required=True); parser.add_argument("--guide", default="guidehades.overview"); parser.add_argument("--seconds", type=int, default=25); parser.add_argument("missions", nargs="+")
    args = parser.parse_args(); out = Path(args.output).resolve(); out.mkdir(parents=True); sys.stdout.reconfigure(encoding="utf8")
    # 미션마다 결과를 바로 적어 중간에 멈춰도 남게 한다.
    for mission in args.missions:
        text = run(out / mission, mission, args.guide, args.seconds); print(text, flush=True)
        with (out / "summary.txt").open("a", encoding="utf8") as file: file.write(text)


if __name__ == "__main__": main()
