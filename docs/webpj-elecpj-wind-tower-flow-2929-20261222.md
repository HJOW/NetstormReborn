# E2929 — 윈드 타워 우클릭·25/29BYTE·완공·4면 방어 통합 시험 (WB/EL-CP1546-4)

## 범위

CPP1534 `CampaignWindTower_RightClick`의 JS 대응 시험 `webpj/tests/campaign-wind-tower.test.mjs`를 더했다. 새 게임 규칙이나 제품 코드 변경은 없다. 이미 구성 요소별로 시험된 다음 단계를 한 흐름으로 잇는다.

1. 원시 저장의 Chaff·Terr00~19 스트림에서 공장 TYPE 124의 내용물 끝에 준비 부품 TYPE 142를 삽입한다(cpppj `tests/ReadyConstructionInput.h`와 같은 스캔 폭). 삽입 뒤 `refreshFortObjectRecords`로 객체 해석을 다시 만든다.
2. `CampaignGameWorld`로 TheWarBegins를 읽고 실제 로컬 로그인을 완료한다.
3. 실제 Pop으로 에너지 공급원(76)과 윈드 원소 공급(75)을 놓는다. 위치는 cpppj `GeneralConstructionPoint`·`CommandPlacementPoint`와 같이 현재 `mayPlaceConstruction`이 처음 허용하는 칸이다.
4. `CampaignCursor`로 내용물 142를 잡고 `CampaignUserInput`의 우클릭을 0·1·2·3회 보내 방향 0·2·4·6을 만든 뒤 좌클릭 Drop으로 25BYTE(`0x3e`) 요청을 만든다.
5. 같은 25BYTE를 `RawPacketDispatch`의 Session 건설 수신기에 분배해 29BYTE 통지의 서버 SID를 읽는다.
6. 생긴 Builder(134)의 실제 경로를 끝까지 진행하고 건설 Form(30)·표시 Form(17)을 완료한다.
7. 완공된 객체의 TYPE 142·VTable `0x50ead0`·현재 프레임의 방향 코드 `L/M/N/O`를 확인하고, 지상 객체(133)를 네 면에 놓아 `rawWindTowerDefense`가 선택한 방향만 방어함을 확인한다.

## 결과

방향 0·2·4·6 네 시험이 Node 26.13.0과 22.x에서 통과했다. 기존 시험·fixture·제품 코드는 바꾸지 않았다.
