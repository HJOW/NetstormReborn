# 실제 LAN 신전·작업장 생산 재계산 C++ 부분 대조 (E2071)

E2069의 Factory가 빈 전투 입력에 이어 실제 공장과 내용물이 있는 입력을 확인했다. HJOW-Athlon에서 격리된 사용자 자료로 개발 Electron 두 창을 띄워 실제 로컬 TCP 대기실과 전투에 들어간 다음, 사제 메뉴와 마우스로 신전과 작업장을 건설하고 작업장 메뉴에서 유닛을 생산했다. 공격·포획·희생·승리 검사는 수행하지 않았다. 같은 게임의 Host에서 신전 완공, 작업장 완공, 생산 완료 직후 현재 공장 목록·종속 50바이트 슬롯·TYPE 플래그·허용 상태·덱을 복사하고 제품 `production.refresh(owner)`를 한 번 명시 호출해 전후를 관측했다. 관측 시점의 덱은 이미 최신이어서 세 경우 모두 호출 전후 내용이 같았다.

두 차례 실제 창 실행 모두 양쪽 정상 종료(종료 코드 0), 오류·콘솔 오류·외부 HTTP 요청 0, 대기실·게임 TCP 포트 3개 재바인드에 성공했다. 첫 실행은 신전 기본 생산의 허용 상태만 기록하여 C++ 입력으로 사용하지 않았고, 두 번째는 실제 포함된 TYPE77의 허용 여부까지 기록했다. 두 번째 실행의 세 시점에서 공장 수는 1·2·2였으며 마지막에는 TYPE77 내용물이 작업장에 있었다.

두 번째 관측의 실제 Factory·종속 SID와 각각의 50바이트, 목록 순서, 선택된 TYPE 플래그·허용 여부·설정·Deck 352바이트를 독립 C++ `RawCampaignProductionBindings::Refresh`에 입력하자 재계산 후 Deck 전체가 세 경우 모두 실제 Electron과 일치했다. C++ Pool은 같은 SID와 연결을 할당해 원시 슬롯을 복사했지만, 사용하지 않은 다른 TYPE·프레임·셰이프와 World 상태는 합성 입력이다. 실제 C++ 전체 LAN 전투나 다른 시간대의 전체 공장 상태를 비교한 것은 아니다. Electron 게임 난수는 명시 재계산 전후 유지됐고 C++ 관측기는 난수를 비교하지 않는다.

- 실제 두 창 검사 2/2, C++ Release 빌드, 관련 검사 Node26·22 각 18/18, Electron lint·대응표·경계 통과. 관측기 SHA-256 `df67fe876a85f4a4827b08fc37d31944edc06141dd2bed4111fdd3f34bc23ed9`.
- [실제 입력·결과](../elecpj/tests/fixtures/factory-production-e2071.json) · [C++ 결과](../elecpj/tests/fixtures/factory-production-cpp-e2071.tsv) · [검사](../elecpj/tests/factory-production-cpp.test.mjs). 원시 결과와 화면은 `extracted/e2071-factory-window1/`·`extracted/e2071-factory-window2/`다.
- 재생: `cmake --build extracted/populated-deck-load-oracle --config Release`, `node elecpj/tools/factory-production-input.mjs extracted/e2071-factory-window2/report.json | extracted/populated-deck-load-oracle/Release/factory-production-oracle.exe`. 실제 창 관측은 `NETSTORM_LAN_TEST_PRODUCTION=1`·`NETSTORM_LAN_TRACE_PRODUCTION=1`로 `elecpj/tools/smoke-lan-battle-start.mjs <새 결과 폴더>`를 실행한다. 도구가 각 실행의 사용자 자료를 결과 폴더로 격리한다.

비항등 TypeNames 변환, 생산 항목의 자연 변경 순간과 다른 공장·금지 조합, 동일한 C++ 전체 LAN 전투 및 Client 차이 원인은 후속이다. 부분 대조만으로 상위 작업을 닫지 않는다.
