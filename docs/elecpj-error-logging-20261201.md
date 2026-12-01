# 상세 오류 로그와 종료 경계 — WB04-E1517 / EL-4

C++ ErrorLog의 지연 생성·최근 활동1024개 구조를 Electron에 연결했다. 정상 활동은 메모리에 보관하고 첫 warning/error/fatal 때 사용자 루트의 `logs/yyyyMMddHHmmss.log`를 만든다. 파일명은 지역 시각14자리, 내용은 UTF-8 BOM과 제품11.01·PID·실행 파일·작업 경로·OS/호스트/실행 엔진 버전 및 이전 활동이다. 같은 초의 파일은 덮지 않고 추가한다. 오류 기록은 쓰기·fsync·닫기까지 동기 반영한다.

renderer의 기존 console.error/warn을 유지하면서 Error 이름·메시지·스택·중첩 cause와 단계/상태/미션/프레임/화면 크기를 제한된 IPC로 복제한다. 전역 오류·Promise 거부도 기록하며 기존 프레임 예외의 다음 프레임 진행 정책은 바꾸지 않는다. 상태 관찰은 프레임 번호만 변한 경우 기록하지 않고 게임 시계/난수를 수정하지 않는다. CEF 콘솔은 별도로 관찰하므로 초기화 전 진단도 남는다. 같은 오류가 콘솔 요약과 구조화 레코드로 함께 기록될 수 있다.

파일 저장·초기화·색표·로컬 자산·캡처 오류도 메인의 원래 예외 객체를 기록한다. 로그 IPC는 최상위 앱 문서·고정 필드/등급·128KiB 상한만 허용한다. 파일명/경로·Node 객체는 renderer/모드에 노출하지 않는다. 순환·깊이·getter/큰 배열·긴 문자열을 제한하고 로그 장치 실패가 원래 오류를 가리지 않게 한다. 원격 전송/업로드는 없다.

main의 uncaughtException/unhandledRejection은 fatal을 반영한 뒤1로 종료한다. 복구할 수 없는 renderer 종료도 reason/exitCode를 기록한 뒤1로 종료한다. 정상 종료와 종료 중 의도된 killed는 구분한다. GPU/utility 자식 종료는 기록하되 Electron의 복구 동작을 막지 않는다. 강제 OS 종료처럼 JS 핸들러가 실행되지 않는 종료를 처리된 JS 오류와 같은 검증 범위로 세지 않는다.

## 실제 오류 검증

AGENTS 예외 호스트 HJOW-Athlon/192.168.0.94에서 각 사례에 새 UserData를 사용했다. 실제 사용자 설정/원본 파일은 사용하지 않았다. 결과는 `elecpj/out/logging-CClwjF/report.json`이다.

| 사례 | 확인한 결과 |
| --- | --- |
| 처리한 오류·전역 renderer 오류·실제 프레임 캡처1회 실패 | 원인/스택·phase=frame·mainMenu 문맥·이전 활동 기록, 실패 뒤 프레임 번호 진행 |
| forcefullyCrashRenderer | renderer.gone·FATAL·reason/exitCode 파일 기록 뒤 종료 코드1 |
| main의 실제 지연 throw | 원래 오류/중첩 원인/스택·main.uncaught 기록 뒤1 |
| main의 실제 Promise.reject | main.unhandled-rejection·원래 오류/스택 기록 뒤1 |

모든 파일의14자리 이름·UTF-8 BOM·내용을 실제 디스크에서 확인했다. 첫 사례의 pageerror는 의도한 EL4_RENDERER_PROBE1건이다. 다른 사례는 main/renderer 프로세스 종료를 의도했으므로 일반 실행의 오류0과 구분한다.

```powershell
npm --prefix elecpj run build
node elecpj/tools/smoke-logging.mjs
```

일반 실제 창의 시작→한국어 메뉴→Tutorial1·음향·격리 모드·캡처·파일/캐시 재실행은 오류0·관찰한 외부 요청0·APPDATA 신규 폴더0이다(`elecpj/out/e1517-log-shell/report.json`). Electron42/42, lint·운영 renderer/host 빌드·대응표/경계 검사 통과. 웹 오류 보고12/12도 통과했다. webpj 제품 소스/번들은 바꾸지 않았다. Electron renderer5,893,324바이트다.

회귀 주기 v26=3/4(다음E1518), v22=5/8(다음E1520). 다음은 사용자가 우선 요청한 webpj 메인 메뉴 버튼 동일 크기 수정(cpppj 대조, 양쪽 검사)이고, 이후 EL-5를 진행한다. EL-7 미지원 대안은 E1515의 electron-mcp-server 결정을 유지한다.
