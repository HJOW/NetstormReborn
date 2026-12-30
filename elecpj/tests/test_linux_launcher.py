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


# 시험에서 Linux 셸 스크립트를 실행할 bash 경로이다.
BASH = find_bash()


@unittest.skipUnless(BASH, "bash가 필요합니다.")
class LinuxLauncherTests(unittest.TestCase):
    """고유 임시 폴더에 도우미 사본과 대역만 두고 실행한다."""

    def setUp(self):
        """공백이 있는 배포 폴더와 대역 게임·unshare를 준비한다."""
        temporary = tempfile.TemporaryDirectory(prefix="netstorm-launcher-")
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        self.stubs = self.root / "stubs"
        self.stubs.mkdir()
        self.write_stub(self.stubs / "unshare", 'exit "${STUB_UNSHARE_EXIT:-1}"')
        self.make_package("배포 폴더")

    def make_package(self, name):
        """지정한 이름의 배포 폴더에 도우미 사본·대역 게임·샌드박스 파일을 만들고 검사 대상으로 삼는다.

        게임 대역은 받은 인수를 그대로 출력하고, STUB_SHOW_HELPER가 있으면 지정된 샌드박스 경로도 출력한다.
        2026-12-22 EL-11-08: 공백이 있는 경로와 없는 경로를 따로 확인하려고 setUp에서 분리.
        """
        self.package = self.root / name
        self.package.mkdir()
        shutil.copyfile(LAUNCHER, self.package / "run-netstorm.sh")
        (self.package / "chrome-sandbox").write_bytes(b"sandbox")
        self.write_stub(self.package / "Netstorm",
                        'if [ -n "${STUB_SHOW_HELPER:-}" ]; then printf "%s\\n" "${CHROME_DEVEL_SANDBOX:-}"; fi\n'
                        'printf "%s\\n" "$@"\nexit "${STUB_GAME_EXIT:-0}"')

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
        """공백 없는 경로의 이름공간 제한 실패는 종료코드를 보존하고 두 조치 명령을 알린다."""
        self.make_package("배포폴더")
        if " " in str(self.package):
            self.skipTest("임시 폴더 경로 자체에 공백이 있습니다.")
        result = self.run_launcher(STUB_GAME_EXIT="133")
        self.assertEqual(result.returncode, 133)
        notice = result.stderr.decode("utf-8")
        self.assertIn("sudo chown root:root '", notice)
        self.assertIn("sudo chmod 4755 '", notice)
        self.assertIn("배포폴더/chrome-sandbox'", notice)
        self.assertNotIn("--no-sandbox", notice)

    def test_blocked_failure_in_spaced_folder_prints_system_helper_commands(self):
        """공백 경로에서는 동작하지 않는 chown 대신 시스템 도우미 설치와 제자리 도우미 치우기를 알린다."""
        result = self.run_launcher(STUB_GAME_EXIT="133")
        self.assertEqual(result.returncode, 133)
        notice = result.stderr.decode("utf-8")
        self.assertIn("sudo install -D -o root -g root -m 4755 '", notice)
        self.assertIn("배포 폴더/chrome-sandbox' /usr/local/lib/netstorm/chrome-sandbox", notice)
        self.assertIn("mv '", notice)
        self.assertIn("배포 폴더/chrome-sandbox.unused'", notice)
        self.assertNotIn("sudo chown", notice)
        self.assertNotIn("--no-sandbox", notice)

    def test_spaced_folder_with_moved_helper_uses_moved_file_as_source(self):
        """제자리 도우미만 치운 상태의 실패는 치운 파일을 설치 원본으로 알리고 다시 치우라고 하지 않는다."""
        (self.package / "chrome-sandbox").rename(self.package / "chrome-sandbox.unused")
        result = self.run_launcher(STUB_GAME_EXIT="133")
        self.assertEqual(result.returncode, 133)
        notice = result.stderr.decode("utf-8")
        self.assertIn("chrome-sandbox.unused' /usr/local/lib/netstorm/chrome-sandbox", notice)
        self.assertNotIn("mv '", notice)

    @unittest.skipIf(os.name == "nt", "Windows 파일에는 setuid 비트를 설정할 수 없습니다.")
    def test_moved_helper_selects_installed_system_helper(self):
        """제자리 도우미가 없고 시스템 도우미가 있을 때만 게임에 시스템 도우미 경로를 넘긴다.

        시험은 root 없이 돌도록 도우미 사본의 시스템 경로를 임시 파일로 바꾼다.
        """
        helper = self.root / "system-sandbox"
        helper.write_bytes(b"sandbox")
        helper.chmod(0o4755)
        launcher = self.package / "run-netstorm.sh"
        text = launcher.read_bytes().decode("utf-8")
        text = text.replace("system_sandbox=/usr/local/lib/netstorm/chrome-sandbox", f"system_sandbox='{helper}'")
        launcher.write_bytes(text.encode("utf-8"))
        with_local = self.run_launcher(STUB_SHOW_HELPER="1", CHROME_DEVEL_SANDBOX="")
        self.assertEqual(with_local.stdout.decode("utf-8").splitlines()[0], "")
        (self.package / "chrome-sandbox").unlink()
        without_local = self.run_launcher(STUB_SHOW_HELPER="1", CHROME_DEVEL_SANDBOX="")
        self.assertEqual(without_local.stdout.decode("utf-8").splitlines()[0], str(helper))
        chosen = self.run_launcher(STUB_SHOW_HELPER="1", CHROME_DEVEL_SANDBOX="/opt/chosen")
        self.assertEqual(chosen.stdout.decode("utf-8").splitlines()[0], "/opt/chosen")

    def test_failure_with_available_namespace_is_silent(self):
        """이름공간을 만들 수 있으면 다른 원인이므로 샌드박스 안내를 하지 않는다."""
        result = self.run_launcher(STUB_GAME_EXIT="3", STUB_UNSHARE_EXIT="0")
        self.assertEqual(result.returncode, 3)
        self.assertEqual(result.stderr, b"")


if __name__ == "__main__":
    unittest.main()
