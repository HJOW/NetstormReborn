# Linux x64 배포·샌드박스·창 검증 — WB04-E2351

사용자 요청으로 EV-10(EL-11-03~05)을 진행했다. Debian의 기본 Wayland 시작에서 발견한 숨겨진 창 문제를 수정하고 새 ZIP의 메뉴·1-1·저장·종료를 다시 확인했다. **EL-11-03~05는 완료**이며, setuid 샌드박스와 공백 경로의 조합은 새 EL-11-08로 남긴다. Linux ARM64 실기기 실행(EL-11-02)은 이번 x86-64 결과로 완료하지 않는다.

## 환경과 보호

- 호스트 `vm-debian-codex`, Debian 13.8 x86-64, 커널 `6.12.121+deb13-amd64`, KDE KWin 6.3.6/Wayland와 XWayland(`DISPLAY=:2`). AGENTS.md의 실제 창 실행 확인 예외 호스트다.
- 기준 커밋 `106b24674`, Node v26.15.0, npm 12.2.3, 고정 Electron 45.5.0/Chromium 156.0.8078.109. `npm --prefix elecpj ci`로 잠금 파일의 개발 의존성을 설치했다.
- 모든 게임 저장은 `extracted/e2351-linux/` 아래 각 실행의 별도 `NETSTORM_USER_DATA`다. 원본/CD·기존 fixture·실제 사용자 저장·AGENTS.md·공통 및 DN 인계는 변경하지 않았다. `webpj/www`와 웹 번들도 변경하지 않았다.
- 실제 창 검사는 순차 실행했다. 조사 자료·ZIP·스크린샷은 `extracted/`의 Git 제외를 유지한다.

## 새 ZIP과 권한 — EL-11-03

루트에서 다음 명령을 실제 실행했다. 두 프로젝트 운영 빌드, 패키지 검증, ZIP 작성이 성공했다.

```bash
./elecpj/package-linux-x64.sh "$PWD/extracted/e2351-linux/Netstorm Linux x64 fixed.zip"
```

| 항목 | 결과 |
| --- | --- |
| ZIP | 280,399,793바이트, 2,663항목, CRC 검사 오류 없음 |
| SHA-256 | `5a24b9ae538ec155a10f887200d214a46d761ea0c0d9c795c2fa34c5689a68e5` |
| 실행 권한 | `Netstorm`·`chrome-sandbox`·`run-netstorm.sh` 모두 ZIP 및 실제 `unzip` 압축 해제 뒤 0755 |
| ZIP 작성기 검사 | `test_package_linux_zip.py` 4/4, 심볼릭 링크 거부 검사도 실제 실행 |
| 실행 도우미 검사 | `test_linux_launcher.py` 3/3 |
| 입력/보존 | 빈 입력 취소 0, 기존 ZIP 거부 1·기존 파일 불변, sh 구문 검사 통과 |

최종 ZIP은 `fixed`와 `fixed 공백` 두 새 폴더에 압축 해제했다. 설정된 root 소유권이나 setuid 비트는 ZIP에 넣지 않았다. 자료 509개·외장 글꼴·배포 고지는 기존 `verifyPackage` 검사도 통과했다.

## 기본 Wayland 창 문제와 수정

첫 실행은 IDE에서 상속된 `ELECTRON_RUN_AS_NODE=1` 때문에 종료 9(`bad option: --remote-debugging-port`)였다. 배포 검사 도구 두 곳에서 이 변수와 `NODE_OPTIONS`를 게임 환경에서 제거했다.

그 뒤 기본 Wayland 실행의 렌더러는 `clickToStart`와 모드 저장소 준비까지 도달했지만 창은 숨겨져 있었다. 첫 그리기를 기다리는 Playwright 검사도 90초 후 실패했다. 메인 프로세스 독립 관측에서 `BrowserWindow.isVisible()=false`, `show()` 뒤 `true`와 실제 클릭 후 `mainMenu`를 확인했다. X11 실행은 같은 이전 ZIP에서도 통과했다.

`startup-display.js`에 첫 표시 사건을 결합했다. 기존 `ready-to-show`와 Linux의 첫 `did-finish-load` 중 먼저 온 사건에서 한 번만 표시하고 기존 콘텐츠 크기 복원을 실행한다. 뒤늦은 사건·문서 재적재는 다시 창을 활성화하지 않으며, 닫힌 창과 Windows의 기존 표시 순서를 보존한다. 해당 사건 순서·수명 검사 3개를 기존 2개에 보탰다.

수정 파일을 복사한 조사 실행 뒤, **최종 판단은 새로 빌드한 위 ZIP의 압축 해제본으로 재검사**했다. 기본 Wayland/공백 경로에서 실제 한국어 메뉴·1-1 브리핑/진입·`soundVolume=3` 파일 저장·종료 0, 렌더러 Node API 없음, HTTP(S) 자료 요청 0, JS/콘솔 오류 0이다. DRM 장치 탐색의 Chromium stderr 진단은 남지만 실제 창 표시와 진행은 성공했다. 물리 GPU 품질·음향 청취·자연 승리는 이번 검사 범위가 아니다.

## 실제 이름공간 제한과 복구 — EL-11-04

호스트 sysctl이나 sudo 권한을 변경하지 않았다. `newuidmap/newgidmap`과 미리 할당된 subordinate ID를 사용해 **시험용 사용자 이름공간**을 만들었다. 이 안에서 root는 호스트 UID 100000, 일반 사용자는 원래 호스트 UID 1000으로 매핑한다.

```bash
unshare --user \
  --map-users 0:100000:1 --map-users 1000:1000:1 \
  --map-groups 0:100000:1 --map-groups 1000:1000:1 \
  --setuid 0 --setgid 0 \
  python3 extracted/e2351-linux/fixed-restricted.py
```

하네스는 자기 이름공간의 `/proc/sys/user/max_user_namespaces`만 0으로 설정한다. 실제 게임과 `unshare`는 `setpriv --reuid 1000 --regid 1000 --clear-groups`로 권한을 내린다. 이 설정은 시험 이름공간의 자식에만 적용되며 호스트 값은 전후 모두 15325다.

1. 실제 `unshare --user --map-root-user true`는 종료 1/`No space left on device`다.
2. root 소유가 아닌 0755 `chrome-sandbox`로 실제 게임을 실행하면 Chromium이 중단한다. `run-netstorm.sh`가 종료 **133**을 보존하고 한·영 안내와 해당 압축 해제 경로의 `sudo chown root:root`·`sudo chmod 4755`를 출력한다.
3. 하네스가 같은 시험 이름공간의 root로 안내된 두 소유권·권한 조치를 실제 적용한다. 그 이름공간에서 도우미는 UID 0/4755다. sudo를 대신 실행하거나 호스트 root를 얻지 않는다.
4. 같은 제한과 비특권 UID에서 **최종 ZIP의 실행 도우미로 기본 Wayland 메뉴·1-1·파일 저장·종료 0**을 확인했다. 실제 렌더러의 `/proc`는 `Seccomp=2`, `NoNewPrivs=1`, 별도 PID 이름공간을 보였다. `--no-sandbox`를 전달하지 않았으며 렌더러에도 해당 인수가 없다.
5. 종료 후 도우미 소유권·권한을 원래 UID/GID 1000/0755로 복원했다.

이 결과는 실제 커널에서 제한된 시험 이름공간의 검증이며, 모든 배포판의 AppArmor·SELinux·nosuid 정책을 대신 검증하지 않는다.

## 실제 창 아이콘 — EL-11-05

최종 ZIP의 X11/XWayland 창에서 `_NET_WM_PID`의 실제 실행 파일(`/proc/PID/exe`)과 검사 부모의 PID 계보를 확인한 다음 `_NET_WM_ICON`을 읽었다. **32×32 ARGB는 원본 `favicon.ico`와 차이 0픽셀**이다. Spectacle로 운영체제 장식을 포함한 창을 캡처했고, 제목 표시줄의 원본 아이콘을 육안 확인했다. 기본 Wayland의 별도 실제 장식 캡처에서도 같은 아이콘을 확인했다.

수집 초안은 창 관리자 등록 시점과 Chromium이 다시 쓴 argv 때문에 실패했다. 창 등록을 제한 시간 내 기다리고 argv 대신 `/proc/PID/exe`로 선택하도록 교정했다. 실패한 도우미 실행의 게임 자식이 남지 않도록 배포 검사에는 전용 프로세스 그룹 정리도 추가했다.

재현 도구는 `elecpj/tools/linux-window-icon.py`다. `xprop`·Spectacle·Python Pillow를 쓰며 이미 실행 중인 자기 검사 창만 관찰한다. 게임 배포판에는 넣지 않는다.

```bash
NETSTORM_TEST_LANGUAGE=korean NETSTORM_TEST_LINUX_LAUNCHER=1 \
NETSTORM_TEST_LINUX_X11=1 NETSTORM_TEST_LINUX_ICON=1 \
node elecpj/tools/smoke-package.mjs \
  "$PWD/extracted/e2351-linux/fixed 공백" \
  "$PWD/extracted/e2351-linux/새-x11-결과"
```

## 남은 공백 경로 제한 — EL-11-08

이름공간이 가능하면 한글·공백 경로에서도 위 검사가 성공했다. **이름공간을 막고 root/4755 도우미를 사용하는 경우**, 공백이 있는 도우미 경로가 첫 공백에서 잘려 `LaunchProcess: failed to execvp`·종료 133이 발생했다. 동일 ZIP을 공백 없는 경로로 압축 해제하면 권한 설정 뒤 정상 실행된다. 인용한 `CHROME_DEVEL_SANDBOX`만 지정하는 조사도 실패했다.

같은 증상은 [Electron 이슈 #44414](https://github.com/electron/electron/issues/44414)에 보고돼 있다. [Chromium 구현](https://chromium.googlesource.com/chromium/src/+/464aa0583bd49069e60cec7f24b2f78cb5b19212/sandbox/linux/suid/client/setuid_sandbox_host.cc)은 실행 파일 옆 도우미를 우선 선택하고 해당 경로를 `PrependWrapper`로 넘긴다. 이번 작업에서 Electron 런타임을 패치하거나 샌드박스를 끄지는 않았다. 현재 사용법은 **setuid 도우미가 필요한 환경에서는 공백 없는 폴더에 압축 해제**하는 것이다. 경로 제약을 없애는 안전한 해결과 실제 재검사는 EL-11-08이다.

## 검사와 자료

- 집중·연관 Node 검사 16/16(창 시작5·크기·구조·패키징/고지), Python 7/7, Electron lint, `port-map --check`(228행 원천 일치), `boundaries --check`(56파일·28곳/15파일), sh 구문·`git diff --check` 통과.
- `launchPackagedTest`도 IDE 환경변수 제거 상태로 별도 실행해 모드 저장소 준비·렌더러 Node API 부재·정상 닫기를 확인했다(`session-helper-report.json`).
- 웹·Electron 빌드는 두 ZIP 생성에서 각각 통과했다. 웹 소스·추적 번들은 Git 차이 없음이다. 이번은 비회귀 작업 **1단위**이며 전체 회귀를 수행하거나 정기 결과로 합산하지 않는다. E2350 뒤 Electron 1/3, E2349 뒤 웹 Node26 1/4, E2341 뒤 Node22 6/8이다.
- 최종 자료: `extracted/e2351-linux/package-fixed.log`, `zip-fixed-report.json`, `fixed-wayland/report.json`, `fixed-wayland/decorated-window.png`, `fixed-x11-icons/report.json`, `fixed-x11-icons/icons/`, `fixed-restricted-report.json`, `fixed-restricted-recovery/report.json`, `focused-final.log`, `python-tests.log`, `lint-final.log`, `port-map.log`, `boundaries.log`.
- 초기 실패와 조사 자료: 같은 상위 폴더의 `baseline*`, `x11-icons*`, `wayland-probe/`, `restricted*`와 각 로그/보고서. 최종 ZIP 결과와 구분한다.
