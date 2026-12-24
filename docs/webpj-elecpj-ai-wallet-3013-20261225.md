# E3013 — 1-5 장면의 AI 지갑 재확인(WB-AIPROD-2·EL-AIPROD-2) (2026-12-25)

작업 PC HJOW-Athlon. cpppj 1573이 1-5 Thundering Power의 아군 AI 워크샾 업그레이드에서 지갑이 −1300까지 내려간다고 기록했다([발생 내역](exe/cpp-ai-negative-sp-evidence-1573-20261224.md)). 웹 공유 소스는 E2845~E2850에서 배치·업그레이드 관문과 이중 청구를 이미 고쳤으므로, 같은 장면에서 음수가 나오는지만 확인했다. 제품 코드는 바꾸지 않았다.

## webpj — 실제 Chromium

새 도구 `webpj/tools/observe-ai-wallet.cjs`가 매 프레임(고정 25ms) 모든 AI 본체의 지갑(+0x2d8)을 읽는다. 아군 AI는 개선 전략, 마지막 행만 기존 전략이다.

| 미션 | 프레임 | 최저 지갑 | 음수 | 로컬 워크샾 최고 단계 |
| --- | --- | --- | --- | --- |
| 1-1 thewarbegins | 8,000 | 0 | 없음 | 2 |
| 1-2 masterofwhirligigs | 8,000 | 0 | 없음 | 2 |
| 1-3 savetheisland | 8,000 | 0 | 없음 | 2 |
| 1-4 fragilefortune | 8,000 | 200 | 없음 | 2 |
| 1-5 thunderingpower | 8,000 | 0 | 없음 | 2 |
| 1-5 thunderingpower, 기존 전략 | 8,000 | 100 | 없음 | 2 |

1-5에서 워크샾 업그레이드 비용은 요청 때 한 번만 빠졌다(예: 프레임 2750에서 1700 → 700, 그 뒤 완료 시점의 추가 차감 없음).

## elecpj — 새 Windows x64 ZIP

`smoke-ai-natural-packaged.mjs`에 미션·프레임 인자를 더해(두 장 브리핑과 중간 안내 처리 포함) E3014의 압축 해제본에서 1-5를 8,000프레임 돌렸다. 최저 지갑은 아군 400·적 300, 생산 예약 34건(적 21건)이 모두 비용 이상 지갑에서 시작했고 적 유닛 21기가 완공됐다. 오류 0, 외부 HTTP 0, 정상 종료 1회다.

cpppj는 아직 차단을 구현하지 않았다. CP-AIPROD의 계약이 정해지면 다시 대조한다.
