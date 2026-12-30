#!/bin/sh
# elecpj 빌드에 필요한 소스(공유하는 webpj 소스 포함)·에셋·문서만 담은 소스코드 배포 ZIP을 만든다(Linux·macOS).
# 사용법: ./elecpj/package-source-elecpj.sh "/경로/NetstormReborn-elecpj-src.zip"
# 인수가 없으면 저장 경로를 묻고 빈 값이면 취소한다. 담을 항목은 source-package.list에서 읽는다.
# Windows의 package-source-elecpj.ps1과 같은 규칙이다. zip 명령(없으면 python3)이 필요하다. 2026-12-23 WB04-E2942(EL-SRCPKG-1)
set -eu

# 저장소 루트는 이 스크립트가 있는 elecpj의 부모다.
here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
root=$(dirname -- "$here")

output=${1:-}
if [ "$#" -lt 1 ]; then
    printf '정해 둔 배포판 폴더: %s (clean.bat이 비우는 곳)\n' "$(cd "$(dirname -- "$0")/.." && pwd)/dist"
    printf '소스코드 배포 ZIP을 저장할 파일 경로 (빈 값이면 취소): '
    IFS= read -r output || output=''
fi
if [ -z "$output" ]; then echo '취소했습니다.'; exit 0; fi
case $output in /*) ;; *) output=$(pwd)/$output ;; esac
if [ -e "$output" ]; then echo "이미 있는 파일은 덮어쓰지 않습니다: $output" >&2; exit 1; fi

# 임시 폴더에 배치한 뒤 압축하고, 끝나면 임시 폴더만 지운다.
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
stage=$work/stage
mkdir -p "$stage"

# 제외 규칙에 맞지 않는 저장소 파일 하나를 지정한 상대 경로(둘째 인수, 생략하면 같은 경로)로 배치한다.
add_file() {
    source_path=$1
    relative=${2:-$1}
    case /$relative in */node_modules/*|*/dist/*|*/out/*|*/__pycache__/*|*/test-results/*|*/playwright-report/*|*/.vs/*|*/.idea/*) return 0 ;; esac
    case $(printf '%s' "$relative" | tr '[:upper:]' '[:lower:]') in
        *.exe|*.dll|*.pdb|*.so|*.dylib|*.lib|*.obj|*.o|*.pyc|*.zip|*.user|*.suo|*.log|*.dmp) return 0 ;;
    esac
    case $relative in
        webpj/www/index.html|webpj/www/debug.html|webpj/www/app.webmanifest|webpj/www/service-worker.js|webpj/www/icons/*|assets/original-maps/d/MyOnlineGame.fort) return 0 ;;
    esac
    mkdir -p "$stage/$(dirname -- "$relative")"
    cp "$root/$source_path" "$stage/$relative"
}

# 목록의 항목을 차례로 배치한다. 지정한 것이 없으면 멈춘다. (목록은 CRLF여도 읽는다)
tr -d '\r' < "$here/source-package.list" > "$work/list"
# 포함 목록의 줄(종류, 경로, 이름 무늬)을 읽어 소스 배포판에 담을 파일을 복사한다.
while read -r kind path pattern; do
    case $kind in ''|'#'*) continue ;; esac
    if [ ! -e "$root/$path" ]; then echo "목록의 항목이 저장소에 없습니다: $path" >&2; exit 1; fi
    case $kind in
        file) add_file "$path" ;;
        dir) (cd "$root" && find "$path" -type f) > "$work/found"
             # 폴더 아래 파일을 하나씩 배치한다.
             while IFS= read -r found; do add_file "$found"; done < "$work/found" ;;
        match) (cd "$root" && find "$path" -maxdepth 1 -type f -name "$pattern") > "$work/found"
             # 무늬에 맞는 파일을 하나씩 배치한다.
             while IFS= read -r found; do add_file "$found"; done < "$work/found" ;;
        *) echo "알 수 없는 목록 종류입니다: $kind" >&2; exit 1 ;;
    esac
done < "$work/list"

# 원본 지도·서버 목록의 사본을 같은 자리에 담는다. 사본이 없을 때만 원본 폴더를 읽는다(원본은 읽기만 한다).
maps=assets/original-maps/d
[ -d "$root/$maps" ] || maps=originals/d
if [ ! -f "$root/$maps/!rootservers.dat" ]; then
    echo '원본 지도 폴더가 없습니다: assets/original-maps/d 에 !rootservers.dat와 지도를 두세요.' >&2; exit 1
fi
(cd "$root/$maps" && find . -maxdepth 1 -type f) > "$work/found"
# 폴더 바로 아래의 지도·언어 파일과 서버 목록만 고른다.
while IFS= read -r found; do
    name=${found#./}
    case $(printf '%s' "$name" | tr '[:upper:]' '[:lower:]') in
        '!rootservers.dat'|*.fort|*.english|*.korean|*.japanese|*.german|*.french|*.spanish) add_file "$maps/$name" "assets/original-maps/d/$name" ;;
    esac
done < "$work/found"

mkdir -p "$(dirname -- "$output")"
if command -v zip >/dev/null 2>&1; then
    (cd "$stage" && zip -q -r -X "$output" .)
else
    (cd "$stage" && python3 -m zipfile -c "$output" ./*)
fi
echo "소스코드 배포 ZIP을 만들었습니다: $output"
echo '빌드: 압축을 풀고  npm --prefix webpj ci  →  npm --prefix elecpj ci  →  npm --prefix elecpj run build'
echo '배포판: elecpj/package-linux-*.sh, elecpj/package-mac-arm64.sh (Windows는 elecpj\package-windows-*.bat)'
