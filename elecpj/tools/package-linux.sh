#!/usr/bin/env bash
# Linux 배포 ZIP 공통 처리다. 인수는 고정 아키텍처와 선택적인 저장 파일명이다.
set -eu
architecture="${1:?대상 아키텍처가 필요합니다}"
shift
case "$architecture" in x64|arm64) ;; *) printf '%s\n' '지원하지 않는 아키텍처입니다.' >&2; exit 1 ;; esac
if [ "$#" -gt 1 ]; then printf '%s\n' '사용법: package-linux-*.sh [저장 ZIP 파일]' >&2; exit 1; fi
if [ "$#" -eq 0 ]; then
    printf '정해 둔 배포판 폴더: %s (clean.bat이 비우는 곳)\n' "$(cd "$(dirname -- "$0")/../.." && pwd)/dist"
    printf '%s' '배포 ZIP 저장 위치와 파일명 (빈 값: 취소): '
    IFS= read -r output || output=''
else
    output="$1"
fi
case "$output" in *[![:space:]]*) ;; *) printf '%s\n' '취소했습니다.'; exit 0 ;; esac
if [ -e "$output" ] || [ -L "$output" ]; then printf '%s\n' '같은 이름의 파일이 있습니다.' >&2; exit 1; fi
for command in node npm python3; do # 필요한 개발 도구가 있는지 빌드 전에 확인한다.
    if ! command -v "$command" >/dev/null 2>&1; then printf '필요한 명령이 없습니다: %s\n' "$command" >&2; exit 1; fi
done
script_directory="$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)"
repository="$(CDPATH='' cd -- "$script_directory/../.." && pwd)"
npm --prefix "$repository/webpj" run build
npm --prefix "$repository/elecpj" run build
package_output="$(node "$script_directory/package.mjs" --platform linux --arch "$architecture")"
printf '%s\n' "$package_output"
package_directory="$(printf '%s\n' "$package_output" | python3 -c 'import json,sys; print(json.loads(sys.stdin.read().splitlines()[-1])["directory"])')"
python3 "$script_directory/package-linux-zip.py" "$package_directory" "$output" "$repository/elecpj/out/packages"
