#!/usr/bin/env bash
# 게임 없이 로컬 서버만 실행한다. 설치된 Node.js(22.13 이상 또는 24 이상)가 필요하다.
# 사용: ./run-server.sh [--port 6800] [--broadcast-port 8998] [--user-data 폴더]   끝내기: stop 입력 또는 Ctrl+C
# 배포 ZIP에서는 게임 실행 파일(맥은 Netstorm.app) 옆에, 저장소와 소스코드 배포판에서는 elecpj/server 안에 있다. (2026-12-25 E3014, EL-15-06)
directory="$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)"
script="$directory/netstorm-server.cjs"
# 리눅스 배포판, 맥 앱 묶음 순서로 배포 위치를 먼저 고른다.
for candidate in "$directory/resources/app/server/netstorm-server.cjs" "$directory/Netstorm.app/Contents/Resources/app/server/netstorm-server.cjs"; do
    if [ -f "$candidate" ]; then script="$candidate"; break; fi
done
if ! command -v node >/dev/null 2>&1; then
    echo 'Node.js를 찾지 못했습니다. https://nodejs.org 에서 설치한 뒤 다시 실행하십시오.' >&2
    echo 'Node.js was not found. Install it from https://nodejs.org and run this file again.' >&2
    exit 1
fi
exec node "$script" "$@"
