# E1861 EL-9e3a 복구 저장소 파일 거래 — 기록 코덱·읽기 종류·원자 게시·삭제

2026-12-09, HJOW-Athlon. EL-9e3a의 파일 거래 절반을 닫았다. 직전 단위는 [E1860 복구 캡슐](docs/elecpj-mod-lan-recovery-capsule-1860-20261209.md)다.

## 구현과 범위

- 신규 `elecpj/src/network/lan-recovery-store.js` — `LanRecoveryStore.cpp`의 파일 거래 부분을 옮긴다. 세션 묶음(guard 게시·완료·refresh·NewSession)은 EL-9e3b와 함께 잇는다.
  - 기록 코덱: `NSLREC01`·버전 1·종류(Pending 0/Ordinary 1/LanEmpty 2/LanMods 3)·nonce16·Native 바이트 수·Native 해시32·자료 길이·캡슐·SHA256. 필드 조합 규칙(대기 0바이트·완료 976·일반 빈 자료·LAN 비어 있지 않음·뒤따름 없음)을 값으로 공개하지 않는다.
  - `checkLanRecoveryNative` — 976바이트·버전·owner 범위·Fort 이름 NUL·8행 Player 순서를 확인한다(bare Legacy에는 강제하지 않는다).
  - `readLanRecoveryCheckpoint` — Absent(없음)·Legacy(Native만)·완료(Ordinary/LanEmpty/LanMods, Native 검증＋내부 캡슐 최소 검증)를 반환하고, 잔여물·손상·불일치·pending·반납은 `Blocked`로 보고한다(예외를 던지지 않는다).
  - `writeLanRecoveryRecord` — next 쓰기→검증→이전 제거→main 교체→재조회→잔여물 제거의 3파일 순서를 지킨다(Windows 원자 교체가 없어 순서를 문서화했다).
  - `MetadataPaths`/`RemoveMetadata`/`DeleteCheckpoint` — 고정 4이름, Native 보존 삭제, 부모 없으면 Native 콜백만 실행하고 Native가 남으면 구성을 보존한다.
  - `checkLanRecoveryContinuity` — 전투·seed·원문·경로 동일과 오류 중지만 단조 추가를 허용한다(식별자는 digest·경로·ID로 비교한다).
  - `randomLanRecoveryNonce` — OS 난수 16바이트. `LanRecoveryStore` — 절대 경로 고정·반납·마지막 실패 보관(세션 세대는 E1862에서 잇는다).
- JS 대응: Win32/CNG/errno 없음 — SHA256은 기존 JS 해시, 잠금은 같은 프로세스 직렬화＋exclusive 잠금 파일(반납 때 삭제, 강제 종료 잔재는 다음 거래가 거부), errno 복원은 생략한다. E1781의 파일 장치 정책을 따른다.

## 검증

- 신규 `elecpj/tests/lan-recovery-store.test.mjs` 13건. 실제 임시 디스크·OS 파일로 확인했다.
  - 기록 왕복(Nonce·해시·자료 포함)과 길이·digest·magic·버전·상태·조합·뒤따름 거부.
  - Native 최소 조건 6종과 메타데이터 경로 4종·절대 검증.
  - 읽기 4종(Absent·Legacy·Ordinary·LanMods/LanEmpty)·차단 6종(잔여물·손상·불일치·pending·반납·stale 잠금)과 Native 묶음 검증.
  - 원자 게시 교체·검증·잔여물 제거, 메타데이터 제거(Native 보존·부모 없음 무동작), checkpoint 삭제 4갈래(부모 없음 위임·소멸 때 제거·보존·계약 위반).
  - 연속성(일반/LAN 변경·오류 제거·전투/seed 변경 거부·오류 추가 허용), nonce 16바이트, 저장소 수명·절대 검증·실패 보관.
- 연관 회귀: 캡슐 6건·config/snapshot/admission/battle＋lobby 35건과 함께 19/19(신규 파일만). elecpj lint·`port-map`(226행, 행 추가 없음)·`boundaries`(56파일·28곳, 변경 없음) 통과. 게임 창 실행은 없다.
- C++ 교차 실행은 하지 않았다(MSVC 도구 없음). 필드 순서·폭·조합 규칙은 CPP 소스와 직접 대조했고, checkpoint 거래/복구 메타데이터·세션·재접속은 E1862~E1863에서 잇는다.

## 다음 단위

E1862 EL-9e3a 세션 묶음(`LanRecoverySession` guard 게시·완료·refresh·NewSession·retire). 이어서 EL-9e3b 실제 재접속·checkpoint 거래·e2c3 나머지·메타 Source(c1b)·메타 장면(EL-9d).
