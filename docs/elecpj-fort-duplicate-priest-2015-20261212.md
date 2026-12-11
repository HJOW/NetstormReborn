# 멀티플레이어 새 섬의 사제 중복 — E2015

사용자가 제보한 멀티플레이어 메뉴의 새 섬에는 파란 사제가 두 명 표시됐다. 수정 전 [실제 Electron 화면](../extracted/e2014-lan-takeover-attempt2/Host/multiplayer-options.png)과 원본 [멀티플레이어 화면](../screenShots/mainMenu%20-%20Multiplayer.png)을 비교했다. 창 없는 실제 제품 설치 경로를 추적한 결과, 섬의 `populateAlternate`가 사제 한 명을 생성한 뒤 `preparePriests`의 지역 수집이 빈 목록을 반환해 `populateInitial`이 두 번째 사제를 생성했다.

원인은 목록 공유 연결이다. 실제 사제 Pop은 장기 `sharedPriests`에 기록하지만 `RawFortPriestPreparation.collect`는 독립 `priests`를 읽고 있었다. 현재 공유 목록을 선택하고 C++ `RawFortPriestPreparation::Collect`처럼 반복마다 목록과 개수를 다시 읽도록 수정했다. 기존 Fort의 사제를 임의 삭제하지 않으며 원래의 지역 선택·소유자 정리 규칙을 유지한다.

수정 뒤 실제 개발 Electron 두 창을 독립 사용자 폴더로 열어 양쪽 새 Fort의 할당 슬롯에 TYPE158 사제가 각각 한 명이고 소유자가 1임을 확인했다. 호스트 화면은 [수정 후 화면](../extracted/e2015-fort-priest-actual/Host/multiplayer-options.png)이다. 두 창은 이어서 실제 LAN 전투 State14·Ready에 도달했고 정상 종료 코드 0과 세 TCP 포트 재바인드를 확인했다. 페이지 오류·콘솔 오류·외부 HTTP 요청은 없었다. 시험 원시 자료는 `extracted/e2015-fort-priest-actual/report.json`이다.

새 Fort 설치의 실제 생성 순서·공유 목록 교체·원본 사제 준비 기계어 관측 13입력을 포함한 집중 검사는 Node26·Node22 각각 11/11 통과했다. 웹 Node26 전체 7,335/7,335, 웹·Electron lint와 운영 빌드, 양쪽 대응표·호스트 경계가 통과했다. 창 실행은 AGENTS.md의 확인 또는 호스트 예외 조건을 따른다.

후속 정기 Electron 전체 회귀 E2016은 3,246/3,246 통과했으며 실패·취소·skip·todo는 0이다.
