# CP1461 — AI 수송 유닛의 본섬 배치 에너지 검사

2026-12-10, HJOW-Athlon. **CP-AIPOW-3 완료, 제품1461/11.01.** D12 사용자 승인과 [공통 계약 6절](../user-reports-sendall-ai-energy-20261210.md)을 적용했다. 원본00415920에는 없는 검사이며 의도적인 차이다. 마지막 디컴파일 호스트는 HJOW-Athlon이고 원문 변경·재디컴파일은 없다.

## 변경

`RawAiCollectors::PlaceInHome`은 공간 검사가 허용한 후보에 한해 같은 TYPE·좌표·현재 owner로 `hasEnergy`를 호출한다. 실제 Session은 커서·저장 후보가 사용하는 `energySupply->Evaluate`를 연결한다. TYPE별 분기나 별도 공급 장부는 없다. 일반 보충·취약 적 사제를 노리는 비행 수송자 모두 이 경로를 거친다.

부족하면 배치·비용 차감·생산품 소비·통지·로컬 음향 없이 다음 후보로 넘어간다. 최대20회와 시도마다 y→x 난수2회는 유지한다. 모두 부족하면 난수40회 뒤 미생성이며 충분한 경로의 순서·난수는 기존과 같다. 부족 후보의 거부로 이후 난수 열과 AI 행동이 달라지는 것은 승인된 차이이고 기존 결정론 fixture는 수정하지 않았다. 공간 허용 뒤 에너지 장치가 없으면 명시 오류다.

## 검증

- 새4건과 기존 집중 **38/38 통과**(`extracted/cpp-aipow-1461-final-tests.log`). 다음 충분 후보·현재 인자·20회/난수40회·무배치/무통지/무음향·장치 누락·실제 공급 소실/복구·무요구 TYPE를 확인했다. 기존 원본 에너지1058입력·가상표83개와 배치 행동도 포함한다.
- 첫 실행은 새 실제 공급 검사1건에서 `에너지 원본 요구 문자 진단`으로 실패했다(`cpp-aipow-1461-initial-tests.log`). 검사에서 소비 결과 표시인 대문자 `Ws`를 요구로 잘못 넣은 탓이며 실제 소문자 `ws`와 이를 각각 소비할 윈드 공급원2개로 교정했다. 제품 판정은 바꾸지 않았다.
- 실제 Session AI **27중26통과·기존 실패1**(`cpp-aipow-1461-session-tests.log`). `AiCarrierActionsUseActualWorldContentsAndLifetime`의 `포획 안내 실제 Player 이름 미연결`은1460에서 변경 전에도 확인한 실패로 유지한다. 실제 수집자 생성/완료·기존 생산·에너지 공급원 생성/삭제 검사는 통과했다.
- Release `NetstormCpp`·`NetstormRoot`·집중 대상·Session 대상의 지정4병렬 빌드 종료0. 제품 소스는 빌드 중 수정하지 않았다. 로그 `cpp-aipow-1461-build.log`·`cpp-aipow-1461-test-build.log`, warning/error 없음.
- 격리 자료/사용자 홈의 제품 GUI1회: MasterOfWhirligigs 진입 후 고정25ms 시계9.6→38.85초·정지0·Session 유지·종료0·타임아웃 없음(`cpp-aipow-1461-gui/summary.json`, 실행기 `cpp-aipow-1461-gui-check.py`). 원본1392파일 해시 불변. HJOW-Athlon 실행 예외를 적용했다. 자연 완주·특정 수송자 배치 장면·음향 청취 검증은 아니다.

## 산출물과 후속

Release SHA-256:

- `Netstorm.exe`: `1a124772c9f16c50b8d4961b1b59ea66f20922d347cb42b4a75431a5054896f5`
- `R.exe`: `dded78420067248bdf184b7e0317d3e98c2f7707a499fb6eea69ddaa60a7b7d8`

서버 소스 변경은 없고 공통 라이브러리 재링크만 했다. ZIP은 생성하지 않았다(최신1431은 제품1428). DN/WB/EL은 아직 미반영이어서 각 인계의 DN-AIPOW-2·WB-AIPOW-3·EL-AIPOW-2에 CPP 완료 근거를 연결했다. 다음 CPP 단위1462는 CP-MODSP-1이다. D1/D8/D11 보류·사용자 직접 확인·다른 판본 작업은 유지한다.
