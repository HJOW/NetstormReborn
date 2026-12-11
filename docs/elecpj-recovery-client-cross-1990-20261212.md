# CPP·Electron 실제 복구 Client 판정 교차 — E1990

E1989의 교차 도구에 창 없는 실제 CPP `ClientLanRecovery`·`ReadClientSavedStateImage`와 Electron `ClientLanRecovery`·`makeClientSavedStateReader`를 연결했다. 양쪽은 각각 새 임시 사용자 루트와 초기화된 실제 Player/Core 전역을 사용한다. CPP와 Electron이 각각 게시한 같은 Native·캡슐 자료를 복사해 두 Client에서 읽는다. 신뢰 자료는 실제 API·수학·정적 분석기이며 guest 모듈을 실행하지 않는다.

빈 LAN의 정상·전투 ID 불일치·포트 불일치, MOD LAN의 정상·seed/전투 ID/구성 해시 불일치·예상 전투 누락·강제 MOD 비활성·고정 시각 차단, seed 0의 정상·불일치, 일반 저장의 예상 LAN 거절, 손상 기록 거절을 총 27건 실행했다. 가능한 경우 CPP 생성 기록과 Electron 생성 기록을 각각 사용한다. 정상은 원문 반환 시각 123456, 차단은 반환 0이어야 한다.

각 건에서 반환값·거절·준비 여부·복원 owner/subscriber·이름 고리·신뢰 검증 선택·오류 안내의 첫/두 번째 소비, Player 1,620바이트·Core 장부 144바이트 전체를 비교한다. 준비된 전투 사본은 전투 ID·seed·패키지 수·구성 해시·광고 포트·오류 ID도 비교한다. 차단 시 양쪽 모두 Player·Core·복원 전역·이름 고리가 유지돼야 한다.

Node26·Node22 교차 스크립트 각 전체 통과, Electron lint와 정기 웹 Node26 전체 7,331/7,331(166,453.14ms, 실패·취소·skip·todo 0)이 통과했다. 실행 명령과 같은 MSVC 라이브러리 조건은 [기록 교차 문서](elecpj-recovery-record-cross-1989-20261212.md)와 같다. 이는 고정된 27개 Client 입력의 직접 교차 결과이며, 실제 두 창의 LAN 연결·장기 전투·모든 사용자 MOD 조합을 뜻하지 않는다.
