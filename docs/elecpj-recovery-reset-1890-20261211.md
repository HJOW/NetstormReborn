# E1890 — 복구 초기화 거래와 빌드 렌더러 실물 검증

2026-12-11, HJOW-Athlon. 선행 `e15d04784`(E1889). `EL-9e3c1e3` 구현·집중/연관·실제 창과 웹 Node26 정기 전체 검증을 완료했다. e1~e3가 닫혀 상위 `EL-9e3c1e`도 완료한다. 원본/CD·기존 fixture·실제 사용자 Saved Games는 수정하지 않았다.

## 구현과 CPP 기준

CPP `ClientMain.cpp:751`의 확정 초기화는 `DisposeMods` → Session `RetireRecovery` → `DisposeLanRecovery` → `ResetAllUserSettings` 순서다. 공유 앱은 호스트 초기화 확장에 현재 앱을 전달하고, Electron 플랫폼은 실제 MOD 종료를 시작한 뒤 현재 Session/복구 owner를 닫고 비동기 MOD 종료를 기다린다. 기다리는 동안 앱/Client/루트/세대/MOD owner가 바뀌면 새 사용자 파일을 삭제하거나 새 앱을 종료하지 않는다. 웹의 localStorage 삭제·재로딩 경로는 그대로다.

`main/recovery-reset.js`는 자기 복구 Client와 열린 Native FILE을 먼저 반납한다. 초기화 시도 뒤에는 새 복구 Client/guard/완료 게시와 직접 Native FILE 쓰기를 차단한다. 고정 경로/존재 조회와 같은 세대의 반복 dispose만 남긴다. 실패한 초기화도 이전 게시 권한을 되살리지 않는 것은 CPP의 DisposeLanRecovery 선행과 같다.

`OptionsFileStore.resetAll()`은 CPP `ResetAllSettings.cpp:33`처럼 빈 cfg 게시·모드/진행·Native/기록 삭제 전체를 `deleteLanRecoveryCheckpoint` 잠금 안에서 수행한다. 기존의 잠금 파일 부재 확인만으로는 확인 뒤 다른 writer가 들어오는 경쟁을 막을 수 없었다. 새 사용자 Saves도 먼저 만든 뒤 잠금을 얻는다. 경로 종류 검사·명시 삭제 범위·실패 전파와 저장 차단은 유지한다.

JS 파일 잠금과 C++의 차이는 유지해 기록한다. JS는 배타 생성한 `.lan.lock`을 정상 반납 때 지우며, 강제 종료가 남긴 stale 파일은 보수적으로 거절한다(E1861 정책). 소유를 입증하지 못한 파일을 임의로 지우지 않는다. C++ OS 잠금의 stale 파일 재사용과 같은 동작으로 주장하지 않는다. 자기 pending 거래는 실제 lease/FILE/관찰 반납으로 잠금을 풀고, 외부 worker가 가진 잠금은 파일 변경 전에 거절한다.

닫힌 renderer 복구 대리도 메인의 마지막 saveFailure·읽기 분류를 값 사본으로 보존하고, 반납 뒤 읽기는 같은 Blocked/recoveryDisposed 진단을 남긴다.

## 검사와 실패 교정

| 검사 | 결과 |
| --- | --- |
| 초기화·MOD 대기·앱 교체·웹 호스트 인계 집중 | 21/21, 3,328.5159ms |
| 저장소/Native FILE/lease/초기화/웹 종료 연관 | 최종62/62, 7,089.3912ms |
| 웹·Electron lint/build | 통과, 웹6,075,587바이트·Electron7,029,845바이트 |
| 빌드 렌더러 실제 복구 거래 | 아래 실물 결과 |
| 영어·한국어 Reset All 실제 창 | 두 언어 모두 통과 |
| 웹 Node26 정기 전체(v26.13.0) | 7,209/7,209, 567,268.9648ms·실패/취소/건너뜀/todo0 |

집중 검사는 자기 pending 반납 후 초기화 성공, cfg 교체 순간 같은 잠금 유지/다른 거래 진입 거절, 외부 worker 잠금 때 cfg/Native 불변·반납 뒤 재시도, 초기화 뒤 직접 FILE/새 복구 요청 거절, 마지막 진단 보존을 확인했다. 플랫폼 합성 검사는 MOD 비동기 종료 전 파일 변경 없음과 앱 교체 시 삭제/종료 거부를 확인한다.

연관 첫 실행60/62는 renderer build가 `app/dist`를 지우고 호스트 번들을 다시 만드는 동안 검사를 병행해 생긴 `recovery-host.cjs` 부재2건이었다. 빌드 완료 뒤 같은62건이 모두 통과했다. 제품 오류로 세지 않되 실패 실행을 지우거나 통과로 합산하지 않는다. 앞으로 호스트 번들을 읽는 집중 검사도 renderer build의 clean과 순차 실행한다.

## 실제 창의 관측 범위

새 도구 `smoke-recovery-transaction.mjs`는 정상 메뉴까지 진입한 빌드 렌더러의 실제 제품 Client·복구 대리·Native FILE·메인 거래를 사용한다. 독립976바이트 파일 시험 입력을 썼으며 GameWorld·Ready·승리 상태를 합성하거나 자연 플레이로 세지 않았다. 실제 전투 World의 저장/읽기/삭제는 E1889의 Node 제품 검사다.

- 최종 `extracted/elecpj-recovery-transaction-final-1890/report.json`: 실제 Electron OS 창 확인, Ordinary 기록/Native 바이트 일치, 현재 Native restoreOwner 반영, 삭제0, 반납한 hooks의 늦은 쓰기 거절, `.lan.lock` 부재, 페이지/콘솔 오류0·외부 HTTP(S)0. 정상 OS 종료 코드0,397.092ms.
- 첫 도구 실행은 Playwright `_electron.launch().process()`가 반환한 cmd.exe 래퍼 PID를 실제 창 소유자로 검사해 실패했다. 같은 도구를 기존 LAN 시험처럼 Electron 직접 spawn·CDP 연결로 고쳤고 실제 Electron PID/창으로 재검사했다. 첫 결과도 `extracted/elecpj-recovery-transaction-1890/`에 보존한다.
- `elecpj/out/reset-LKxjHa/report.json`: 영어/한국어 각각 확인 창의 취소 시 설정/진행/MOD 보존, 재확정 시 빈 cfg·Native/모드/복구 metadata 삭제·앱 종료, 재실행 기본값/빈 진행/모드0·Welcome 확인. 두 언어의 페이지/콘솔/브라우저 대화 오류0. 관련 없는 CustomMaps·Captures·logs 자료 보존. 실제 초기화 전용 비정규 파일은 정상 메뉴 진입 뒤 배치해 시작 복구 거절과 시험 목적을 구별했다.

실제 창 검사는 전체 회귀와 순차 실행했다. 전체 회귀 중에는 번들/제품 소스를 바꾸거나 창을 띄우지 않는다. 상위 e를 완료했고 다음은 f 복구 캡처·MOD 오류 refresh다. 다음 정기는 웹 Node26 E1894·Node22 E1891·Electron E1892다. 실제 두 앱 재접속/상태 복원·Yes 복귀는 EL-9e3c2에 남는다.
