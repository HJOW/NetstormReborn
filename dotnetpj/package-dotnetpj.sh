#!/bin/sh
# dotnetpj Linux(x86-64) 배포판 압축파일(tar.gz)을 만든다.
# 사용법: ./dotnetpj/package-dotnetpj.sh "/경로/NetstormReborn-dotnetpj-linux-x64.tar.gz"
# 인수가 없으면 저장 경로를 묻고 빈 값이면 취소한다. 받는 사람이 .NET 10 런타임을 미리 설치하는 프레임워크 종속 배포다.
# Windows의 package-dotnetpj.ps1에 대응한다. 2026-12-27 R10-01(2.489)에서 추가했다.
set -eu

# 저장소 루트는 이 스크립트가 있는 dotnetpj의 부모다.
here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
root=$(dirname -- "$here")

output=${1:-}
if [ -z "$output" ]; then
    printf '정해 둔 배포판 폴더: %s (clean.bat이 비우는 곳)\n' "$(cd "$(dirname -- "$0")/.." && pwd)/dist"
    printf '배포판 tar.gz를 저장할 파일 경로 (빈 값이면 취소): '
    IFS= read -r output || output=''
fi
if [ -z "$output" ]; then echo '취소했습니다.'; exit 0; fi
case $output in /*) ;; *) output=$(pwd)/$output ;; esac
case $output in *.tar.gz|*.tgz) ;; *) output=$output.tar.gz ;; esac
if [ -e "$output" ]; then echo "이미 있는 파일은 덮어쓰지 않습니다: $output" >&2; exit 1; fi

# 임시 폴더에 게시하고, 끝나면 임시 폴더만 지운다.
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
stage=$work/NetstormReborn
dotnet publish "$here/src/Netstorm.Game/Netstorm.Game.csproj" -c Release -r linux-x64 --self-contained false -o "$stage"
find "$stage" -name '*.pdb' -delete
chmod 755 "$stage/Netstorm"

# 모드 개발 문서와 예제, 라이선스를 더한다.
cp -R "$root/moddev" "$stage/moddev"
mkdir -p "$stage/licenses"
cp "$here"/licenses/* "$stage/licenses/"
packages=${NUGET_PACKAGES:-$HOME/.nuget/packages}
notices=$stage/licenses/THIRD_PARTY_NOTICES.txt
{
    echo 'NetStorm Reborn uses the following NuGet packages. Other notices are in fonts/, third-party/, sources/ and modding/v0/.'
    echo 'Galmuri11 and Noto Sans JP: SIL Open Font License 1.1 (fonts/*-License.txt, fonts/*-LICENSE.txt).'
} > "$notices"
# 게시한 의존 목록의 패키지마다 이름·버전·라이선스를 적고, 라이선스 파일이 있으면 함께 넣는다.
sed -n 's/^ *"\([A-Za-z0-9_.]*\)\/\([0-9][^"]*\)": {.*/\1 \2/p' "$stage/Netstorm.deps.json" | sort -u | while read -r name version; do
    folder=$packages/$(printf '%s/%s' "$name" "$version" | tr '[:upper:]' '[:lower:]')
    if [ ! -d "$folder" ]; then continue; fi
    license=$(sed -n 's/.*<license[^>]*>\([^<]*\)<\/license>.*/\1/p' "$folder"/*.nuspec | head -n 1)
    echo "$name $version: ${license:-see the package page}" >> "$notices"
    find "$folder" -maxdepth 2 -iname 'license*' -type f | while read -r file; do cp "$file" "$stage/licenses/$name-$(basename "$file")"; done
done

cat > "$stage/README.txt" <<'TEXT'
NetStorm Reborn (dotnetpj) - Linux x86-64

[한국어]
1. .NET 10 런타임을 설치합니다. https://dotnet.microsoft.com/download/dotnet/10.0
2. 압축을 풀고 터미널에서 ./Netstorm 을 실행합니다.
- 필요한 시스템 라이브러리: Vulkan(libvulkan.so.1) 또는 OpenGL, FreeType(libfreetype.so.6), PulseAudio·PipeWire·ALSA 가운데 하나.
- 저장과 설정, 로그는 ~/.netstorm 에 만들어집니다.
- 모드 파일을 고르는 창은 zenity 나 kdialog 를 씁니다.
- 로컬 멀티플레이 서버를 이 컴퓨터에서 열려면 Node.js 22.13 이상이 필요합니다(https://nodejs.org). 다른 컴퓨터가 연 서버에 들어갈 때는 필요 없습니다.

[English]
1. Install the .NET 10 runtime. https://dotnet.microsoft.com/download/dotnet/10.0
2. Extract the archive and run ./Netstorm in a terminal.
- System libraries: Vulkan (libvulkan.so.1) or OpenGL, FreeType (libfreetype.so.6), and PulseAudio, PipeWire or ALSA.
- Saves, settings and logs go to ~/.netstorm.
- The mod file dialog uses zenity or kdialog.
- Opening a local multiplayer server on this computer needs Node.js 22.13 or later (https://nodejs.org). Joining a server on another computer does not.

https://github.com/HJOW/NetstormReborn
TEXT

# 있어야 하는 파일이 빠졌으면 압축하지 않는다.
for name in Netstorm Netstorm.dll game-data/d fonts/NotoSansJP-License.txt; do
    if [ ! -e "$stage/$name" ]; then echo "게시 결과에 $name 이 없습니다" >&2; exit 1; fi
done
# 네이티브 라이브러리가 빠졌으면 어떤 기능이 꺼지는지 알린다.
for name in libNetstormSmacker.so libNetstormScript.so; do
    if [ ! -e "$stage/$name" ]; then echo "주의: $name 이 없어 이 배포판에서는 해당 기능(인트로 영상 또는 모드)이 꺼집니다."; fi
done
if [ ! -e "$stage/lan-server/app/dist/root-host.cjs" ]; then echo '주의: 서버 묶음이 없어 이 배포판에서는 로컬 멀티플레이 서버를 열 수 없습니다. npm --prefix elecpj run build:host 뒤 다시 만드세요.'; fi
mkdir -p "$(dirname -- "$output")"
tar -C "$work" -czf "$output" NetstormReborn
echo "만들었습니다: $output"
