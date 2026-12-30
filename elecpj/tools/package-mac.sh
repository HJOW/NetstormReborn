#!/usr/bin/env bash
# macOS(Apple Silicon) 배포 ZIP 처리다. 인수는 선택적인 저장 파일명 하나다.
# 번들 빌드 → darwin-arm64 패키지 → ad-hoc 서명(공증 없음) → ditto ZIP → 새 이름 게시 순서다.
# 저장 위치 입력·빈 값 취소·기존 파일 보존 규칙은 Windows·Linux 배포 스크립트와 같다.
# 2026-12-14 EL-11d1: AGENTS의 맥 배포판 요구를 위해 추가.
set -eu

# 실패 원인을 표준 오류로 알리고 종료한다. 사용: fail '메시지'
fail() {
    printf '%s\n' "$1" >&2
    exit 1
}

if [ "$#" -gt 1 ]; then fail '사용법: package-mac-arm64.sh [저장 ZIP 파일]'; fi
# codesign·ditto는 macOS 도구라서 저장 위치를 묻기 전에 실행 환경부터 확인한다.
if [ "$(uname -s)" != Darwin ]; then fail '맥 배포판은 macOS에서 만들어야 합니다.'; fi
if [ "$#" -eq 0 ]; then
    printf '정해 둔 배포판 폴더: %s (clean.bat이 비우는 곳)\n' "$(cd "$(dirname -- "$0")/../.." && pwd)/dist"
    printf '%s' '배포 ZIP 저장 위치와 파일명 (빈 값: 취소): '
    IFS= read -r output || output=''
else
    output="$1"
fi
case "$output" in *[![:space:]]*) ;; *) printf '%s\n' '취소했습니다.'; exit 0 ;; esac
if [ -e "$output" ] || [ -L "$output" ]; then fail '같은 이름의 파일이 있습니다.'; fi
case "$output" in /*) ;; *) output="$PWD/$output" ;; esac # 이후 단계가 작업 폴더에 의존하지 않게 절대 경로로 둔다.

# 필요한 개발·서명 도구가 있는지 빌드 전에 확인한다.
for command in node npm codesign ditto; do
    if ! command -v "$command" >/dev/null 2>&1; then fail "필요한 명령이 없습니다: $command"; fi
done
script_directory="$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)"
repository="$(CDPATH='' cd -- "$script_directory/../.." && pwd)"
npm --prefix "$repository/webpj" run build
npm --prefix "$repository/elecpj" run build
package_output="$(node "$script_directory/package.mjs" --platform darwin --arch arm64)"
printf '%s\n' "$package_output"
# 패키징 도구의 마지막 JSON 행이 완성된 배포 폴더를 가리킨다.
package_directory="$(printf '%s\n' "$package_output" | node -e 'const lines = require("node:fs").readFileSync(0, "utf8").trim().split("\n"); process.stdout.write(JSON.parse(lines[lines.length - 1]).directory)')"
case "$package_directory" in "$repository/elecpj/out/packages/"*) ;; *) fail '패키징 출력이 허용된 폴더 밖입니다.' ;; esac
case "$output" in "$package_directory"/*) fail '배포 폴더 안에는 출력 ZIP을 만들 수 없습니다.' ;; esac
application="$package_directory/Netstorm.app"
if [ ! -d "$application" ]; then fail 'Netstorm.app이 만들어지지 않았습니다.'; fi

# 글꼴·자료를 넣은 뒤에 서명해야 번들 봉인이 유지된다. '-'는 인증서 없는 ad-hoc 서명이며 공증은 하지 않는다.
codesign --force --deep --sign - "$application"
codesign --verify --deep --strict --verbose=2 "$application"

output_directory="$(dirname -- "$output")"
mkdir -p -- "$output_directory"
temporary="$(mktemp "$output_directory/.netstorm-XXXXXX")"
# 이번 실행이 만든 임시 파일만 종료 때 반납한다.
trap 'rm -f -- "$temporary"' EXIT
# ditto는 Electron 프레임워크의 심볼릭 링크와 실행 권한을 보존한다.
# 확장 속성의 AppleDouble(._) 파일이 압축 해제 뒤 번들에 섞이면 서명이 깨지므로 담지 않는다.
ditto -c -k --norsrc --noextattr "$package_directory" "$temporary"
chmod 644 "$temporary" # mktemp의 소유자 전용 권한을 배포 파일의 일반 권한으로 바꾼다.

# 완성한 ZIP만 새 이름으로 게시한다. 하드 링크가 안 되는 파일시스템은 새 파일을 독점 생성해 복사한다.
if ! ln -- "$temporary" "$output" 2>/dev/null; then
    if ! (set -C; : >"$output") 2>/dev/null; then fail '배포 ZIP을 게시하지 못했습니다(같은 이름의 파일 또는 쓰기 권한).'; fi
    if ! cat -- "$temporary" >"$output"; then
        rm -f -- "$output" # 방금 이 실행이 만든 불완전한 파일이다.
        fail '배포 ZIP 복사에 실패했습니다.'
    fi
fi
printf '배포 ZIP: %s\n' "$output"
