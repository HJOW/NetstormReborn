# 생산 덱 다열 배치 — 네 프로젝트 공통 결정

2026-12-12 사용자 결정: **유닛 생산 항목이 24개를 넘으면 최소 2열을 보장한다.** cpppj·dotnetpj·webpj·elecpj 모두 적용한다. 원본 10.78의 자동 배치와 의도적으로 달라지는 표시 개선이다.

## 적용 규칙

- 유닛 격자의 기존 자동 열 수를 계산한 뒤, 실제 표시 대상 항목이 25개 이상이면 열 수의 하한을 2로 한다. 기존 계산이 3열 이상이면 그대로 유지한다.
- 항목 0~24개, 고정 다리 격자, 다리 후보 수 2/4/6개, 슬롯 순서·내용물 SID·생산 재고·취득/반납·비용·난수는 기존 규칙을 유지한다.
- 편집 모드와 일반 게임에 같은 규칙을 쓴다. 24개 초과 판정은 실제 표시 대상 개수이고, 빈 슬롯은 기존처럼 슬롯 번호 최댓값+1을 기준으로 배치를 계산하며 별도 압축/정렬은 추가하지 않는다.
- 화면 크기 변경, 내용물 추가/삭제, 부모 재부착 때 같은 규칙으로 다시 계산하고 실제 클릭 영역과 아이콘 위치도 새 격자를 따른다.
- 설정·fort/english·LAN 패킷 형식은 바꾸지 않는다. 새 사용자 옵션을 추가하지 않는다.

## CP1464 비교 근거

작업 PC와 마지막 원본 분석 PC는 **HJOW-Athlon(192.168.0.94)**이다. 기존 `extracted/refined/originals/`를 유지했고 REA/Ghidra 12.1.4로 원본 `0043e1e0`을 읽었다. 새 분석의 임시 DB는 닫았으며 기존 디컴파일 파일은 수정하지 않았다. 원본 SHA-256은 `a305414cfe0b94494bb32fef2b359e920e9daba225e0821b76aea1f9f8e7d236`이다.

원본은 `ceil(격자 폭 / 격자 높이 × sqrt(슬롯 최댓값+1))`로 열 수를 정한다. 따라서 같은 48개도 화면이 높거나 다리 영역이 작으면 1열이 된다. 다리는 이 계산을 쓰지 않는 고정 2열 격자다.

| 논리 화면 / 다리 수 | 원본 유닛 48개 열 수 | 개선 후 목표 |
| --- | --- | --- |
| 800×600 / 6 | 2 | 2 |
| 1024×768 / 6 | 2 | 2 |
| 1024×768 / 2 | 1 | 2 |
| 1280×1024 / 6 | 1 | 2 |
| 640×480 / 6 | 3 | 3 |

`tools/decomp_deck_columns.py`는 원본 x86·실제 ceil/ftol을 두 x87 정밀도에서 실행한다. 화면 7종×다리 수 4종×유닛 개수 6종 및 고정 다리 격자 **196입력**의 전체 노드·생성 항목·부착 호출을 새 fixture로 보존했다. UI에서 고르는 다리 수는 2/4/6이며 8은 raw BYTE3의 추가 계산 경계다(지원 설정으로 세지 않음). 기존 170행 fixture는 유지한다.

- [원본 관측·출처](../cpppj/inventory-deck-columns-1464.json)
- [새 독립 fixture](../cpppj/tests/fixtures/inventory-deck-columns-1464-x86.tsv)
- REA Evidence: `extracted/cpp-deck-columns-1464-rea.json`, `ev_f4fab5ad168285c77edaf2f5275c85f0c9132ca6544830f4a44dde050c4262f5`.
- 실제 제품1462 편집 검사: `extracted/cpp-deck-columns-1464-live5/`. 1024×768·800×600은 2열, 1280×1024는 1열, 모두 유닛48·다리6·유닛/다리 실제 클릭 정상·프로세스 종료0이었다. 보호 원본 두 폴더·fixture·AGENTS 해시는 불변이다.
- 초기 검사 도구 실패도 `...-live/`~`...-live4/`에 보존했다. 복사된 Editor 장부의 root identity, 모달 닫기 전 검사, 라벨로 찾을 수 없는 Done, 편집에 없는 Game 라벨이 원인이었으며 제품 변경으로 세지 않는다.
- 원본 작은 다리/높이별 결과는 격리 x86 관측이고 새 원본 GUI 실행 결과가 아니다. 기존 E2050 원본 GUI(1024×768·48개·다리6)의 2열 관측은 유지한다.

## 판본별 적용과 완료 기준

- cpppj: CP-DECKCOL-1a 비교196입력·실제 편집3화면·1-1 일반 생산 경로 완료. 집중 검사17/17·새 원본196입력 전체 바이트/호출 대조가 통과했다. CP-DECKCOL-1b/1465에서 새 최소2열 규칙과 일반 게임·편집 클릭/재고 회귀를 완료했다.
- dotnetpj: `InventoryGump.cs`, `ProductionInventoryBindings.cs`, `HostProductionWindows.Children.cs` 등 해당 제품 소비자에 반영한다. DN-DECKCOL-1로 인계하고 중단 상태·기존 재개 순서를 유지한다.
- webpj·elecpj: E2050의 원본 자동 배치 복원과 이번 최소2열 개선은 다른 작업이다. 공유 `inventory-gump.js`·`client-inventory-grid.js`·`client-production-panel.js`·`client-production-assembly.js`를 대조하고 WB-DECKCOL-1·EL-DECKCOL-1로 인계한다. 웹에 없는 Edit는 Electron만 검사한다.
- 각 판본은 24/25/48개, 화면 높이·화면비, 다리2/4/6, 추가/삭제/재부착/크기 변경, 두 열의 실제 클릭·취득/반납·재고, 기존 3열 유지와 공통 수명 회귀를 확인한다. 다른 판본의 통과를 자체 검증으로 세지 않는다.

## 1464 검증 결과

집중 대상 `netstorm_inventory_deck_tests`를 추가해 **17/17, 실패0**을 확인했다. 기존170행·새196행의 격자 전체 바이트/항목/호출, 실제 트리 수명·항목 적중·점멸110행·Deck/재고/부모 수명을 포함한다. 처음 시작한 대형 `netstorm_tests` 빌드는 관련 없는 검사 컴파일 범위가 커져 자기 CMake PID23128의 자식만 정리한 뒤 집중 대상으로 전환했다. 전체 솔루션 통과로 세지 않는다.

일반 게임은 `extracted/cpp-deck-columns-1464-normal3/`에서 1-1의 실제 워크샾 건설→썬 캐논 연구→취득/배치(재고3→2)→반환 SID178의 사용 중264→일반8을 확인했다. 재활성은 배치 뒤0.969~1.158초로 Fast1초와 일치하고 종료0·보호 불변이다. 기존 하네스의 연구 메뉴 미도달2회는 별도로 보존했다. 새 `--construction-wait-frames 1800`으로 연구 전 건설 대기만 늘렸으며 연구 이후 입력/반환 간격은 유지한다. 실제 비교는 제품1462이고 최소2열 개선 후 회귀는1465에 남는다.

- [검증 요약·원시 해시](../cpppj/deck-columns-comparison-1464.json)
- 재검사: `python tools/decomp_deck_columns.py`, `cpppj/build/bin/Release/netstorm_inventory_deck_tests.exe`.
- 편집 실행 도구: `tools/testing/cpp-deck-columns-check.py --output <새 경로> --source-user <grid 맵이 있는 격리 홈> --game <게임 자료 사본>`.
- 일반 실행 도구: 격리 `NETSTORM_USER_DATA`를 지정하고 `tools/cpp_deck_reactivation_smoke.py --exe <Netstorm.exe> --output <새 경로> --expected-seconds 1 --construction-wait-frames 1800`.

## CP1465 구현·검증 완료

`InventoryGridNode.minimumTwoColumns`는 기본false인 호스트 표시 정책이다. 실제 유닛 격자만 true로 켜며, 첫 목록 순회에서 mask에 맞는 실제 항목 수를 따로 센다. 24개를 넘으면 기존 자동 열 수의 하한을2로 조정한 뒤 원본 행/칸 크기·슬롯 좌표를 계산한다. 슬롯 범위·재고·SID·비용·난수·파일/통신 형식은 바꾸지 않는다. 다리 격자는 기존 고정2열을 쓴다.

- Release `Netstorm.exe`·`R.exe` 빌드 성공, 집중 검사 **20/20·실패0**. 기존170행·새196행 원본 전체 대조도 유지했다.
- 새 정책: 빈 목록/1/24/25/48개, 빈 슬롯이 있는24/25개, 필터 밖 다리 제외, 다리2/4/6 고정 배치, 기존3열, 실제 공통 트리에서48개2열→높이 축소3열→24/25/0/48개 추가·삭제/재부착 및 이전 자식 반납을 확인했다.
- 실제 편집: 800×600·1024×768·1280×720·1280×800·1280×1024에서 모두 유닛48개/다리6개·유닛2열(칸 시작x=0/40)·두 종류 클릭 정상·프로세스 종료0이다. 원본과 같던1280×1024의1열은2열로 개선됐다.
- 실제 일반 게임: 1-1 워크샾 건설→썬 캐논 연구→취득/배치·재고3→2·SID176의 flags264→8, 재활성0.956~1.107초(Fast1초)·종료0을 확인했다. 편집/일반 각 실행의 보호 해시는 불변이다.
- [1465 검증·제품 SHA-256](../cpppj/deck-columns-1465.json). 원시는 `extracted/cpp-deck-columns-1465-*`이며 전체 솔루션·새 ZIP·일반 게임48개 자연 획득/캠페인 완주 증거로 확대하지 않는다.
- DN/WB/EL의 PORT_MAP에는 재대조 대기를 기록하고 기존 base를 유지했다. 이식 상태는 각 인계의 DN-DECKCOL-1·WB-DECKCOL-1·EL-DECKCOL-1이 기준이다.

집중 검사 실행 파일 사용법: `netstorm_inventory_deck_tests.exe`는 창 없이 위 격자/항목/점멸/재고 검사를 실행한다. `--list`로 검사 이름, `--filter <이름 일부>`로 일부 검사만 실행할 수 있다. 개발 검사 대상이며 기존 배포 파일 목록은 유지한다. 편집 도구의 `--minimum-two-columns`는 개선 후2열을 단언하며 `--screen 1280x720 --screen 1280x800`처럼 필요한 화면만 지정할 수 있다.
