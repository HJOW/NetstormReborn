#!/usr/bin/env python3
"""Linux 배포 폴더를 실행 권한이 있는 ZIP으로 만들고 기존 파일을 덮지 않는다."""

import errno
import os
from pathlib import Path
import shutil
import stat
import sys
import tempfile
import zipfile

# Electron이 Linux에서 직접 실행하는 바이너리와 실행 도우미에만 실행 권한을 부여한다.
EXECUTABLES = frozenset({"Netstorm", "chrome-sandbox", "chrome_crashpad_handler", "run-netstorm.sh", "run-server.sh"})


def publish_archive(temporary, output):
    """하드 링크를 우선 사용하고 지원하지 않는 파일시스템에서는 새 파일에만 복사한다."""
    try:
        os.link(temporary, output)
        return
    except OSError as error:
        if error.errno not in {errno.EPERM, errno.EOPNOTSUPP, errno.ENOSYS, errno.EXDEV, errno.EMLINK}:
            raise
    descriptor = os.open(output, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o666)
    identity = os.fstat(descriptor)
    try:
        with os.fdopen(descriptor, "wb") as target, open(temporary, "rb") as source:
            shutil.copyfileobj(source, target, length=1024 * 1024)
            target.flush()
            os.fsync(target.fileno())
    except BaseException:
        # 실패 시에도 이 호출이 만든 동일한 파일만 정리한다.
        try:
            current = os.stat(output, follow_symlinks=False)
            if identity.st_ino and (current.st_dev, current.st_ino) == (identity.st_dev, identity.st_ino):
                os.unlink(output)
        except FileNotFoundError:
            pass
        raise


def write_zip(package, output, packages_root):
    """지정된 생성 배포 폴더만 압축하고 완성 후 새 이름으로 게시한다."""
    package = Path(package).resolve(strict=True)
    root = Path(packages_root).resolve(strict=True)
    output = Path(output).absolute()
    if not package.is_dir() or not package.is_relative_to(root) or package == root:
        raise ValueError("생성된 배포 폴더의 범위가 올바르지 않습니다.")
    if output.exists() or output.is_symlink():
        raise FileExistsError("같은 이름의 파일이 있습니다.")
    output = output.resolve(strict=False)
    if output.is_relative_to(package):
        raise ValueError("배포 폴더 안에는 출력 ZIP을 만들 수 없습니다.")
    output.parent.mkdir(parents=True, exist_ok=True)
    descriptor, temporary = tempfile.mkstemp(prefix=".netstorm-", suffix=".zip.tmp", dir=output.parent)
    try:
        with os.fdopen(descriptor, "w+b") as destination:
            with zipfile.ZipFile(destination, "w", compression=zipfile.ZIP_DEFLATED, compresslevel=6, allowZip64=True) as archive:
                for current, directories, files in os.walk(package, followlinks=False):
                    # 지정한 패키지 내부만 순서대로 기록하고 링크를 따라가지 않는다.
                    directories.sort()
                    files.sort()
                    # 폴더와 파일을 정렬된 순서로 돌며 심볼릭 링크를 거부하고 압축에 담을 상대 경로를 만든다.
                    for name in directories + files:
                        item = Path(current) / name
                        if item.is_symlink():
                            raise ValueError("배포 폴더 안의 심볼릭 링크는 압축할 수 없습니다: " + str(item))
                        relative = item.relative_to(package).as_posix()
                        info = zipfile.ZipInfo.from_file(item, relative)
                        mode = 0o755 if item.is_dir() or (item.parent == package and name in EXECUTABLES) else 0o644
                        info.create_system = 3
                        info.external_attr = ((stat.S_IFDIR if item.is_dir() else stat.S_IFREG) | mode) << 16
                        if item.is_dir():
                            info.external_attr |= 0x10
                            archive.writestr(info, b"")
                        elif item.is_file():
                            info.compress_type = zipfile.ZIP_DEFLATED
                            with item.open("rb") as source, archive.open(info, "w", force_zip64=True) as target:
                                shutil.copyfileobj(source, target, length=1024 * 1024)
                        else:
                            raise ValueError("배포 폴더 안에 일반 파일이 아닌 항목이 있습니다: " + str(item))
            destination.flush()
            os.fsync(destination.fileno())
        publish_archive(temporary, output)
        print("배포 ZIP: " + str(output))
    finally:
        # 자신이 만든 임시 파일만 정리한다.
        os.unlink(temporary)


if __name__ == "__main__":
    if len(sys.argv) != 4:
        raise SystemExit("사용법: package-linux-zip.py 배포폴더 ZIP 패키지루트")
    try:
        write_zip(*sys.argv[1:])
    except (OSError, ValueError) as error:
        raise SystemExit(str(error)) from error
