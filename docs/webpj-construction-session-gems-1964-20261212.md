# Native 제품 Session 보상 본체 — E1964

CPP `ConnectGemReward`와 Buried 후처리 분기에 맞춰 Native Session이 같은 장기 `RawGemReward`와 저장소의 `RawBuriedPostPop`을 빌리도록 했다. Session의 공통 후처리 분배에는 같은 풀의 장기 Buried 본체를 등록하고 Session 반납 때 그 등록만 해제한다. 독립 typed 분기의 기존 Session 소유 본체와 훅은 유지한다.

실제 제품 Client와 Native Session에서 보상 본체·Buried 후처리의 객체 정체성을 확인했고, 기존 typed 보상 검사와 제품 세션 검사를 함께 실행했다. 검사는 보상 모듈의 선행 Fence 준비 상태를 명시한 조립 장면이며 실제 게임이나 창은 실행하지 않았다.

제품 저장소의 보상 추첨·너겟 보충 콜백과 Session 건설 Runtime 자동 대여는 후속이다.

웹 연관 34/34, 제품 연관 Node26·Node22 각 15/15, 웹 번들 일치 1/1, 양쪽 lint/build·대응표·공유 경계가 통과했다. Electron 전체 3,212/3,212(202,209.0094ms), 실패·취소·skip·todo 각 0이다. 웹 번들 6,121,255바이트, Electron 번들 7,579,441바이트다.
