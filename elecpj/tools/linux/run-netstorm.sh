#!/usr/bin/env bash
# NetStorm 11.01 Linux 실행 도우미. Linux 배포 ZIP의 Netstorm 실행 파일 옆에 들어간다.
# 사용: ./run-netstorm.sh [게임 인수]. 게임을 그대로 실행하고, 실패했는데 Chromium 샌드박스를 쓸 수 없는 환경이면
# 필요한 조치를 알린다. 샌드박스를 끄거나(--no-sandbox) 관리자 권한 명령을 대신 실행하지 않는다.
# 2026-12-14 EL-11c3a: ZIP은 chrome-sandbox의 root 소유권을 담을 수 없어 추가.

directory="$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)"
"$directory/Netstorm" "$@"
status=$?
if [ "$status" -eq 0 ]; then exit 0; fi

sandbox="$directory/chrome-sandbox"
# root 소유의 setuid 도우미가 이미 있으면 샌드박스 설정이 원인이 아니다.
if [ -u "$sandbox" ] && [ "$(stat -c %u -- "$sandbox" 2>/dev/null)" = 0 ]; then exit "$status"; fi
# 비특권 사용자 이름공간을 실제로 만들 수 있어도 샌드박스 설정이 원인이 아니다.
if command -v unshare >/dev/null 2>&1 && unshare --user --map-root-user true >/dev/null 2>&1; then exit "$status"; fi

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
exit "$status"
