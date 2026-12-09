# CP1460 — AI 배치 직전 에너지 재검사

2026-12-10, HJOW-Athlon. **CP-AIPOW-2 완료, 제품1460/11.01.** 원본에도 최종 재검사가 없다는 [1459 조사](cpp-ai-energy-1459-20261210.md)를 설명한 뒤 사용자가 “배치 직전 에너지 재검사 추가”를 승인했다. 원본과 의도적으로 달라지는 변경이다. 마지막 디컴파일 호스트는 HJOW-Athlon이며 이번 구현에서는 재디컴파일/원문 변경이 없다.

## 변경

`RawAiDropActions::Run`이 실제 배치 요청 직전에 `AiDropActionHooks::hasEnergy`를 호출한다. 원래 공간 검사와 로그 뒤 다시 읽은 **실제 요청 TYPE·좌표·현재 owner**로 검사한다. `RawCampaignSession`은 커서와 최초 AI 후보 평가가 쓰는 같은 `RawEnergySupply::Evaluate`를 연결한다. 공급 장부·요구 문자열·범위·동맹·공유 선택 목록을 복제하지 않는다.

부족하면 `deploy`를 호출하지 않아 생산품 교체·비용 차감이 발생하지 않는다. 기존 후보 압축기를 실행하고 다음 후보를 같은 호출에서 시도한다. 모든 후보가 부족하면 성공 플래그를 세우지 않고 다음 탐색으로 넘어간다. 충분하거나 요구가 없는 후보는 기존 흐름대로 배치한다. 필요한 에너지 장치가 빠진 경우 빈 성공으로 대신하지 않고 명시 오류를 유지한다.

추가 난수나 AI 타이머는 넣지 않았다. 공급이 유지된 경로의 원래 순서/난수를 보존하며, 공급이 부족해진 경로는 거부와 다음 후보 선택 때문에 기존 결정론 결과와 달라질 수 있다. 아직 사용자 제보 장면 전체나 자연 캠페인 완주를 재현한 것으로 세지 않는다.

## 검사

- 수정 전 새 회귀4건이 모두 실패했다(`extracted/cpp-aipow-1460-before-tests.log`, 실패 check5개). 실제 공급 소실/복구, 첫 후보 부족 뒤 다음 충분 후보, 로그 효과 뒤 최종 인자, 미선택/선택 장치 경계를 검사한다.
- 수정 후 새/기존 **집중26/26 통과**(`cpp-aipow-1460-final-tests.log`). 원본 에너지1058입력·가상표83개와 기존 AI 배치 행동도 포함한다.
- 실제 Session AI 관련 **27개 중26통과·기존 실패1**(`cpp-aipow-1460-session-tests.log`). 실패는 `CampaignSession_AiCarrierActionsUseActualWorldContentsAndLifetime`의 `포획 안내 실제 Player 이름 미연결`이다. 변경 전 `netstorm_tests.exe`에서도 같은1건/문자열을 재확인했다(`cpp-aipow-1460-known-carrier-baseline.log`). 인계4.2의 기존 AiCarrierActions 제외 범위를 유지하며 새 회귀로 고치거나 전체 통과로 표시하지 않는다.
- Release `NetstormCpp`·`NetstormRoot`·두 집중 대상의 지정4병렬 빌드 종료0, warning/error 없음(`cpp-aipow-1460-final-build.log`). 전체 솔루션 전수 검사는 아니다.
- 실제 제품 GUI1회: 격리 자료·사용자 홈에서 MasterOfWhirligigs 시작 버튼 → 게임 시계 **9.6→23.85→38.85초**, 정지0·실제 Session 유지·종료0·타임아웃 없음(`cpp-aipow-1460-gui/summary.json`·TSV·BMP·로그). 테스트 전용 고정25ms 시계를 사용했다. 무음 실행이며 청취/자연 완주/특정 공급원 파괴 장면을 확인한 것은 아니다. 재실행 당시 명령과 검사 코드는 `extracted/cpp-aipow-1460-gui-check.py`에 보존했다. AGENTS의 HJOW-Athlon 실행 확인 예외를 적용했다.

## 산출물과 인계

Release SHA-256:

- `Netstorm.exe`: `131ae53971d14953a1845b03401c9991019b438d2f16c29d61dc302fd38d8780`
- `R.exe`: `4b064fe7328e1bfea26ca9cafdbad327d037bf218ab0773c8e24093a13e3a9c6`

R 서버 소스는 바뀌지 않았으며 공통 라이브러리 재링크에 따른 해시다. ZIP은 만들지 않았다(최신 ZIP1431은 제품1428). 실제 GUI 실행 전후 원본1392파일의 해시가 불변이고 AGENTS.md·originals/originalCD·기존 fixture·README 개요의 Git 차이는 없다.

WB/EL의 공유 `raw-ai-drop-actions.js`와 DN의 `RawAiDropActions.cs`에는 아직 최종 재검사가 없다. 각 인계의 WB-AIPOW-2/EL-AIPOW-1·DN-AIPOW-1에 승인 범위, 최종 인자/실제 에너지 연결·부족 후보 압축·다음 충분 후보·공급 소실/유지 회귀를 완료 기준으로 등록했다. 다른 판본의 제품 코드는 수정하지 않았고 그 판본의 실행 검증으로 세지 않는다. cpppj 전체 보내기 점검은 [1458](cpp-sendall-1458-20261210.md)의 정상 판정을 유지하며 webpj 무동작 원인은 여전히 별도 점검 대상이다.
