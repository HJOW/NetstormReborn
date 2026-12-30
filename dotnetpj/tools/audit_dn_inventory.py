# -*- coding: utf-8 -*-
"""DN 전체 소스와 CPP 대응 파일 목록을 조사해 JSON·요약을 만든다.

사용법: python dotnetpj/tools/audit_dn_inventory.py
2026-12-22 DN-AUDIT-1에서 포트 대응표·미등록 파일·명시 미연결 표시·플랫폼 예외를
현재 작업 트리 기준으로 다시 모으려고 추가했다. 결과는 docs/dotnet-audit-2358-inventory.json 이다.
"""

from __future__ import annotations

import collections
import json
import os
import re
import subprocess
from datetime import date


# 저장소 루트 디렉터리이다.
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
# DN 제품 소스 디렉터리 경로이다.
SRC = os.path.join(ROOT, "dotnetpj", "src")
# DN 시험 소스 디렉터리 경로이다.
TESTS = os.path.join(ROOT, "dotnetpj", "tests")
# cpppj 제품 소스 디렉터리 경로이다.
CPP_SRC = os.path.join(ROOT, "cpppj", "src")
# cpppj 시험 소스 디렉터리 경로이다.
CPP_TESTS = os.path.join(ROOT, "cpppj", "tests")
# cpppj 소스와 C# 파일의 대응표 파일 경로이다.
PORT_MAP = os.path.join(ROOT, "dotnetpj", "PORT_MAP.tsv")
# 조사 결과를 저장할 JSON 파일 경로이다.
OUTPUT = os.path.join(ROOT, "docs", "dotnet-audit-2358-inventory.json")


def list_source_files(base: str, suffixes: tuple[str, ...]) -> list[str]:
    """빌드 산출물 디렉터리를 뺀 소스 파일 상대 경로를 정렬해 돌려준다.

    사용법은 비교표 입력 목록을 만들 때 호출한다. 2026-12-22 DN-AUDIT-1에서 추가했다.
    """
    result: list[str] = []
    # bin/obj/build/out 은 생성물이므로 소스 대응표에서 제외한다.
    for directory, children, files in os.walk(base):
        children[:] = [name for name in children if name not in ("bin", "obj", "build", "out")]
        # 지정 확장자 파일의 저장소 기준 상대 경로를 목록에 모은다.
        for name in files:
            if not name.endswith(suffixes):
                continue
            relative = os.path.relpath(os.path.join(directory, name), ROOT).replace("\\", "/")
            result.append(relative)
    result.sort()
    return result


def read_text(path: str) -> str:
    """UTF-8 BOM 이 있거나 일부 바이트가 깨진 소스도 읽어 분석에 쓴다.

    사용법은 각 파일의 줄별 검색 전에 호출한다. 2026-12-22 DN-AUDIT-1에서 추가했다.
    """
    try:
        with open(path, "r", encoding="utf-8-sig") as stream:
            return stream.read()
    except UnicodeDecodeError:
        with open(path, "r", encoding="utf-8", errors="ignore") as stream:
            return stream.read()


def load_port_map() -> list[tuple[str, str, str, str]]:
    """탭 구분 포트 대응표의 네 열을 읽는다.

    사용법은 대응 파일 판정 전에 호출한다. 2026-12-22 DN-AUDIT-1에서 추가했다.
    """
    rows: list[tuple[str, str, str, str]] = []
    with open(PORT_MAP, "r", encoding="utf-8") as stream:
        for line in stream:
            # 주석과 빈 줄은 지도 범위 밖이다.
            if not line.strip() or line.startswith("#"):
                continue
            parts = line.rstrip("\n").split("\t")
            if len(parts) == 4:
                rows.append((parts[0], parts[1], parts[2], parts[3]))
    return rows


def git_value(*arguments: str) -> str:
    """Git 명령이 실패해도 문서 생성을 계속하도록 빈 문자열을 돌려준다.

    사용법은 조사 기준 커밋 기록 때 호출한다. 2026-12-22 DN-AUDIT-1에서 추가했다.
    """
    try:
        return subprocess.check_output(["git", "-C", ROOT, *arguments], text=True, encoding="utf-8").strip()
    except (OSError, subprocess.CalledProcessError):
        return ""


def main() -> None:
    """소스 목록·포트 대응·명시 미연결 표시를 조사해 JSON으로 기록한다.

    사용법은 명령줄에서 직접 실행한다. 2026-12-22 DN-AUDIT-1에서 추가했다.
    """
    csharp_files = list_source_files(SRC, (".cs",))
    cpp_files = list_source_files(CPP_SRC, (".cpp", ".h", ".in", ".inc"))
    dn_test_files = list_source_files(TESTS, (".cs",))
    cpp_test_files = list_source_files(CPP_TESTS, (".cpp", ".h"))
    rows = load_port_map()
    # C# 경로는 dotnetpj/src 기준 상대 경로로 저장되어 있다.
    csharp_relative = {
        os.path.relpath(os.path.join(ROOT, path), SRC).replace("\\", "/"): path
        for path in csharp_files
    }
    csharp_mapped = collections.defaultdict(list)
    cpp_mapped = collections.defaultdict(list)
    status_counts = collections.Counter()
    # 대응표 행마다 양쪽 파일의 연결과 상태를 모은다.
    for cpp, csharp, base, status in rows:
        csharp_mapped[csharp].append({"cpp": cpp, "base": base, "status": status})
        cpp_mapped[cpp].append({"csharp": csharp, "base": base, "status": status})
        status_counts[status] += 1

    unconnected_re = re.compile(r"미연결\s*\([^)]*R\d")
    csharp_inventory = []
    unconnected_entries = []
    unsupported_entries = []
    platform_entries = []
    # 모든 C# 파일의 줄 수·대응 상태·명시 미연결·플랫폼 예외 표시를 센다.
    for relative, path in sorted(csharp_relative.items()):
        text = read_text(path)
        lines = text.splitlines()
        mapped_entries = csharp_mapped.get(relative, [])
        project = relative.split("/", 1)[0]
        r_tagged = 0
        unconnected = 0
        unsupported = 0
        platform = 0
        # 줄마다 표시를 세고 미연결(R*)과 플랫폼 예외는 위치를 함께 남긴다.
        for number, line in enumerate(lines, 1):
            if "미연결" in line:
                unconnected += 1
            if unconnected_re.search(line):
                r_tagged += 1
                unconnected_entries.append({"file": relative, "line": number, "text": line.strip()[:240]})
            if "NotSupportedException" in line:
                unsupported += 1
                unsupported_entries.append({"file": relative, "line": number, "text": line.strip()[:240]})
            if "PlatformNotSupportedException" in line:
                platform += 1
                platform_entries.append({"file": relative, "line": number, "text": line.strip()[:240]})
        csharp_inventory.append({
            "path": relative,
            "project": project,
            "lines": len(lines),
            "mapped": bool(mapped_entries),
            "statuses": sorted({entry["status"] for entry in mapped_entries}),
            "mapped_cpp": sorted({entry["cpp"] for entry in mapped_entries}),
            "unconnected_comment_lines": unconnected,
            "r_tagged_unconnected_lines": r_tagged,
            "not_supported_lines": unsupported,
            "platform_not_supported_lines": platform,
        })

    cpp_set = set(cpp_files)
    cpp_inventory = []
    # CPP 파일마다 대응 C# 목록과 확장자를 기록한다.
    for path in cpp_files:
        mapped_entries = cpp_mapped.get(path, [])
        cpp_inventory.append({
            "path": path,
            "extension": os.path.splitext(path)[1],
            "mapped": bool(mapped_entries),
            "mapped_csharp": sorted({entry["csharp"] for entry in mapped_entries}),
            "statuses": sorted({entry["status"] for entry in mapped_entries}),
        })

    unmapped_csharp = [item["path"] for item in csharp_inventory if not item["mapped"]]
    unmapped_cpp = [item["path"] for item in cpp_inventory if not item["mapped"]]
    unmapped_cpp_cpp = [path for path in unmapped_cpp if path.endswith(".cpp")]
    # 누락 대응표 경로도 별도로 확인한다.
    missing_cpp_in_map = sorted(path for path in cpp_mapped if path not in cpp_set)
    missing_csharp_in_map = sorted(path for path in csharp_mapped if path not in csharp_relative)

    report = {
        "generated": date.today().isoformat(),
        "worktree_head": git_value("rev-parse", "HEAD"),
        "cpp_reference_commit": "aa6cd9b98223e3497de751536b698dc450a4052c",
        "cpp_reference_date": "2026-12-21",
        "cpp_reference_head_subject": git_value("log", "-1", "--format=%s", "cpppj/src"),
        "port_map": {
            "rows": len(rows),
            "status_counts": dict(sorted(status_counts.items())),
            "distinct_cpp": len(cpp_mapped),
            "distinct_csharp": len(csharp_mapped),
        },
        "summary": {
            "csharp_source_files": len(csharp_files),
            "csharp_mapped_files": len(csharp_files) - len(unmapped_csharp),
            "csharp_unmapped_files": len(unmapped_csharp),
            "cpp_source_files": len(cpp_files),
            "cpp_mapped_files": len(cpp_files) - len(unmapped_cpp),
            "cpp_unmapped_files": len(unmapped_cpp),
            "cpp_unmapped_sources": len(unmapped_cpp_cpp),
            "dn_test_files": len(dn_test_files),
            "cpp_test_files": len(cpp_test_files),
            "r_tagged_unconnected_lines": len(unconnected_entries),
            "not_supported_lines": len(unsupported_entries),
            "platform_not_supported_lines": len(platform_entries),
            "missing_cpp_paths_in_port_map": len(missing_cpp_in_map),
            "missing_csharp_paths_in_port_map": len(missing_csharp_in_map),
        },
        "unmapped_csharp": unmapped_csharp,
        "unmapped_cpp": unmapped_cpp,
        "csharp": csharp_inventory,
        "cpp": cpp_inventory,
        "r_tagged_unconnected": unconnected_entries,
        "not_supported": unsupported_entries,
        "platform_not_supported": platform_entries,
    }
    # 결과 JSON은 UTF-8로 쓰고 콘솔에는 핵심 숫자만 출력한다.
    with open(OUTPUT, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(report, stream, ensure_ascii=False, separators=(",", ":"))
        stream.write("\n")
    print(json.dumps(report["port_map"], ensure_ascii=True))
    print(json.dumps(report["summary"], ensure_ascii=True))


if __name__ == "__main__":
    main()
