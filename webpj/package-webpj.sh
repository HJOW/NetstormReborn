#!/bin/sh
# webpj 배포 ZIP을 만든다(Linux·macOS). 담는 것은 webpj/www 전체(또는 축소판)와 허가문·실행 안내뿐이며 elecpj 코드는 들어가지 않는다.
# 사용법: ./webpj/package-webpj.sh ["/경로/NetstormWeb.zip" [full|slim]]
# 저장 파일명과 범위를 생략하면 입력받고 빈 값이면 취소한다. 축소판은 번들에 묶인 낱개 js와 debug.html을 뺀다.
# Windows의 package-webpj.ps1과 같은 규칙이며 zip 명령(없으면 python3)이 필요하다. 2026-12-23 WB04-E2941(WB-ZIPPKG-1)
set -eu

# 프로젝트 폴더와 저장소 루트, 배포 대상 정적 폴더다.
here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
root=$(dirname -- "$here")
web=$here/www

output=${1:-}
if [ "$#" -lt 1 ]; then
    printf '정해 둔 배포판 폴더: %s (clean.bat이 비우는 곳)\n' "$(cd "$(dirname -- "$0")/.." && pwd)/dist"
    printf '배포 ZIP을 저장할 파일 경로 (빈 값이면 취소): '
    IFS= read -r output || output=''
fi
if [ -z "$output" ]; then echo '취소했습니다.'; exit 0; fi
mode=${2:-}
if [ "$#" -lt 2 ]; then
    printf '배포 범위: 1) 전체  2) 축소(번들하지 않은 js와 debug.html 제외) (빈 값: 취소): '
    IFS= read -r mode || mode=''
fi
if [ -z "$mode" ]; then echo '취소했습니다.'; exit 0; fi
case $mode in
    1|full|전체) slim=0; label=전체 ;;
    2|slim|축소) slim=1; label=축소 ;;
    *) echo "배포 범위는 1(full, 전체) 또는 2(slim, 축소)입니다: $mode" >&2; exit 1 ;;
esac
case $output in /*) ;; *) output=$(pwd)/$output ;; esac
if [ -e "$output" ]; then echo "이미 있는 파일은 덮어쓰지 않습니다: $output" >&2; exit 1; fi

# 번들이 낡았으면 다시 만든다. node 또는 의존성이 없으면 저장소의 번들을 그대로 쓴다.
if command -v node >/dev/null 2>&1 && [ -d "$here/node_modules" ]; then
    node "$here/tools/ensure-bundle.js"
else
    echo 'node 또는 webpj/node_modules가 없어 저장소의 번들을 그대로 담습니다.'
fi
if [ ! -f "$web/dist/netstorm.bundle.js" ]; then echo 'www/dist/netstorm.bundle.js가 없습니다. webpj에서 npm run build를 먼저 실행하십시오.' >&2; exit 1; fi
if [ -n "$(find "$web" -type l)" ]; then echo '배포 자료에 링크 파일이 있습니다.' >&2; exit 1; fi

# 임시 폴더에 배치한 뒤 압축하고 끝나면 임시 폴더만 지운다.
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
stage=$work/stage
mkdir -p "$stage"

(cd "$web" && find . -type f) | sed 's|^\./||' > "$work/list"
count=0
# 웹 루트의 파일을 하나씩 배치한다. 축소판은 debug.html과 번들 밖의 js/mjs를 건너뛴다.
while IFS= read -r relative; do
    if [ "$slim" = 1 ]; then
        case $relative in
            debug.html) continue ;;
            dist/*|service-worker.js) ;; # 서비스 워커는 번들에 묶이지 않으므로 남긴다. (2026-12-31 E3081)
            *.js|*.mjs) continue ;;
        esac
    fi
    mkdir -p "$stage/$(dirname -- "$relative")"
    cp "$web/$relative" "$stage/$relative"
    count=$((count + 1))
done < "$work/list"

cp "$root/LICENSE" "$stage/LICENSE-Netstorm.txt"
{
    printf '\357\273\277'
    printf 'NetStorm 11.01 웹 판 (%s 배포본)\n\n' "$label"
    printf '이 폴더를 정적 웹 서버의 문서 루트로 삼고 index.html을 엽니다. 파일을 직접 더블클릭(file://)하면 자료를 읽지 못합니다.\n'
    printf '예: 이 폴더에서  python3 -m http.server 9803  또는  npx http-server -p 9803  을 실행하고 http://localhost:9803/ 을 엽니다.\n'
    printf '저장과 설정은 브라우저의 localStorage에 남습니다.\n'
    printf 'https:// 또는 localhost로 열면 앱으로 설치할 수 있고, 한 번 연 뒤에는 네트워크 없이도 실행됩니다. dist/homepage.js 말고 다른 파일은 고치지 마십시오.\n\n'
    printf 'Serve this folder with any static web server and open index.html (file:// does not work).\n'
} > "$stage/README-배포.txt"

mkdir -p "$(dirname -- "$output")"
if command -v zip >/dev/null 2>&1; then
    (cd "$stage" && zip -q -r -X "$output" .)
else
    (cd "$stage" && python3 -m zipfile -c "$output" ./*)
fi
echo "배포 ZIP: $output  (웹 파일 ${count}개)"
