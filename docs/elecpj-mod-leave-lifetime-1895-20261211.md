# E1895 — 일반 메뉴/Fort 복귀의 MOD 종료와 LAN 전투 반납

2026-12-11, HJOW-Athlon. 선행 `3c57ab99b`(E1894). f3b2를 a 일반 State 복귀와 b 최종 종료/Reset All로 나눴다. 이번 단위는 a이며 상위 f·f3b와 실제 두 창 복구는 미완료다.

## 구현

CPP `ClearWorld`·`RetireWorldForState`처럼 일반 메뉴/Fort 등의 실제 Native State Poll 전 마지막 MOD 사건·오류 설정 저장을 끝낸다. 기다림 중 같은 World/Client/MOD/Native 블록·다음 State가 유지되어야 하며, 동시 Poll/최종 반납은 기존 callback 관문으로 거부한다. 종료 작업이 없는 경로는 기존 동기 Poll을 유지한다.

공유 Runtime 반납 위치에서 lease 다음에 호스트 전투 context를 반납한다. Electron은 해당 World의 WeakMap 사본을 제거하고 ModLanBattle의 입장/오류 콜백을 Dispose한다. 다음 복구 요청이 이미 캡처한 마지막 faulted 값은 남긴다. 웹의 기본 확장은 효과가 없고 새 LAN 모듈을 import하지 않는다.

이유3/9 이탈의 선행 DeleteSaved 거래는 원문 순서를 유지한다. 이때 lease가 먼저 닫힌 뒤 sessionEnd에서 오류가 나더라도 삭제한 checkpoint를 refresh로 되살리지 않는다. 오류 값은 전투 반납 전에 보존한다. 이유2의 메뉴 복귀는 저장을 지우지 않으므로 마지막 오류가 실제 저장 기록에 반영되어야 한다.

## 검증

- 집중37/37·59,683.5929ms. 실제 LAN World/Native 입력→메뉴 State3·Runtime sessionEnd 오류/두 비동기 장벽·재진입/반납 거절·최종 오류 보존과 정책 Dispose, 기존 일반 시작·두 Client Ready/반납·재접속·IPC 저장을 확인했다.
- Node22 v22.23.3 실제 메뉴 복귀1/1·9,353.9736ms. 양쪽 lint/build 통과. 웹6,076,353바이트·Electron7,511,611바이트, 대응표 Electron226행·공유 경계56파일/직접 throw28곳·14파일 유지.
- 웹 번들 신선도1/1·73,601.9171ms. 실제 창 뒤 최종 Electron 정기 전체3,159/3,159·548,091.6055ms·실패/취소/skip/todo0을 순차 완료했다. 다음 Electron 차례는 E1898이며 웹 Node26 E1898·Node22 E1899는 유지한다. 정기 전체 중 제품 코드/번들 변경·빌드·실제 창 실행은 없었다.

최종 Quit/Reset All의 공통 End→대기→lease/Client 반납 순서는 b2b 후속이다. 일반 메뉴 검사를 최종 종료나 전체 재접속 완료로 합산하지 않는다.

## 실제 Worker 메뉴 복귀

`extracted/elecpj-mod-leave-runtime-1895/report.json`: 독립 사용자 폴더의 실제 표시 창에서 일반 LAN 전투 Ready와 Worker 두 tick 뒤 원래 이유2 이탈 입력을 큐에 예약했다. 실제 sessionEnd: scriptError: lan-view-end-fault가 전투 ID1786555893·seed1243912879의 캡슐에 test.lan-view 오류를 추가한 뒤 현재 전투 context가 사라지고 이전 전투의 disposed=true/ready=false가 되었다. Native976바이트·mtime도 이번 관측에서 같았다. 캡슐 구성 SHA-256 f8a4a40adfff86adba991a43003fa13cf6f3e25a0d82c118e668e3eb040661d0와 routes/seed는 보존됐다.

현재 전투 중 교체한 같은 ID2.0 패키지는 활성 상태를 유지했고 해당 패키지의 시작 로그는 없었다. 페이지/콘솔 오류0·외부 HTTP(S)0·renderer process/require 미노출, 실제 OS 정상 종료0·652.685ms. 사제 포획/희생·공격/승리 재현이나 Ready 성공값 주입은 없다. 이 종료는 메뉴 복귀 뒤 이미 MOD scope가 끝난 상태이므로, 활성 VM에서 곧바로 최종 Quit하는 b2b 시험으로 합산하지 않는다.

## State4 continuation 경계

첫 정기 전체는2,791개 보고·실패0 시점에 정적 검토로 중단했다(미완료). 같은 World의 UI 확정만 하는 State4에서도 End를 부르면 현재 VM이 불필요하게 종료될 수 있어, 이 상태를 장벽 대상에서 제외했다. 실제 기존/신규 편집 World의 State1→State4 완료 검사에 현재 VM End 거절 관찰을 추가했다. 중단 실행을 정기 통과로 합산하지 않으며 수정 빌드 뒤 전체를 다시 실행한다.

State4 경계 교정의 실제 기존/신규 World1→4 검사1/1·14,672.8782ms 통과. 최종 빌드의 `extracted/elecpj-mod-leave-final-1895/report.json`도 실제 Worker 마지막 오류·context Dispose·같은 Native976바이트/mtime·새2.0 설치본 활성 유지·오류/외부 HTTP(S)0·OS 종료0(473.521ms)을 확인했다. 전투 ID1758796013·seed1858923410이며 구성 해시는 위 첫 실행과 같다. 최종 lint 통과 뒤 전체를 재시작했다.
