#!/bin/sh
# Linux용 영상 디코더(libNetstormSmacker.so)와 모드 스크립트 엔진(libNetstormScript.so)을 만든다.
# 사용법: ./dotnetpj/build-native.sh <출력 폴더> [Release|Debug]. Netstorm.Game을 Linux에서 빌드하면 자동으로 부른다.
# CMake와 C/C++ 컴파일러가 없으면 알림만 남기고 성공으로 끝난다. 이때 게임은 인트로 영상과 모드 없이 실행된다.
# Windows의 build-smacker.ps1·build-script.ps1과 같은 원천을 쓴다. 2026-12-27 R10-08·09(2.489)에서 추가했다.
set -eu

# 저장소 루트와 출력 위치다.
here=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
root=$(dirname -- "$here")
output=${1:?출력 폴더가 필요합니다}
configuration=${2:-Release}
mkdir -p "$output"
output=$(CDPATH= cd -- "$output" && pwd)

# 필요한 도구가 하나라도 없으면 빌드를 막지 않고 알린다.
for tool in cmake cc c++; do
    if ! command -v "$tool" >/dev/null 2>&1; then
        echo "build-native.sh: $tool 이 없어 영상 디코더와 모드 엔진을 만들지 않습니다(cmake, gcc, g++ 필요)."
        exit 0
    fi
done

# 한 CMake 원천에서 이름의 공유 라이브러리를 만들어 출력 폴더로 옮긴다.
build() {
    cmake -S "$1" -B "$output/cmake-$2" -DCMAKE_BUILD_TYPE="$configuration"
    cmake --build "$output/cmake-$2" --target "$2"
    cp "$output/cmake-$2/lib$2.so" "$output/lib$2.so"
}
build "$root/cpppj/third_party/libsmacker" NetstormSmacker
build "$here/native/script" NetstormScript
