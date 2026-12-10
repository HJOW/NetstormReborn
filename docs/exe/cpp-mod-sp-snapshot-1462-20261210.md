# CP1462 — 음수·소수 SP의 MOD 상태 조회 오류 수정

2026-12-10, HJOW-Athlon. **CP-MODSP-1 완료, 제품1462/11.01.** 실제 Client의 음수 SP 입력에서 오류를 재현하고 조회 사본만 정규화했다. 마지막 디컴파일 호스트는 HJOW-Athlon이고 원문 변경·재디컴파일은 없다.

## 원인과 변경

`ClientMods::Snapshot`은 실제 `session.Sp(owner)`가 음수·소수이면 공개 스키마 위반으로 예외를 던졌다. 모드가 없는 프레임도 `ModSessionRunner::AfterFrame`에서 먼저 Snapshot을 읽으므로 이 경계에 도달한다. 수정 전 실제 Client에서 AI(owner2)의 SP에 -600.5를 넣자 `실제 Player SP의 공개 정수 범위 오류`로 종료1이었다(`extracted/cpp-modsp-1462-before-live/`); 이 검사는 afterFrame에서 직접 조회했으므로 자연 게임의 프레임 예외 처리·매 프레임 반복 여부와는 구별한다.

새 `PublicModStormPower`는 **공개 사본만** `trunc(clamp(raw,0,4294967295))`로 변환한다. 게임 지갑·AI 지갑·송금·비용·난수·공개 API 형식은 바꾸지 않는다. NaN/무한대는 명시 오류로 남기며 외부에서 전달한 잘못된 공개 상태의 엄격한 검증도 유지한다. 공통 계약은 [7절](../user-reports-sendall-ai-energy-20261210.md#mod-sp-copy)이다.

원문 복원 경로 `ScrambledSpStore`(0040ec50/0040edb0)는 float 비트를 그대로 저장하고 `SquidReward::AddSp`(0040eec0/0041df80)는 float 합을 저장하며 0 하한을 두지 않는다. 따라서 공개 사본의 비음수 정수 조건을 게임 원문에 강제할 수 없다. 웹 자연 플레이에서 -600이 된 정확한 경로와 원본에서 같은 플레이로 음수가 되는지는 이번 검사로 규명하지 않았고 SP 자체를 고치지 않았다. MOD 공개 경계는11.01의 기능이다.

## 검증

- `netstorm_mod_input_tests` **13/13**: 새2사례 안에서 유한 값11개·비유한3개, 외부 음수/소수/상한 초과 거부를 확인했다(`cpp-modsp-1462-input-tests.log`).
- `netstorm_mod_session_tests` **17/17**: 기존 QuickJS·사건·입력 FIFO·시계·오류 격리 회귀 통과(`cpp-modsp-1462-session-tests.log`).
- 실제 Client 두 실행 `sp`·`sp-empty`: TheWarBegins 실제 AI(owner2)에 -600.5·775.75·-0·5000·4294967296·0.75를 넣고 각각 0·775·0·5000·4294967295·0을 확인했다. 조회 전후 실제 Session 덤프·게임 난수·원본 SP 비트 불변12/12. MOD1개/0개·오류0·종료0·타임아웃0이다(`cpp-modsp-1462-final-live/summary.json`, 각 `result.json`).
- 음수 입력 뒤 실제 프레임을4게임초 이상 진행했다. MOD VM1개가 유지됐고 실제 로그에 tick 3건·commandResult·sessionEnd가 이어졌다. 미설치 경로는 VM0을 유지했다. 이는 고정 입력의 경계/수명 검사이고 자연 스커미시의 송금 후100초 장면이나 장시간 플레이를 재현한 것은 아니다.
- Release `NetstormCpp`·`NetstormRoot`·관련 세 대상 지정4병렬 빌드 종료0, warning/error 없음(`cpp-modsp-1462-build.log`). 두 실제 창은 개발 검사 EXE이며 이번 제품 Netstorm.exe의 별도 GUI 실행으로 합산하지 않는다. HJOW-Athlon 실행 확인 예외 적용, originals·originalCD 전체 해시 불변. 전체 솔루션/ZIP 검사는 반복하지 않았다.

Release SHA-256:

- `Netstorm.exe`: `9a5ce3dad09989486a437287fbde88f1ecc1ab8c62466f915b8f65489d6301be`
- `R.exe`: `eaf5bc534b562d962545861f9e578198ab74dc4c11760ae43d967bc9e9911e05`

서버 소스는 그대로이고 공통 라이브러리 재링크에 따른 해시다. 최신 ZIP1431은 제품1428 그대로다. WB/EL은 아직 원래 `session.sp`를 전달하므로 WB-MODSP-1에 규칙/자체 검증을 남겼다. DN에는 해당 MOD 호스트 구현이 없어 DN-MODSP-1 이식 완료 기준을 등록했다. 다른 판본 제품 코드는 수정하지 않았다.

## 개발 검사 사용법

기존 [CP1405 검사 도구](cpp-modding-1405-20261129.md)에 다음 모드를 추가했다. 실제 창 실행 확인 규칙이 적용되며 원본 대신 별도 게임 자료 사본과 빈 사용자 루트를 사용한다. CTest가 자동 실행하지 않는다.

```powershell
cpppj/build/bin/Release/netstorm_mod_client_live.exe <자료사본> <빈사용자루트> <결과.json> sp
cpppj/build/bin/Release/netstorm_mod_client_live.exe <자료사본> <다른빈사용자루트> <결과.json> sp-empty
```

`sp`는 고정 probe1개, `sp-empty`는 설치 모드0개로 위6개 입력과 실제 프레임을 검사한다. 각 입력 뒤 지갑은 복원하며 마지막 음수 유지 검사 뒤에도 원래 비트로 복원한다. JSON의 `powerSamples`·`powerOwner`·`powerActive`·`queryPure`·`faults`를 남긴다. 정상 종료0, 예외1, 미완료/검사 실패4이다. 임의 JS/평가 문자열은 받지 않으며 배포판에는 포함하지 않는다.

## 잔여 점검

현재 LEFT_JOBS의 실행 대상이던 CP-AIPOW-3·CP-MODSP-1을1461·1462에서 완료했다. 남은 미체크 항목은 명시 보류 D1(CD-R1~R4)·D8(글자 출력)·D11(조각 회전), DN 적용 위임, 사용자 직접 확인이다. 사용자 요청에 따라 이들을 실행하거나 완료로 바꾸지 않았다. 다음 새 작업 번호는1463이다.
