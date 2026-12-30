"""맥 배포 셸 스크립트의 입력·취소·기존 파일 보존·서명 뒤 게시 순서를 대역 도구로 확인한다.

사용: python -m unittest elecpj/tests/test_package_mac_script.py (bash 필요. Windows는 Git Bash를 쓴다.)
실제 codesign·ditto·패키징은 실행하지 않으므로 macOS 실행 확인을 대신하지 않는다.
2026-12-14 EL-11d1: 맥 배포 스크립트와 함께 추가.
"""

import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

# 검사 대상 셸 스크립트가 있는 Electron 프로젝트 폴더다.
PROJECT = Path(__file__).resolve().parents[1]

# 각 대역은 자신이 받은 인수를 기록하고 실제 도구가 남길 최소 결과만 만든다.
STUBS = {
    "uname": 'printf "%s\\n" "${STUB_UNAME:-Darwin}"',
    "npm": 'printf "npm %s\\n" "$3 $4" >>"$STUB_LOG"',
    "node": '''if [ "$1" = "-e" ]; then exec "$REAL_NODE" "$@"; fi
printf "package %s %s %s %s\\n" "$2" "$3" "$4" "$5" >>"$STUB_LOG"
directory="$(cd "$(dirname "$1")/.." && pwd)/out/packages/build-test/Netstorm-darwin-arm64"
mkdir -p "$directory/Netstorm.app"
printf '{"directory":"%s"}\\n' "$directory"''',
    "codesign": 'printf "codesign %s\\n" "$1" >>"$STUB_LOG"\nexit "${STUB_CODESIGN_EXIT:-0}"',
    "ditto": 'printf "ditto %s %s %s %s\\n" "$1" "$2" "$3" "$4" >>"$STUB_LOG"\nfor last in "$@"; do :; done\nprintf zip >"$last"',
}


def find_bash():
    """POSIX는 PATH의 bash를, Windows는 WSL 실행기가 아닌 Git Bash를 찾는다."""
    if os.name != "nt":
        return shutil.which("bash")
    git = shutil.which("git")
    if not git:
        return None
    # git.exe 위치(cmd 또는 mingw64/bin)에서 위로 올라가며 Git 설치 폴더의 bash를 찾는다.
    for root in Path(git).resolve().parents:
        candidate = root / "bin" / "bash.exe"
        if candidate.is_file():
            return str(candidate)
    return None


# 시험에서 Linux 셸 스크립트를 실행할 bash 경로이다.
BASH = find_bash()


@unittest.skipUnless(BASH and shutil.which("node"), "bash와 node가 필요합니다.")
class MacPackageScriptTests(unittest.TestCase):
    """고유 임시 폴더에 스크립트 사본과 대역만 두고 실행한다."""

    def setUp(self):
        """최소 저장소 배치와 대역 도구를 준비한다."""
        temporary = tempfile.TemporaryDirectory(prefix="netstorm-mac-script-")
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        project = self.root / "repository" / "elecpj"
        (project / "tools").mkdir(parents=True)
        shutil.copyfile(PROJECT / "package-mac-arm64.sh", project / "package-mac-arm64.sh")
        shutil.copyfile(PROJECT / "tools" / "package-mac.sh", project / "tools" / "package-mac.sh")
        self.script = project / "package-mac-arm64.sh"
        self.stubs = self.root / "stubs"
        self.stubs.mkdir()
        # 대역 도구 스크립트를 stubs 폴더에 실행 권한과 함께 만든다.
        for name, body in STUBS.items():
            stub = self.stubs / name
            stub.write_bytes(("#!/usr/bin/env bash\n" + body + "\n").encode("utf-8"))
            stub.chmod(0o755)
        self.work = self.root / "work"
        self.work.mkdir()
        self.log = self.root / "calls.log"

    def run_script(self, *arguments, stdin="", **environment):
        """대역을 PATH 앞에 둔 bash로 스크립트를 실행한다. 인수와 표준 입력을 그대로 넘긴다."""
        env = dict(os.environ, STUB_LOG=self.log.as_posix(), REAL_NODE=Path(shutil.which("node")).as_posix(), **environment)
        launcher = 'PATH="$(cd "$1" && pwd):$PATH"; export PATH; shift; exec bash "$@"'
        return subprocess.run(
            [BASH, "-c", launcher, "launcher", self.stubs.as_posix(), self.script.as_posix(), *arguments],
            input=stdin.encode("utf-8"), cwd=self.work, env=env, capture_output=True, timeout=120, check=False)

    def calls(self):
        """대역이 기록한 호출을 순서대로 돌려준다."""
        return self.log.read_text(encoding="utf-8").splitlines() if self.log.exists() else []

    def test_empty_input_cancels_without_building(self):
        """빈 입력과 공백 입력은 빌드 없이 종료코드0으로 취소한다."""
        # 빈 입력, 공백, EOF 입력마다 빌드 호출 없이 취소하는지 확인한다.
        for stdin in ("\n", "   \n", ""):
            result = self.run_script(stdin=stdin)
            self.assertEqual(result.returncode, 0, result.stderr.decode("utf-8", "replace"))
            self.assertIn("취소했습니다.", result.stdout.decode("utf-8"))
        self.assertEqual(self.calls(), [])
        self.assertEqual(list(self.work.iterdir()), [])

    def test_other_platform_and_extra_arguments_are_rejected(self):
        """macOS가 아니거나 인수가 둘 이상이면 빌드 전에 실패한다."""
        self.assertEqual(self.run_script("a.zip", STUB_UNAME="Linux").returncode, 1)
        self.assertEqual(self.run_script("a.zip", "b.zip").returncode, 1)
        self.assertEqual(self.calls(), [])
        self.assertEqual(list(self.work.iterdir()), [])

    def test_existing_output_is_preserved(self):
        """같은 이름의 파일이 있으면 바꾸지 않고 실패한다."""
        (self.work / "existing.zip").write_bytes(b"keep")
        self.assertEqual(self.run_script("existing.zip").returncode, 1)
        self.assertEqual((self.work / "existing.zip").read_bytes(), b"keep")
        self.assertEqual(self.calls(), [])

    def test_signs_and_verifies_before_publishing(self):
        """입력한 이름으로 빌드→패키징→서명→서명 검사→ZIP 순서를 거치고 임시 파일을 남기지 않는다."""
        result = self.run_script(stdin="배포 위치/Netstorm mac.zip\n")
        self.assertEqual(result.returncode, 0, result.stderr.decode("utf-8", "replace"))
        output = self.work / "배포 위치" / "Netstorm mac.zip"
        self.assertEqual(output.read_bytes(), b"zip")
        self.assertEqual([path.name for path in output.parent.iterdir()], [output.name])
        self.assertEqual(self.calls(), [
            "npm run build",
            "npm run build",
            "package --platform darwin --arch arm64",
            "codesign --force",
            "codesign --verify",
            "ditto -c -k --norsrc --noextattr",
        ])

    def test_signing_failure_publishes_nothing(self):
        """서명이 실패하면 ZIP을 만들지 않고 실패 종료코드를 돌려준다."""
        result = self.run_script("failed.zip", STUB_CODESIGN_EXIT="1")
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(list(self.work.iterdir()), [])
        self.assertNotIn("ditto -c -k --norsrc --noextattr", self.calls())


if __name__ == "__main__":
    unittest.main()
