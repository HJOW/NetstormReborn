#!/usr/bin/env bash
# Linux ARM64 배포 ZIP을 만든다. 인수가 없으면 저장 위치를 묻는다.
set -eu
exec bash "$(dirname -- "$0")/tools/package-linux.sh" arm64 "$@"
