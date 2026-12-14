#!/usr/bin/env bash
# macOS(Apple Silicon) 배포 ZIP을 만든다. 인수가 없으면 저장 위치를 묻는다.
# 사용: ./elecpj/package-mac-arm64.sh [저장 ZIP 파일] (macOS에서 실행)
# 2026-12-14 EL-11d1: 맥 대상 배포 스크립트가 없어 추가.
set -eu
exec bash "$(dirname -- "$0")/tools/package-mac.sh" "$@"
