# E2979 메타 NSInfo 패널 CPP 픽셀 대조와 돌 단추 외곽선 색 수정 (EL-9-46 일부, 2026-12-23)

## 결론

- 같은 메타 상태(elecpj 내장 서버 + CPP `Netstorm.exe` Client, 같은 구역 1, elecpj 영어)에서 두 구현 화면의 NSInfo 패널(왼쪽 0~175×768)을 픽셀 대조했다(`elecpj/tools/smoke-meta-cpp-cross.mjs`, `CROSS_LANGUAGE=1 CROSS_CASE=elec-server-first`, CPP 메타 진입 450프레임 뒤 화면과 같은 시점의 elecpj 화면).
- **결함 수정(공유 웹 소스 + elecpj):** 첫 대조(`extracted/meta-nsinfo-1`)에서 스크롤 위·아래 단추 테두리 20픽셀씩이 CPP (54,51,53), elecpj (128,128,128)로 달랐다. cpppj는 모든 돌 단추에 `ButtonColors`(검정 basic[0]·흰 basic[7]·외곽선 = 명명 색 RGB (55,51,54)의 번호, 전역 005bec38)를 쓰는데, 웹·elecpj의 창 돌 단추 상태 8곳(웹 대화 창·송금 창·HUD 생산 메뉴, elecpj 로그인 창·Multiplayer 옵션·Fort 이름·시나리오 메뉴·편집 섬 창)이 외곽선에 회색 basic[8]을 썼다. 웹 메인 메뉴 돌 단추는 이미 (55,51,54)였다. `webpj/www/core/palette-colors.js`에 `stoneButtonPalette(colors)`를 두고 8곳을 이것으로 바꿨다. 시험 `webpj/tests/palette-colors.test.mjs` 1건 추가.
- 수정 뒤(`extracted/meta-nsinfo-2`) 남은 차이는 487픽셀로, 모두 이름 행의 노랑↔흰색 교환(각 창이 자기 이름을 노란색으로 강조)이다. 머리(Main Server·Players in Zone 1)·행 위치·글자 모양·스크롤 막대는 같다.
- Electron 대응표 `HudNsInfoMeta` 행을 port로 판정했다. `HudPlayerButtonDraw`·`NativeNsInfoInput`은 partial 유지: 링 착석 뒤 PlayerInfo 단추의 CPP 화면 대조와 입력 순서 대조가 남는다(CPP 화면은 진입 직후 환영 창과 높은 카메라에서 내려오는 중이라 착석 좌표를 고정하지 못했다, `cpp-meta-550.png`).

## 검사

- 웹: lint, 운영 빌드(번들 같은 커밋), 대화 창·송금·생산 메뉴·팔레트·돌 단추 관련 78/78 + 팔레트 시험 3/3, `port-map`·`port-map-session`·`elecpj-separation`·`bundle-fresh` 12/12.
- Electron: lint(전체), 운영 빌드, 로그인 창·Multiplayer·Fort 이름·시나리오·섬 창·NSInfo 관련 93/93, 호스트 경계 일치, `port-map` 원천 일치.
- 실제 창: 교차 `elec-server-first` 통과(수정 전·후).

## 정기 Electron 전체 회귀 (E2980)

E2976·E2978·E2979의 3개 비회귀 단위로 도래했다(E2977 Node22 회귀는 세지 않음). 소스 `9468694fe`(20261223-68)에서 실제 창 시험과 겹치지 않게 실행: Electron 전체 4,075/4,075, 실패·취소·skip·todo 0, 1,310초.
