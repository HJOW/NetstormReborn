# 항목이 있는 덱의 기존 C++ 대조 범위 재검사 (E2048, 2026-12-12)

`general-battle-local-fort.test.mjs`는 원본 `TEST01.fort`를 읽는 C++ 실제 `RawCampaignSession::Impl::Login::LocalFort`의 저장 관측 32건을 같은 입력의 JS Session과 전체 비교한다. 입력 자산·C++ 출처와 관측 해시는 [메타데이터](../elecpj/tests/fixtures/general-battle-local-fort-cpp-20261205.jsonl.json)에 있다. 이 시험은 독립 장치를 사용하며 GUI·소켓 전투 장면은 실행하지 않는다.

보호 원본의 Deck 섹션은 길이 193바이트, 첫 바이트는 항목 수 48이다. 기존 관측의 정상 사례 0은 fullDeck=0이며 C++와 JS의 최종 Deck count가 모두 0이다. 사례 27은 fullDeck=1이며 양쪽 최종 Deck count가 48이고 전체 352바이트가 일치한다. fullDeck 경로는 저장 항목을 복원하는 대신 전체 덱을 구성하므로, 이 48개 일치를 저장 항목의 일반 복원으로 해석하지 않는다. 32사례 전체·관련 경계 시험은 Node26·Node22 각 40/40 통과했다.

따라서 항목이 있는 저장 Deck의 일반 로드 결과 및 동일 조건 전체 C++ LAN 전투의 지형·호출 순서는 여전히 확인해야 한다. E2045의 빈 Deck 실제 TCP 관측과 이 독립 시험을 하나의 전체 장면으로 합치지 않는다. 원본 파일은 읽기만 했다.
