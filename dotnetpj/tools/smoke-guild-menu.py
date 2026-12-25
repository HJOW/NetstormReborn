"""단독 서버의 길드 메뉴를 dotnetpj 실제 창에서 누르는 검사다(2026-12-25 DN 2.461).

사용: python dotnetpj/tools/smoke-guild-menu.py --output <새 폴더> [--server node|r]
서버(node는 elecpj/server/netstorm-server.cjs, r은 cpppj의 R.exe)를 격리 폴더로 띄우고 DN이 메타에 들어가
Guild 쪽을 요청해 길드를 만들고, 만든 뒤의 화면을 남긴다. 실제 창이 뜬다.
"""
import argparse, os, shutil, subprocess, time
from pathlib import Path

# 저장소 루트와 실행 파일들이다.
ROOT = Path(__file__).resolve().parents[2]
DN = Path(os.environ.get("CPP_DN_EXE", ROOT / "dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe"))
# 검색 UDP는 이 번호 +1이다.
PORT = 18970


class Dn:
    """--ui-follow로 입력을 이어 쓰는 dotnetpj 창 하나다."""

    def __init__(self, out: Path):
        """창을 띄운다. out에는 입력 기록과 화면을 남긴다."""
        self.out = out; self.follow = out / "follow.txt"; self.follow.write_text("", encoding="utf8"); self.count = 0
        settings = f"welcomeGiven=1;tellTips=0;autoDemo=0;intro=1;passedDiags=1;currentLanguage=english;rootServerBasePort={PORT};rootServerBroadcastPort={PORT + 1};gameServerPort=6899"
        self.process = subprocess.Popen([str(DN), "--window", "--width", "800", "--height", "600", "--mute-audio", "--set", settings, "--ui-follow", str(self.follow)],
                                        cwd=DN.parent, env={**os.environ, "NETSTORM_USER_DATA": str(out / "user")}, stdout=(out / "dn.log").open("w"), stderr=subprocess.STDOUT)

    def send(self, line: str, wait: float = 1.0):
        """입력 한 줄(프레임 간격은 1)을 보내고 기다린다."""
        with self.follow.open("a", encoding="utf8") as file: file.write("1\t" + line + "\n")
        time.sleep(wait)
        if self.process.poll() is not None: raise SystemExit(f"DN이 끝남({self.process.returncode}): {line}")

    def shot(self, name: str):
        """화면을 <번호>-<이름>.png로 남긴다."""
        from PIL import Image
        self.count += 1; bmp = self.out / f"{self.count:02}-{name}.bmp"; self.send(f"snapshot\t{bmp}", .8)
        Image.open(bmp).convert("RGB").save(bmp.with_suffix(".png")); bmp.unlink()


def main():
    """서버와 DN을 띄우고 길드 만들기까지 누른다."""
    parser = argparse.ArgumentParser(); parser.add_argument("--output", required=True); parser.add_argument("--server", choices=["node", "r"], default="node"); parser.add_argument("--r-folder", help="R.exe와 server 폴더가 있는 배포 압축 해제 폴더")
    args = parser.parse_args(); out = Path(args.output).resolve(); out.mkdir(parents=True)
    if args.server == "node": command = ["node", str(ROOT / "elecpj/server/netstorm-server.cjs"), "--port", str(PORT), "--broadcast-port", str(PORT + 1), "--user-data", str(out / "server")]
    else:
        # R.exe는 실행 폴더의 게임 자료를 읽으므로 게임 자료를 결과 폴더에 복사해 쓴다.
        data = out / "data"; shutil.copytree(ROOT / "assets/game-data", data); pack = Path(args.r_folder) if args.r_folder else None
        shutil.copy2((pack or ROOT / "cpppj/build/bin/Release") / "R.exe", data / "R.exe"); shutil.copytree(pack / "server" if pack else ROOT / "cpppj/assets/server", data / "server")
        (data / "d/user.cfg").write_text(f"rootMode=1\nuseIPAsLanProtocol=1\nrootServerBasePort={PORT}\nrootServerBroadcastPort={PORT + 1}\n", encoding="utf8"); command = [str(data / "R.exe"), "lan"]
    server = dn = None
    try:
        dn = Dn(out); time.sleep(8)
        dn.send("click\tMultiplayer", 4); dn.send("text\tGuildPick", .5); dn.send("key\tenter", 3)
        # R.exe는 접속이 없으면 15초 뒤 끝나므로 검색 직전에 띄운다.
        server = subprocess.Popen(command, cwd=Path(command[0]).parent if args.server == "r" else ROOT, creationflags=subprocess.CREATE_NO_WINDOW, env={**os.environ, "NETSTORM_USER_DATA": str(out / "server")}, stdin=subprocess.PIPE, stdout=(out / "server.log").open("w"), stderr=subprocess.STDOUT); time.sleep(1.5)
        dn.send("script-command\ttest-local-server-search,local", 12); dn.send("click-if\tOK", 2); dn.shot("meta")
        dn.send("script-command\ttest-server-menu,Guild", 3); dn.shot("guild")
        dn.send("click\tCreate guild", 2); dn.shot("name-input")
        dn.send("text\tStormers", .5); dn.shot("name-typed"); dn.send("key\tenter", 2); dn.shot("password-input")
        dn.send("text\tpw77", .5); dn.send("key\tenter", 2); dn.shot("confirm")
        dn.send("click\tYes", 4); dn.shot("created")
        dn.send("click-if\tClose", 1); dn.send("script-command\ttest-server-menu,Guild", 3); dn.send("click\tGuild administration", 2)
        dn.send("text\tStormers", .5); dn.send("key\tenter", 2); dn.send("text\tpw77", .5); dn.send("key\tenter", 3); dn.shot("admin")
        dn.send("click\tRecruitment", 3); dn.shot("recruit-on"); dn.send("click-if\tClose", 1)
        dn.send("script-command\ttest-server-menu,Guild", 3); dn.shot("guild-again")
        dn.send("click-if\tRecruiting guilds", 3); dn.shot("recruiting")
        dn.send("script-command\ttest-refresh-players", 1); dn.shot("refreshed")
        with dn.follow.open("a", encoding="utf8") as file: file.write("1\tquit\n")
        dn.process.wait(20)
    except SystemExit as error: print("실패:", error)
    finally:
        # 이 검사가 띄운 프로세스만 멈춘다.
        for process in (dn.process if dn else None, server):
            if process and process.poll() is None:
                process.terminate(); process.wait(20)
        print("exit", dn.process.returncode if dn else None)


if __name__ == "__main__": main()
