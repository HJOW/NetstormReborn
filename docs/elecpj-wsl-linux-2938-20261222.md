# WSL Linux x64 재확인과 공백 경로 샌드박스 대응 — WB04-E2938

사용자 요청으로 이 PC의 WSL에서 `EL-11-10`(최신 Linux x64 ZIP 재확인)과 `EL-11-08`(setuid 샌드박스의 공백 경로)을 진행했다. **두 항목 모두 완료**다. Debian Wayland/X11은 이번 변경 뒤 다시 확인하지 않았고, Linux ARM64 실기기(EL-11-02)는 이 결과로 완료하지 않는다.

## 환경

- 호스트 `HJOW-Athlon`(AGENTS.md의 실제 창 실행 확인 예외 호스트), WSL2 `Ubuntu-26.04`(WSL 3.0.5, 커널 6.18.58.1), WSLg. 2026-12-14의 `ERROR_NO_SYSTEM_RESOURCES`는 램 확장 뒤 재현되지 않았다.
- 커밋 `6b165b81a`를 WSL ext4의 새 폴더에 얕게 복제해 nvm Node v24.21.0(npm 12.0.2)으로 `webpj`·`elecpj`를 `npm ci`했다. Electron 45.5.0 Linux x64는 패키저가 받았다. Windows 작업 트리의 `node_modules`는 건드리지 않았다.
- 게임 저장은 실행마다 새 `NETSTORM_USER_DATA`다. 원본/CD·fixture·실제 사용자 저장·`webpj/www`는 변경하지 않았다. 시험 뒤 WSL의 `user.max_user_namespaces`는 55597 그대로이고 `/usr/local/lib`에 남긴 파일은 없다. 임시 복제본과 압축 해제본은 지웠다.

## 최신 ZIP 재확인 — EL-11-10

`./elecpj/package-linux-x64.sh`로 만든 ZIP은 280,643,030바이트·2,667항목·CRC 오류 없음이고 `Netstorm`·`chrome-sandbox`·`run-netstorm.sh`는 0755다(SHA-256 `31be5ac8ae7c1dd5bf15912a572e15481569a2ba96823b7040711c3d20a45272`). Python 검사는 수정 전 7/7이었다.

공백·한글 경로에 `unzip`으로 푼 뒤 `run-netstorm.sh`를 거친 `smoke-package.mjs`를 기본(Wayland)과 X11(`--ozone-platform=x11`)에서 실행했다. 둘 다 한국어 메뉴·1-1 진입·`soundVolume=3` 저장·종료 0, JS/콘솔 오류 0, HTTP(S) 자료 요청 0, 렌더러 Node API 없음, `Seccomp=2`·`NoNewPrivs=1`, `--no-sandbox` 없음이다. 메뉴와 미션 캡처를 눈으로 확인했다. 캡처는 앱 내부에서 얻은 것이며 Windows 바탕화면의 WSLg 창 모양·아이콘·소리는 확인하지 않았다.

기본(Wayland) 실행의 stderr에는 `Creation of StagingBuffer's SharedImage failed`가 40줄 있었고 X11에는 없었다. E2185 보고서에도 없던 메시지다. 화면과 진행에는 영향이 관측되지 않았고 원인은 조사하지 않았다.

## 제한 재현 — EL-11-08

WSL root로 시험용 사용자·마운트 이름공간을 만들고(ns 0→호스트 100000, ns 1000→호스트 1000) 그 안의 `user.max_user_namespaces`만 0으로 설정했다. `uidmap` 패키지는 설치하지 않았다. 게임은 `setpriv`로 uid 1000에서 실행했다.

| 조건 | 결과 |
| --- | --- |
| 공백 경로, 도우미 설정 전 | 종료 133, `chown`·`chmod` 안내 |
| 공백 경로, 안내대로 root/4755 | `LaunchProcess: failed to execvp`, 종료 133, 도우미 안내 없음 |
| 공백 없는 경로, root/4755 | 메뉴·1-1·저장·종료 0 |

E2351의 Debian 결과와 같다. 두 번째 줄은 도우미 안내를 따라도 실패하고 이유를 알 수 없는 결함이었다.

## 해결

Chromium은 도우미 경로를 공백에서 잘라 실행하며, 실행 파일 옆에 `chrome-sandbox`가 있으면 항상 그것을 고른다. 옆에 없을 때만 `CHROME_DEVEL_SANDBOX`를 쓴다(실행 파일이 현재 사용자 소유일 때). 이 Electron 45.5.0에서도 동작함을 먼저 실측했다. Electron 런타임은 패치하지 않았고 샌드박스도 끄지 않았다.

`elecpj/tools/linux/run-netstorm.sh`를 다음처럼 바꿨다.

- 공백 경로의 실패에는 두 방법을 안내한다. ① 게임 폴더를 공백 없는 경로로 옮기기 ② `sudo install -D -o root -g root -m 4755 '<폴더>/chrome-sandbox' /usr/local/lib/netstorm/chrome-sandbox` 뒤 `mv`로 제자리 도우미를 `.unused`로 치우기.
- 제자리 도우미가 없고 시스템 도우미가 있으면 `CHROME_DEVEL_SANDBOX`를 지정한다. 사용자가 이미 지정한 값은 바꾸지 않는다.
- 도우미는 `sudo`를 대신 실행하지 않는다. 공백 없는 경로의 두 명령 안내는 그대로다.

### 검증

| 검사 | 결과 |
| --- | --- |
| Python(WSL) | `test_package_linux_zip.py`·`test_linux_launcher.py` 10/10 |
| Python(Windows Git Bash) | 실행 도우미 6건 중 5 통과, setuid 비트가 필요한 1건 건너뜀 |
| 새 ZIP | 280,643,930바이트, SHA-256 `56cf4c6216a01087faf9bff54fd1939ab350692b1a95f222a65754faf1560829`, 도우미 바이트 일치 |
| 제한 + 공백·한글 경로 | 도우미가 출력한 두 명령 줄을 `sudo`만 빼고 그대로 실행 → 메뉴·1-1·저장·종료 0, `Seccomp=2` |
| 제한 + 공백 없는 경로 | 안내된 두 명령 → 메뉴·1-1·저장·종료 0 |
| 제한 없음 + 공백 경로 | 기본·X11 모두 메뉴·1-1·저장·종료 0 |
| Electron | lint, `port-map --check`(228행), `boundaries --check`(56파일·28곳/15파일) 통과 |

## 남는 제약

- 시스템 도우미 방식은 `run-netstorm.sh`로 시작해야 한다. `Netstorm`을 직접 실행하면 경로가 지정되지 않는다.
- `CHROME_DEVEL_SANDBOX`는 게임 실행 파일이 현재 사용자 소유일 때만 쓰인다. 다른 사용자가 푼 폴더를 실행하는 경우는 이 방법이 통하지 않는다.
- `/usr/local/lib/netstorm/chrome-sandbox`는 root setuid 파일이며 게임 폴더를 지워도 남는다(안내문에 지우는 명령을 적었다).
- 검증은 시험 이름공간의 실제 커널 제한이다. Ubuntu의 AppArmor 제한(`apparmor_restrict_unprivileged_userns`), SELinux, `nosuid` 마운트는 확인하지 않았다. `sudo` 자체는 호출하지 않고 같은 명령을 시험 이름공간의 root로 실행했다.
- 이번 변경 뒤 Debian 예외 호스트에서는 다시 확인하지 않았다.

## 자료

`extracted/e2938-wsl/`(Git 제외): 패키징 로그, 실행별 `report.json`·캡처, 안내문(`notice-*.txt`), 시험 하네스(`harness/`). 작업은 비회귀 1단위이며 전체 회귀는 수행하지 않았다.
