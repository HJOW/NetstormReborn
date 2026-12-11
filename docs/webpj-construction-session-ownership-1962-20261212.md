# Native 제품 Session의 섬·소유권 본체 — E1962

제품 Native Session은 별도 섬 실행기를 만들지 않고 같은 장기 건설 owner의 `RawIslandRuntime`을 빌린다. 신전 소유자·지역 조회·투표도 `RawCampaignOwnership.native`를 통해 같은 장기 본체로 보내고, 다른 파생 소유자만 현재 Session의 사제 분배기를 사용한다. typed Session의 기존 독립 조립은 유지한다.

실제 제품 Client/Session 조립에서 같은 섬 실행기와 신전 소유자 본체의 정체성을 확인했고, 독립 typed Session 및 기존 소유권 검사를 함께 실행했다. 실제 게임이나 창은 실행하지 않았다.

제품 저장소가 보유한 소비 콜백의 장기 owner 전환 및 Session 건설 Runtime 자동 대여는 후속이다.

웹 집중·연관 57/57, 제품 연관 Node26·Node22 각 11/11, 양쪽 lint/build·대응표·공유 경계가 통과했다. 웹 Node26 전체 7,330/7,330(161,904.5375ms), 실패·취소·skip·todo 각 0이다. 웹 번들 6,121,180바이트, Electron 번들 7,579,366바이트다.
