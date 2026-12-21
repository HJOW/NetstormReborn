# 생산 Deck 관측 sidecar와 설정 인자(E2900, EL-9-75)

HJOW-Athlon, Node v26.13.0. 전체 Session 덤프에 없던 Player 생산 Deck(블록당 352바이트)을 같은 MCP 응답 끝의 새 sidecar로 C++에서 읽고, 같은 입력의 JS 재생과 비교한다. 연결 Registry 판 3과 같은 방식이며 제품 소스·라이브러리는 바꾸지 않았다.

## 변경

- C++ 관측기 `elecpj/tools/lan-scene-oracle/observed-production-deck.{cpp,h}`: 관측 전용 TU가 `RawProductionDeckStorage`의 비공개 블록 표를 읽는다(표준 헤더를 먼저 포함한 뒤 접근 지정만 연다). 청크 지도 바로 뒤에 붙는다(CMake 옵션 `LAN_SCENE_RECORD_PRODUCTION_DECK`, 청크 지도 선행 필수).
- 수집 `capture-cpp-lan-scene.py --production-deck`(청크 지도 선행)와 `--extra-setting 키=값`(세 Client의 `--set` 문자열 끝에 추가, 반복 가능). 포장 `pack-cpp-lan-socket-fixture.py --production-deck`는 같은 응답 해시·분리를 다시 검증하고 `productionDeck` 선언·출처를 manifest에 남긴다.
- 분리 `elecpj/tools/cpp_production_deck_observation.py`, JS 읽기 `cpp-lan-socket-input.mjs`, 덤프·파서·비교 `elecpj/tools/cpp-production-deck.mjs`, 시험 `cpp-production-deck.test.mjs` 4/4, 재생 시험(`cpp-runtime-crt-start.test.mjs`)의 begin·settled 비교.
- 비교 규칙: 블록 수·토큰·**의미 있는 바이트**(현재 개수만큼의 5바이트 항목과 +0x14c~+0x15f 고정 필드)는 차이 0이어야 한다. 개수 밖 구간은 새 할당 직후의 힙 잔여 바이트다. C++는 `41 50 NN 00` 같은 잔여를 갖고 JS는 0이며 어느 쪽도 쓰기 전에는 읽지 않는 값이라 `residue`로 따로 세어 숨기지 않되 실패로 보지 않는다.

## 수집·재생

현재 CPP로 `--remote-income --production-deck --extra-setting getTeleportTechFree=0`을 수집했다(세 창 정상 종료 0/0/0, 공격·포획·희생 없음, 신전·골렘·다리·수입 SP +200). 새 정규 fixture `elecpj/tests/fixtures/cpp-lan-socket-input-e2900`(107파일·4.4MB)와 시험 `실제 세 LAN 앱의 독립 입력 e2900는 …`(종료 프레임 6,890·작업 21,707)이 통과했다(239초): 세 역할 begin·settled의 Session·Gameplay·표면·State·Registry와 **생산 Deck의 의미 바이트 차이 0**(C++ Deck은 항목 1·개수 1, 힙 잔여 242~247바이트만 residue).

## 한계와 다음

- 이 수집의 `getTeleportTechFree=0`은 JS 기본값과 같아 설정 반영 경로가 시험되지 않았다. 재생기는 부팅 설정의 정해진 키만 추출하고(`cpp-startup-config.mjs`) JS 앱 설정에는 적용하지 않는다. 다음은 부팅 설정을 재생 앱에 적용한 뒤 `getTeleportTechFree=1`·금지 목록·작업장 생산 수집을 같은 방식으로 대조하는 일이다(EL-9-76).
- Electron 전체(9그룹): 일반 4,050/4,051, e2895·e2897·e2900 각 1/1, 과거 LAN 15건 기존 실패. 일반 1건 실패 `netstorm-mcp-server.test.mjs`(고정 포트9222의 첫 MCP 목록 빈 응답)는 단독 재실행에서 통과한 기존 간헐 문제(0.1 미해결 원인 ②, E2636)다. 변경과 무관하며 성공 회차로 합산하지 않는다. 원시 `extracted/reg-20261222-e2900/`.
