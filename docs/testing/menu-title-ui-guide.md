# 메뉴·타이틀 UI 검사 안내

메뉴 검사에서는 화면을 캡처했다는 사실만으로 메뉴 진입 성공을 판정하지 않는다. 시작 관문과 스플래시에 필요한 입력을 보내고 실제 메뉴 상태·단추·캡처를 확인한다. 실제 창을 여는 검사는 AGENTS.md의 사전 확인 또는 명시된 호스트 예외를 먼저 적용한다.

## 웹·Electron

`tools/testing/enter-main-menu.mjs`의 `enterMainMenu(page)`를 사용한다. `clickToStart`와 `title`은 각각 Canvas 클릭이 필요한 상태이며, `mainMenu`가 관측된 뒤 메뉴 검사를 시작한다. `?title=1`을 지정해 타이틀을 생략한 실행만 통과하는 일이 없게 한다. 메뉴 좌표를 계산하기 전 레이아웃/dirty 합성 완료도 확인한다.

```powershell
node tools/testing/menu-title-check.cjs --web
node tools/testing/menu-title-check.cjs --electron
node elecpj/tools/smoke-electron.mjs extracted/electron-shell-check
```

앞의 두 명령은 실제 운영 번들·RGB 자산이 준비돼 있어야 한다. 웹은 로컬 서버/Chromium을 열고 네 화면비, Electron은 격리 사용자 폴더/실제 창으로 검사한다. `extracted/menu-title-ui/`의 보고서에 시작 클릭→타이틀 클릭→메뉴 도달 이력, 메뉴/Options 복귀 픽셀과 예외를 기록한다. 시간 초과를 성공으로 취급하지 않는다. 순수 타이틀 수명/색표 오라클처럼 의도적으로 타이틀에 머무는 검사는 이 메뉴 helper와 구별한다.

## CPP·dotnet

고정 시계의 동기 타이틀 실행 중에는 프레임 스크립트 입력이 진행되지 않을 수 있다. UI 스크립트에 클릭만 추가하거나 제한시간만 늘리는 방식으로 해결하지 않는다. `native_menu_start.py`는 자체 PID의 창에 시작 클릭을 보내고 이번 실행의 첫 메뉴 프레임 BMP가 생기면 중단한다. MonoGame/SDL은 `PostMessage`가 실제 마우스 상태를 바꾸지 않으므로 전경 대상 확인 후 실제 클릭을 사용한다.

```powershell
python -X utf8 tools/testing/native-menu-title-check.py
# 하나만 확인하려면 --project cpp 또는 --project dotnet
```

Release 빌드와 Pillow가 필요하다. 기본 자료는 `assets/game-data`, 저장은 매번 새 `extracted/menu-title-native/<시각>/`다. `--color-cache <기존 !color.dat>`는 선택 사항이다. 첫 메뉴/메뉴/Options 복귀 BMP의 상단 RGB를 별도 마스터 PNG와 비교하며,120초 내 완료하지 못하면 자체 검사 프로세스만 종료하고 실패한다. 픽셀 도달 표지와 클릭 이력을 모두 보고 원인을 구별한다.

2026-12-02 검증 범위: [CP1443](../exe/cpp-title-upscale-1443-20261202.md) · [DN1.440](../dotnet-canon-1440-20261202.md) · [WB/EL E1603](../webpj-title-upscale-1603-20261202.md).
