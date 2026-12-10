# E1876 — AI 에너지 부족 위치 건설: 원인 규명과 배치 직전 재검사 (WB-AIPOW-1~2)

2026-12-10, HJOW-Athlon. 사용자 제보 “적 AI가 에너지 공급원이 부족한 위치에도 건설한다”(webpj)를 조사했다. 공통 계약은 [user-reports](user-reports-sendall-ai-energy-20261210.md) 3절·5절이다.

## 조사

실제 Chromium 스커미시(AI 3명, 모두 적, 난이도 3, 450초)에서 `RawAiDeployment.place`의 **모든 AI 배치 시점**에 현재 에너지를 같은 `RawEnergySupply`로 판정해 기록했다(임시 탐침, 커밋하지 않음). 529건 중 12건이 부족 상태였고 모두 실제로 생성됐다.

| 경로 | 원본 | 이번 관측 | 처리 |
| --- | --- | --- | --- |
| 저장 후보 실행(`RawAiDropActions.run`, 004162e0) | 후보를 저장한 뒤 공급원이 사라져도 다시 검사하지 않는다([CP1459](exe/cpp-ai-energy-1459-20261210.md)) | 재검사를 넣은 뒤 부족 배치 0건 | **수정(승인됨)** |
| 수집자의 본섬 임의 배치(`RawAiCollectors.ensure → placeInHome`, 00415920) | **에너지를 아예 검사하지 않는다.** `mayPlace`만 보며 cpppj `PlaceInHome`도 같다 | **부족 12건 전부 이 경로, 전부 `windWalker`(TYPE 137, 남은 요구 `Ws`)** | **보류 — 사용자 결정 필요(D12)** |
| 다리·워크샾류·제네레이터·배터리 배치 | — | 부족 0건 | — |

즉 눈에 띄는 “에너지 없이 생긴” 대상의 후보는 AI의 Wind Walker다. 사람은 같은 판정(`Ws`)으로 커서 배치가 막히지만(코드 근거, 클릭 시험은 하지 않음) AI의 이 경로는 원본부터 검사하지 않는다. 계약 1절 2번(원본에도 있는 동작은 임의로 고치지 않는다)에 따라 이번에는 바꾸지 않았다. 사용자의 승인(CP1460)은 저장 후보의 재검사에 대한 것이다.

## 변경

- `webpj/www/core/raw-ai-drop-actions.js`: 배치 요청 직전에 최종 TYPE·좌표·현재 owner 로 `hasEnergy`를 호출한다. 부족하면 배치·비용 없이 후보만 압축하고 다음 후보를 시도한다.
- `webpj/www/core/raw-campaign-session-motion-runtime.js`: 커서·후보 평가와 같은 `energySupply.evaluate`에 결선한다.
- 추가 난수·타이머는 없다. 공급이 유지되는 경로의 순서는 같고, 부족해진 경로만 이전 결정론 결과와 달라진다(승인된 원본과의 차이).

## 검증

- `tests/ai-drop-actions.test.mjs`: cpppj 1460의 네 사례를 옮겼다(실제 에너지 몸체의 공급 소실/복구, 부족 뒤 다음 충분 후보, 최종 인자, 장치 누락). 수정 전에는 네 사례가 모두 실패했다. 전체 23/23.
- `tests/raw-campaign-session-ritual.test.mjs`: Session 결선이 실제 공급 판정과 같은지 단언한다.
- 웹 전체 7,198/7,198(Node26)·Electron 전체 3,114/3,114·Electron lint/빌드/대응표 통과.
- 고정 시각 L2/L3는 24 통과·33 건너뜀·9 실패다. 9건은 E1876 소스를 뺀 상태와 오늘 작업 전(`5363aa5f4`) 웹 소스에서도 같은 픽셀 수로 실패해 이번 변경과 무관한 기존 실패다([WB-L3-1](../LEFT_JOBS.webpj.md#user-reports-20261210)). 따라서 이번 변경의 L3 영향은 **통과하던 24건이 계속 통과한다는 범위까지만** 확인했다.
- 제보 장면 자체를 사용자의 화면으로 재현한 것은 아니다. Electron 실제 창 확인은 EL-AIPOW-1이다.

## 후속 결정(2026-12-10)

사용자가 위 표의 보류 경로(D12)에도 에너지 검사를 추가하라고 지시했다. 구현 규칙은 [공통 계약 6절](user-reports-sendall-ai-energy-20261210.md)이며 이 단위의 코드에는 반영하지 않았다.
