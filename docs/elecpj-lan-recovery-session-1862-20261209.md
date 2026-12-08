# E1862 EL-9e3a 세션 묶음 — guard 게시·완료·refresh· generations

2026-12-09, HJOW-Athlon. EL-9e3a의 세션 묶음(`LanRecoverySession`)을 닫았다. 직전 단위는 [E1861 복구 저장소 파일 거래](docs/elecpj-lan-recovery-store-1861-20261209.md)다.

## 구현과 범위

- `elecpj/src/network/lan-recovery-store.js`에 `LanRecoverySession`을 두었다(같은 모듈 — CPP와 같은 파일 구성, ESM 순환 import 없음).
  - `store.newSession(capture)` — 세대 일련번호 발급·반납 Store 거부·공급자 계약 검사. 같은 Store의 현재 세대만 guard/완료 게시를 수행한다.
  - `hooks({fileNames, device, currentFort})` — E1858 선택 hooks에 세션 묶음 observer/guard를 연결하고 binding을 발급한다. 장치 계약 위반은 TypeError다.
  - `BeforeOpen` — guard가 실제 Native 열기 전에 묶음 계약을 검사한다(소유·세대·잠금·준비·begin 관측·경로 일치·공급자 캡슐·구성 재검증). 실패하면 파일을 건드리지 않고 `store.failed`에 기록한 뒤 거짓을 돌려준다(E1858 Cancel은 호출자가 소비한다).
  - `Observe` — Begin 때 binding 시도 번호를 묶고, 끝날 때 같은 잠금/binding/세대·pending·성공 관측·잔여물 없음·기록 재조회·일치·Native 976B 검증·이미지 일치를 모두 만족해야 완료를 게시한다(LanEmpty/LanMods 구분·오류 ID 포함). 불일치·중단은 pending 유지＋실패 기록 뒤 반납하고, 묶음이 다르면 조용히 정리만 한다.
  - `refresh()` — 같은 전투의 오류만 단조 추가한다. 공급자 없음·연속성 변경·잔여물·세대 변경·Native 불일치는 실패를 기록하고 거짓을 돌려준다. 같은 오류 집합이면 쓰지 않고 참을 돌려준다.
  - `retire()`·`setCapture()` — 반납·진행 중·저장 뒤 context 변경을 거부한다.
- JS 대응: Win32 mutex·errno·소유자 소멸 대신 같은 동기 호출 순서와 명시 반납으로 직렬화한다. owner 소멸 분기는 JS 수명(명시 `dispose`/`retire`)으로 대체하고 문서에 남겼다. `WeakRef`는 쓰지 않는다.

## 검증

- 신규 `elecpj/tests/lan-recovery-session.test.mjs` 9건. 실제 임시 디스크·실제 `SavedStateFile`·실제 관찰/guard hooks로 확인했다.
  - 일반 저장 게시(pending→Ordinary, 파일·이미지 일치·실패 없음·잠금 해제).
  - LAN 저장 게시(LanEmpty/LanMods, 캡슐 일치·Native 묶음).
  - guard 거부(공급자 예외·캡슐 불일치): 파일 미생성·정상 취소 소비·실패 기록.
  - 반납·세대·소유자 guard 거짓(파일 미생성·실패 없음)·SetCapture 계약·진행/저장 뒤 거부.
  - 완료 실패: 부분 파일 보존·pending 유지·Blocked 보고·잔여물 없음.
  - 오류 단조 추가·세대 갱신(같은 오류 무쓰기, 변경 시 재게시·읽기 일치).
  - refresh 거부 5종(미사용·일반 저장 덮기·연속성 변경·공급자 예외·반납 뒤).
  - NewSession 세대 증가·계약 위반, hooks 장치 계약 위반.
- 연관 회귀: 저장소 13건·캡슐 6건·선택 관찰/guard 10건과 함께 38/38. elecpj lint·`port-map`(226행, 행 추가 없음)·`boundaries`(56파일·28곳) 통과. 게임 창 실행은 없다.
- C++ 교차 실행은 하지 않았다(MSVC 도구 없음). EL-9g 실물 검증 때 교차 실행한다.

## 다음 단위

E1863 EL-9e3b 실제 재접속(`RawBattleReconnect`·`ClientLanRecovery`)과 checkpoint 거래·e2c3 나머지. 메타 Source(c1b)·메타 장면(EL-9d)은 그 다음이다.
