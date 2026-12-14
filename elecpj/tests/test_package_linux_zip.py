"""Linux 배포 ZIP의 파일 보존·경로 제한·실행 권한을 확인한다."""

import errno
from pathlib import Path
import runpy
import stat
import tempfile
import unittest
from unittest.mock import patch
import zipfile

# 배포 스크립트의 실제 ZIP 작성 함수를 같은 코드에서 불러온다.
WRITE_ZIP = runpy.run_path(str(Path(__file__).resolve().parents[1] / "tools" / "package-linux-zip.py"))["write_zip"]


class LinuxPackageZipTests(unittest.TestCase):
    """고유 임시 폴더만 사용하며 사용자 배포물은 수정하지 않는다."""

    def setUp(self):
        """독립 배포 루트와 최소 파일을 준비한다."""
        self.temporary = tempfile.TemporaryDirectory(prefix="netstorm-linux-zip-")
        self.addCleanup(self.temporary.cleanup)
        self.root = Path(self.temporary.name)
        self.packages = self.root / "packages"
        self.package = self.packages / "build" / "Netstorm-linux-x64"
        (self.package / "resources").mkdir(parents=True)
        (self.package / "Netstorm").write_bytes(b"game")
        (self.package / "chrome-sandbox").write_bytes(b"sandbox")
        (self.package / "run-netstorm.sh").write_bytes(b"launcher")
        (self.package / "resources" / "data.txt").write_bytes(b"data")

    def test_archive_preserves_content_and_execution_modes(self):
        """게임 실행 파일과 일반 자료의 권한 및 내용이 ZIP에 보존된다."""
        output = self.root / "배포 위치" / "게임.zip"
        WRITE_ZIP(self.package, output, self.packages)
        with zipfile.ZipFile(output) as archive:
            self.assertIsNone(archive.testzip())
            self.assertEqual(archive.read("resources/data.txt"), b"data")
            self.assertEqual(stat.S_IMODE(archive.getinfo("Netstorm").external_attr >> 16), 0o755)
            self.assertEqual(stat.S_IMODE(archive.getinfo("chrome-sandbox").external_attr >> 16), 0o755)
            self.assertEqual(stat.S_IMODE(archive.getinfo("run-netstorm.sh").external_attr >> 16), 0o755)
            self.assertEqual(stat.S_IMODE(archive.getinfo("resources/data.txt").external_attr >> 16), 0o644)

    def test_existing_output_and_outside_package_are_rejected(self):
        """기존 출력과 패키지 루트 밖 입력은 변경하지 않고 거부한다."""
        output = self.root / "existing.zip"
        output.write_bytes(b"keep")
        with self.assertRaises(FileExistsError):
            WRITE_ZIP(self.package, output, self.packages)
        self.assertEqual(output.read_bytes(), b"keep")
        with self.assertRaises(ValueError):
            WRITE_ZIP(self.root, self.root / "outside.zip", self.packages)
        with self.assertRaises(ValueError):
            WRITE_ZIP(self.package, self.package / "nested.zip", self.packages)
        self.assertFalse((self.package / "nested.zip").exists())

    def test_symlink_is_rejected_and_temporary_is_removed(self):
        """심볼릭 링크를 따라가지 않고 실패한 임시 ZIP을 반납한다."""
        (self.package / "link").symlink_to(self.root, target_is_directory=True)
        output = self.root / "result.zip"
        with self.assertRaises(ValueError):
            WRITE_ZIP(self.package, output, self.packages)
        self.assertFalse(output.exists())
        self.assertEqual(list(self.root.glob(".netstorm-*.zip.tmp")), [])

    def test_filesystem_without_hard_links_uses_exclusive_copy(self):
        """하드 링크 미지원 파일시스템에서도 새 파일을 독점 생성한다."""
        output = self.root / "fallback.zip"
        with patch("os.link", side_effect=OSError(errno.EOPNOTSUPP, "링크 미지원")):
            WRITE_ZIP(self.package, output, self.packages)
        with zipfile.ZipFile(output) as archive:
            self.assertIsNone(archive.testzip())
            self.assertEqual(archive.read("Netstorm"), b"game")


if __name__ == "__main__":
    unittest.main()
