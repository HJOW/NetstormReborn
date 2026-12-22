#!/bin/sh
# dotnetpj 빌드에 필요한 소스·에셋·문서만 담은 소스코드 배포 ZIP을 만든다(Linux·macOS).
# 사용법: ./dotnetpj/package-source-dotnetpj.sh "/경로/NetstormReborn-dotnetpj-src.zip"
# 인수가 없으면 저장 경로를 묻고 빈 값이면 취소한다. 담을 항목은 source-package.list에서 읽는다.
# Windows의 package-source-dotnetpj.ps1과 같은 규칙이다. zip 명령(없으면 python3)이 필요하다. 2026-12-23 DN 2.395
set -eu

# 저장소 루트는 이 스크립트가 있는 dotnetpj의 부모다.
here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
root=$(dirname -- "$here")

output=${1:-}
if [ -z "$output" ]; then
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

# 제외 규칙에 맞지 않는 저장소 파일 하나를 상대 경로 그대로 배치한다.
add_file() {
    relative=$1
    case /$relative in */bin/*|*/obj/*|*/__pycache__/*|*/TestResults/*|*/.vs/*|*/.idea/*) return 0 ;; esac
    case $(printf '%s' "$relative" | tr '[:upper:]' '[:lower:]') in
        *.exe|*.dll|*.pdb|*.so|*.dylib|*.lib|*.obj|*.o|*.pyc|*.zip|*.user|*.suo|*.log|*.dmp) return 0 ;;
        assets/game-data/d/myonlinegame.fort) return 0 ;;
    esac
    mkdir -p "$stage/$(dirname -- "$relative")"
    cp "$root/$relative" "$stage/$relative"
}

# 목록의 항목을 차례로 배치한다. 지정한 것이 없으면 멈춘다. (목록은 CRLF여도 읽는다)
tr -d '\r' < "$here/source-package.list" > "$work/list"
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

# 인트로 영상이 관리 에셋에 없으면 CD 폴더의 두 파일을 에셋 자리에 담는다(원본은 읽기만 한다).
for movie in englishintro2x.smk germanintro2x.smk; do
    target=$stage/assets/game-data/MOVIE/$movie
    [ -f "$target" ] && continue
    if [ ! -f "$root/originalCD/MOVIE/$movie" ]; then
        echo "인트로 영상이 없습니다: assets/game-data/MOVIE 또는 originalCD/MOVIE 에 $movie 를 두세요." >&2; exit 1
    fi
    mkdir -p "$stage/assets/game-data/MOVIE"
    cp "$root/originalCD/MOVIE/$movie" "$target"
done

# 솔루션에서 시험 프로젝트 블록과 그 번호가 있는 설정 줄을 지운다.
sln=$stage/dotnetpj/Netstorm.sln
awk '
    NR == FNR { if ($0 ~ /^Project\(/ && $0 ~ /"tests[\\"]/) { if (match($0, /\{[0-9A-Fa-f-]+\}"[ \t\r]*$/)) { id = substr($0, RSTART, RLENGTH); sub(/".*$/, "", id); ids[id] = 1 } }; next }
    skipping { if ($0 ~ /^EndProject[ \t\r]*$/) skipping = 0; next }
    { for (id in ids) if (index($0, id)) { if ($0 ~ /^Project\(/) skipping = 1; next }; print }
' "$sln" "$sln" > "$work/sln"
cp "$work/sln" "$sln"

mkdir -p "$(dirname -- "$output")"
if command -v zip >/dev/null 2>&1; then
    (cd "$stage" && zip -q -r -X "$output" .)
else
    (cd "$stage" && python3 -m zipfile -c "$output" ./*)
fi
echo "소스코드 배포 ZIP을 만들었습니다: $output"
echo '빌드: 압축을 풀고 dotnetpj 폴더에서 dotnet build Netstorm.sln -c Release'
echo '(Windows가 아니면 libsmacker 빌드 단계는 건너뜁니다.)'
