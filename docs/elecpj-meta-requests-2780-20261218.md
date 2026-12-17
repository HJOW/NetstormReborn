# elecpj 메타 대화 명령·정렬 메뉴 (E2780, 2026-12-18)

- `RequestMenu`(011c): 메타 대화창 단추가 87h 274바이트(`GET`+섹션)를 현재 연결 11로 보낸다(`client-meta-requests.js`, cpppj `WriteRequestMenuPacket`).
- `RefreshPlayers`(011e): 현재 CS 40참가자 이름표를 같은 번역·기술 합계로 다시 만들고 정보창을 갱신한다(cpppj 004d7181).
- 두 창 관측: 정보창 "Sort By" → "Show Only Changed Options"를 고르면 바뀐 옵션·금지 유닛만 남는다(오류 0).
- 남은 것(EL-9-25): 서버 HTML `<meta>`의 `Zsend` 세 문자열 송신, PlayerInfo의 시작/추방 단추 화면 관측.

검사: `client-meta-requests.test.mjs` 2건, 네트워크 Client·메타 상태 시험 44/44, `lint`·`build`·`port-map`·`boundaries` 통과.
