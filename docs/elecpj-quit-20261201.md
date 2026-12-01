# 데스크톱 정상 종료 — WB04-E1519 / EL-5a

2026-12-01 HJOW-Athlon. **EL-5a 완료.** 메인/게임 메뉴 Quit과 창/OS 정상 닫기를 실제 제공자가 있는 플랫폼에 연결했다. 해상도·전체화면은 EL-5b·c에 남는다.

## 원문과 경계

- cpppj `GameMenuActions.cpp`의 RequestQuitApp은 Editor에서QuitEditMode, fort/metamap 밖에서QuitAbandon을 열고 나머지는QuitApp(0,99)을 예약한다. QuitApp은selectTab.wav를 요청하고 즉시 반환1이다. 이 처리기를 공유한다.
- `RawGameMenus.cpp::Game`의 마지막 구분선/Quit Game은 선택적인canQuit 제공자가 있을 때만 추가한다. 기본 웹5버튼/종료 제외는 유지하고 Electron 메인은6버튼3+3이다. 폭은E1518의영어75/한국어84, 높이20이다.
- C++ `ClientMain.cpp::WM_CLOSE`는 별도 게임 확인 없이DisposeMods를 먼저 실행한다. `UberGump::DisposeMods`·공통 모드 계약의sessionEnd 사유는destroy다. Electron 창 닫기/`app.quit`도 같은 최종 정리를 거친다.
- 실제 C++ 메인 Quit을20프레임에 클릭했다. 종료0이고22프레임 보고/캡처가 실행되기 전에 종료됐다(`elecpj/out/cpp-quit-mUmpxl/`). EXE는E1518과 같은Release `d4cbf8a3…1d40`이다. 최초 Electron 메뉴에서는공유 웹의월드 없는 fort플래그0 때문에QuitAbandon이 열렸다(`out/e1519-quit-initial/report.json`). 게임 전역은 바꾸지 않고 종료 조회에서만메인 메뉴를C++ fort모드에 대응했다.

## 정리와 파일 게시

`Netstorm.quit`은 중복 요청을 한Promise로 합치고 원래 게임 시각 공급원의 중첩 장벽을 잡는다. 대기 중 게임 프레임/새 메뉴 입력을 멈추며, 이미 요청한 모드 설치·사건을 기다린다. 설정·진행을 native 동기fsync 저장으로 확인한 후 sessionEnd(destroy)와 그 오류 저장까지 기다리고 호스트 종료를 요청한다. 다른 앱 세대로 넘어간 대기는 새 앱을 닫지 않는다. 저장 실패는 로그/사용자 안내 후 시계를 복구하며 재시도할 수 있다.

preload는 인수 없는 종료 알림만 전달한다. 구독별 해제는 자신의 리스너만 제거하고 마지막 구독을 해제할 때 준비 상태를 내린다. 메인은 준비된 자기 webContents의 창 닫기와 before-quit를 잠시 막고 렌더러 정리를 요청한다. 확정 IPC는 최상위 출처·무인수를 검증하고 Chromium의 저장 요청을 flush한 뒤 응답 다음 턴에 app.quit을 예약한다. 부팅 전/이미 소멸한 창은 일반 닫기를 허용한다. Reset All은 확정된 고정 파일 초기화 후 직접 이 게이트를 확정하므로 정상 종료의 설정 재저장을 거치지 않는다.

Electron45.5.0의로컬선언 `flushStorageData(): void`와 공식 [Session.flushStorageData](https://www.electronjs.org/docs/latest/api/session#sesflushstoragedata)·[app.quit](https://www.electronjs.org/docs/latest/api/app#appquit)을 확인했다. Chromium flush를게임 파일의fsync 완료Promise라고 주장하지 않는다. 게임 파일은 기존EL-3의동기 경계로 게시되며 실제 재실행으로 검증한다.

종료 확인은원문 QuitApp,99와DoNothing,0을 유지한다. 새로 노출한 메뉴·확인·실패 안내는6언어를 지원하며 한국어Quit Game 누락과스페인어Quit의금연 오역을데스크톱행에서 보완한다. 영어 확인 본문은원래 자산을 그대로 쓴다. 나머지 웹 번역과 미션 대본은 바꾸지 않는다.

## 검증

- 공유 집중 **80/80**(종료4·메뉴/플랫폼/팝업·원문 메뉴 동작·모드 저장소/관리), 초기화/격리/자료 추적 추가 **22/22**. 저장 실패 시 종료하지 않고 재시도, 중복 요청 합침, 앱 세대 변경 취소, 웹의 종료 제외를 검사했다.
- Electron 전체 **47/47**, 마지막 preload 구독 수명 보완 후 해당 파일 **5/5** 재검사. 양쪽 lint/build와 번들 일치, 대응표·경계 검사를 통과했다. 웹 번들 **5,891,465바이트**, Electron **5,899,868바이트**, fixture manifest **1,340항목**(불변).
- Chromium **12/12**: 고정 시각 L2 세 화면비/기준선4, 게임 메뉴4, 영어/한국어 메인 버튼2, 초기화2. 웹 기본 메뉴5개와 기존 종료 제외를 유지한다.
- 정기 전체 회귀는 이번 단위에 해당하지 않는다. E1518 전체 수행/좌표 기대값 교정 뒤 **v26=1/4(다음 E1522), v22=7/8(다음 E1520)**. E1518의 7,071/7,073과 교정 후 17/17은 그 단위 기록대로 보존한다.

### 실제 창과 새 프로세스

`node elecpj/tools/smoke-quit.mjs elecpj/out/e1519-quit-final` 결과 **8/8 통과**다. 각 경우 독립 사용자 루트에서 종료와 재실행을 수행했으며 총 16개 실제 게임 프로세스의 정상 종료0을 확인했다. 콘솔/페이지 오류는 0이다.

| 경우 | 확인한 동작 |
| --- | --- |
| en-main / ko-main | 메인 Quit, 같은 pointerup의 캡처 단계에서 요청한 설치가 아직 대기 중임을 관측하고 파일 게시·재실행 모드1개 복원. 버튼75×20/84×20. |
| en-mission / ko-mission | 실제 TheWarBegins(캠페인1-1) 진입, Game→Quit Game 확인 취소 후 같은 World·종료 대기 해제, 재확인 종료. sessionEnd(destroy) 정확히1회. |
| native-close / native-app | 실제 BrowserWindow.close / app.quit이 렌더러 정리를 거침. 설정 음량3·합성 진행 키·모드 파일이 새 프로세스에서 복원됨. |
| en-reset / ko-reset | 취소 시 상태 보존, 확정 시 빈 cfg·모드 JSON 제거 후 종료. 재실행 음량5·최초 안내0·진행{}·모드0이며 과거 저장을 되살리지 않음. |

마지막 preload 구독 수명 보완 뒤 `out/e1519-quit-ownership/report.json`의 native-close를 다시 실행해 두 프로세스의 종료0·재실행 복원을 확인했다. 실제 PNG `ko-main/main-menu.png`·`ko-mission/quit-confirm.png`도 확인했다.

모드 코드는 종료 사건 로그만 내며 게임 명령을 발행하지 않는다. DoneElectronQuitProbe는 파일 왕복용 합성 키이며 실제 승리로 세지 않는다. 미션 시험은 진입·메뉴 조작만 수행했으므로 공격·포획·희생·승리 재현으로 세지 않는다.

### 시험 도구에서 교정한 점

Windows Playwright `_electron`은 CMD 런처와 Node Inspector를 사용해 실제 Electron 종료를 분리해서 관측하기 어려웠고, 초기 격리 모드 부팅 시간 초과도 관측했다. 시험 도구를 실제 Electron 실행 파일의 직접 spawn과 Chromium CDP로 바꿨다. 초기 모드 저장소 준비를 읽기 전용으로 관측한 뒤 CDP를 붙이고, 소유한 실제 자식 PID의 종료 코드를 검사한다. 부팅 시간 초과와 초기 디버거 연결의 인과는 추정이며 게임 제품의 부팅 제한을 늘리지 않았다.

시험 전용 임시 CJS와 로컬 pipe는 창 닫기/app.quit 두 고정 동작만 수신하며 렌더러에 Node/임의 코드를 노출하지 않는다. 자기 파일/소켓만 정리한다. 첫 stdin 기반 도구의 종료99, 브리핑 단추 수 가정으로 인한 시간 초과, 설치 대기 관측 위치의 마이크로태스크 오판은 도구에서 교정했다. 강제 app.exit(0)으로 정상 종료를 대신하지 않았다. 제품 lint에서 중복 queueMicrotask 전역 선언1건도 교정했다.

다음은 **E1520 / EL-5b 해상도 목록**이다. 다른 OS의 실제 창과 물리 모니터·다중 모니터 검증은 해당 단계에서 수행하며 이 단위의 결과로 완료 처리하지 않는다.
