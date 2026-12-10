# E1894 — MOD 마지막 사건 완료 뒤 LAN State7 정리

2026-12-11, HJOW-Athlon. 선행 `94ebc033b`(E1893). EL-9e3c1f3b를 b1 새 전투 State7 장벽과 b2 일반 이탈/최종 반납으로 분할했다. 이번 단위는 b1이며 상위 f와 실제 두 창 복구는 미완료다.

## 구현

CPP `UberLan.inc`의 정리 전 MOD End와 이후 recoverySource 오류 합성 순서를 Worker에 맞게 연결한다. ModManager.end는 실행 중인 마지막 사건/설정 저장의 실제 완료 Promise를 반환하고 작업이 없으면 null을 반환한다. 다른 기존 호출자는 반환값을 무시하므로 종전 웹의 동기 반납 동작을 유지한다. 반납 조회도 추가했다.

Electron 일반 State7의 실제 비동기 부모가 이전 VM의 End 완료를 기다린 뒤 기존 prefix 정리/lease 반납·새 World 생성을 실행한다. 마지막 오류는 이전 lease가 살아 있을 때 기록되고, 다음 ModLanBattle 생성은 recoverySource의 최종 오류를 합친다. 기다림 중 같은 Client·World·MOD 실행기·상태 객체/다섯 BYTE 블록·현재7이 유지되어야 하며, 종료된 MOD 실행기와 수신 callback 재진입도 거부한다. 작업이 없는 경로는 추가 await 없이 같은 동기 접두를 보존한다.

## 검증

- 집중39/39·52,514.7758ms. 실제 공개 Runtime의 sessionEnd 오류→전투 오류 refresh→비동기 설정 저장→VM 반납→State7 반납 진행 순서를 두 독립 장벽으로 대조했다. 다음 복구 사본의 오류 유지, Client/World/MOD/Native 물리/명령 교체·반납6갈래와 수신 재진입 거절을 확인했다. 이 장벽 검사는 값형 App 계약이며 실제 게임 World/Ready를 만들지 않는다. 같은 묶음의 제품 일반 전투 시작/두 Client Ready·반납도 통과했다.
- Node22 v22.23.3 집중20/20·448.7925ms, 제품 저장/삭제·재접속/IPC 연관29/29·27,877.032ms.
- 양쪽 lint/build 통과. 웹6,076,287바이트·Electron7,510,789바이트. 대응표 Electron226행·공유 경계56파일/직접 throw28곳·14파일 유지.
- 웹 Node26(v26.13.0) 정기 전체7,210/7,210·539,566.0206ms·실패/취소/skip/todo0. 정기 전체와 제품 변경/빌드·실제 창 실행은 순차 진행했다. 새 End 완료 계약 검사1개를 포함한다. 다음 Node26 차례 E1898, Electron E1895·Node22 E1899는 유지한다.

새 전투 시작 이외의 일반 메뉴 이탈·앱 종료/Reset All에서 비동기 End와 lease/ModLanBattle 반납을 일관되게 맞추는 b2는 후속이다. 이번 모듈 검사를 실제 Worker 두 창 복구 완료로 합산하지 않는다.
