#!/usr/bin/env bash
# NetStorm 11.01 Linux 실행 도우미. Linux 배포 ZIP의 Netstorm 실행 파일 옆에 들어간다.
# 사용: ./run-netstorm.sh [게임 인수]. 게임을 그대로 실행하고, 실패했는데 Chromium 샌드박스를 쓸 수 없는 환경이면
# 필요한 조치를 알린다. 샌드박스를 끄거나(--no-sandbox) 관리자 권한 명령을 대신 실행하지 않는다.
# 2026-12-14 EL-11c3a: ZIP은 chrome-sandbox의 root 소유권을 담을 수 없어 추가.
# 2026-12-22 EL-11-08: Chromium은 샌드박스 도우미 경로를 공백에서 잘라 실행한다. 게임 폴더 경로에 공백이 있으면
# 제자리의 chrome-sandbox는 권한을 설정해도 동작하지 않아, 공백 없는 시스템 경로에 설치한 도우미를 쓰는 방법을 추가.

directory="$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)"
# 게임 폴더에 함께 배포되는 샌드박스 도우미다. 이 파일이 있으면 Chromium은 항상 이것을 먼저 고른다.
sandbox="$directory/chrome-sandbox"
# 게임 폴더 경로에 공백이 있을 때 사용자가 도우미를 설치하는 공백 없는 시스템 경로다.
system_sandbox=/usr/local/lib/netstorm/chrome-sandbox

# 게임 폴더의 도우미를 사용자가 안내대로 치웠고 시스템 도우미가 있으면 Chromium에 그 위치를 알린다.
# 사용자가 CHROME_DEVEL_SANDBOX 를 직접 지정했으면 그 값을 바꾸지 않는다.
if [ ! -e "$sandbox" ] && [ -z "${CHROME_DEVEL_SANDBOX:-}" ] && [ -u "$system_sandbox" ]; then
    export CHROME_DEVEL_SANDBOX="$system_sandbox"
fi

"$directory/Netstorm" "$@"
status=$?
if [ "$status" -eq 0 ]; then exit 0; fi

# 인수로 받은 도우미가 root 소유의 setuid 파일이면 성공이다.
helper_ready() {
    [ -u "$1" ] && [ "$(stat -c %u -- "$1" 2>/dev/null)" = 0 ]
}

# 비특권 사용자 이름공간을 실제로 만들 수 있으면 샌드박스 설정이 원인이 아니다.
if command -v unshare >/dev/null 2>&1 && unshare --user --map-root-user true >/dev/null 2>&1; then exit "$status"; fi
# 시스템 도우미를 이미 쓰고 있으면 샌드박스 설정이 원인이 아니다.
if [ ! -e "$sandbox" ] && helper_ready "$system_sandbox"; then exit "$status"; fi

case "$directory" in
*' '*)
    # 게임 폴더의 도우미를 이미 치운 뒤라면 치운 파일을 설치 원본으로 안내한다.
    source_sandbox="$sandbox"
    if [ ! -e "$sandbox" ]; then source_sandbox="$sandbox.unused"; fi
    cat >&2 <<EOF

NetStorm 이 종료코드 $status 로 끝났습니다. 이 시스템에서는 비특권 사용자 이름공간을 만들 수 없어
Chromium 샌드박스 도우미가 필요한데, 게임 폴더 경로에 공백이 있으면 이 도우미가 실행되지 않습니다.
아래 둘 중 하나를 하십시오.
 1) 게임 폴더를 공백이 없는 경로로 옮긴 뒤 run-netstorm.sh 를 다시 실행하고 안내를 따릅니다.
 2) 폴더를 그대로 두려면 아래 명령으로 도우미를 시스템 경로에 설치한 뒤 run-netstorm.sh 로 다시 시작합니다.
    (압축을 다시 풀면 다시 해야 합니다. 도우미를 지우려면: sudo rm $system_sandbox)

NetStorm exited with status $status. Unprivileged user namespaces are not available on this system, and the
Chromium sandbox helper cannot run from a folder whose path contains a space. Do one of the following.
 1) Move the game folder to a path without spaces, run run-netstorm.sh again and follow the instructions.
 2) To keep the folder, install the helper to a system path with the command(s) below, then start with
    run-netstorm.sh again. (Repeat after extracting again. To remove it: sudo rm $system_sandbox)

  sudo install -D -o root -g root -m 4755 '$source_sandbox' $system_sandbox
EOF
    if [ -e "$sandbox" ]; then printf "  mv '%s' '%s.unused'\n" "$sandbox" "$sandbox" >&2; fi
    printf '\n' >&2
    ;;
*)
    # root 소유의 setuid 도우미가 이미 있으면 샌드박스 설정이 원인이 아니다.
    if helper_ready "$sandbox"; then exit "$status"; fi
    cat >&2 <<EOF

NetStorm 이 종료코드 $status 로 끝났습니다. 이 시스템에서는 비특권 사용자 이름공간을 만들 수 없어
Chromium 샌드박스 도우미에 관리자 권한 설정이 필요할 수 있습니다. 아래 두 명령을 한 번 실행한 뒤 다시 시작하십시오.
(압축을 다시 풀면 다시 설정해야 합니다. nosuid 로 마운트한 위치에서는 동작하지 않습니다.)

NetStorm exited with status $status. Unprivileged user namespaces are not available on this system, so the
Chromium sandbox helper may need to be owned by root. Run these two commands once, then start the game again.
(Repeat after extracting again. This does not work on a filesystem mounted nosuid.)

  sudo chown root:root '$sandbox'
  sudo chmod 4755 '$sandbox'

EOF
    ;;
esac
exit "$status"
