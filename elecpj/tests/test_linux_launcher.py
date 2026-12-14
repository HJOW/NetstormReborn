"""Linux 실행 도우미가 게임 인수·종료코드를 보존하고 샌드박스를 쓸 수 없는 실패에만 안내하는지 확인한다.

사용: python -m unittest elecpj/tests/test_linux_launcher.py (bash 필요. Windows는 Git Bash를 쓴다.)
게임과 unshare는 대역이므로 실제 이름공간 제한 Linux의 확인을 대신하지 않는다.
2026-12-14 EL-11c3a: 실행 도우미와 함께 추가.
"""

import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

# 검사 대상 도우미 스크립트다.
LAUNCHER = Path(__file__).resolve().parents[1] / "tools" / "linux" / "run-netstorm.sh"


def find_bash():
    """POSIX는 PATH의 bash를, Windows는 WSL 실행기가 아닌 Git Bash를 찾는다."""
    if os.name != "nt":
        return shutil.which("bash")
    git = shutil.which("git")
    if not git:
        return None
    # git.exe 위치에서 위로 올라가며 Git 설치 폴더의 bash를 찾는다.
    for root in Path(git).resolve().parents:
        candidate = root / "bin" / "bash.exe"
        if candidate.is_file():
            return str(candidate)
    return None


BASH = find_bash()


@unittest.skipUnless(BASH, "bash가 필요합니다.")
class LinuxLauncherTests(unittest.TestCase):
    """고유 임시 폴더에 도우미 사본과 대역만 두고 실행한다."""

    def setUp(self):
        """공백이 있는 배포 폴더와 대역 게임·unshare를 준비한다."""
        temporary = tempfile.TemporaryDirectory(prefix="netstorm-launcher-")
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.package = self.root / "배포 폴더"
        self.package.mkdir()
        shutil.copyfile(LAUNCHER, self.package / "run-netstorm.sh")
        (self.package / "chrome-sandbox").write_bytes(b"sandbox")
        self.stubs = self.root / "stubs"
        self.stubs.mkdir()
        self.write_stub(self.package / "Netstorm", 'printf "%s\\n" "$@"\nexit "${STUB_GAME_EXIT:-0}"')
        self.write_stub(self.stubs / "unshare", 'exit "${STUB_UNSHARE_EXIT:-1}"')

    def write_stub(self, path, body):
        """LF 셸 대역을 실행 권한과 함께 만든다."""
        path.write_bytes(("#!/usr/bin/env bash\n" + body + "\n").encode("utf-8"))
        path.chmod(0o755)

    def run_launcher(self, *arguments, **environment):
        """대역을 PATH 앞에 둔 bash로 도우미를 실행한다."""
        launcher = 'PATH="$(cd "$1" && pwd):$PATH"; export PATH; shift; exec bash "$@"'
        return subprocess.run(
            [BASH, "-c", launcher, "launcher", self.stubs.as_posix(), (self.package / "run-netstorm.sh").as_posix(), *arguments],
            cwd=self.root, env=dict(os.environ, **environment), capture_output=True, timeout=120, check=False)

    def test_successful_game_passes_arguments_without_notice(self):
        """정상 종료는 인수를 그대로 넘기고 안내 없이 0을 돌려준다."""
        result = self.run_launcher("--netstorm-mcp", "a b")
        self.assertEqual(result.returncode, 0)
        self.assertEqual(result.stdout.decode("utf-8").splitlines(), ["--netstorm-mcp", "a b"])
        self.assertEqual(result.stderr, b"")

    def test_blocked_namespace_failure_prints_commands(self):
        """이름공간을 만들 수 없는 실패는 종료코드를 보존하고 두 조치 명령을 알린다."""
        result = self.run_launcher(STUB_GAME_EXIT="133")
        self.assertEqual(result.returncode, 133)
        notice = result.stderr.decode("utf-8")
        self.assertIn("sudo chown root:root '", notice)
        self.assertIn("sudo chmod 4755 '", notice)
        self.assertIn("배포 폴더/chrome-sandbox'", notice)
        self.assertNotIn("--no-sandbox", notice)

    def test_failure_with_available_namespace_is_silent(self):
        """이름공간을 만들 수 있으면 다른 원인이므로 샌드박스 안내를 하지 않는다."""
        result = self.run_launcher(STUB_GAME_EXIT="3", STUB_UNSHARE_EXIT="0")
        self.assertEqual(result.returncode, 3)
        self.assertEqual(result.stderr, b"")


if __name__ == "__main__":
    unittest.main()
