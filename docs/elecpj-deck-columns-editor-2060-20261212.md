# Electron 편집 생산 덱 해상도·클릭 검증 (E2060)

EL-DECKCOL-1a를 완료했다. E2057과 같은 원본 기반 빈 맵을 별도 `NETSTORM_USER_DATA`에서 실제 Electron 창으로 열고 섬을 배치했다. 기존 도구 `elecpj/tools/smoke-editor-menus.mjs --production-grid-existing`를 확장해 편집 UI Options에서 실제 마우스로 800×600·1024×768·1280×720·1280×800·1280×1024를 선택했다.

각 해상도에서 시험 옵션의 다리2/4/6칸을 적용해 유닛48개·두 열·슬롯 위치와 고정 다리 격자를 15회 확인했다. 실제 불투명 픽셀을 읽기 전용 UI 적중 조회로 찾은 뒤 유닛 둘째 열 취득/취소와 재고 보존 5회, 다리 취득/취소 및 같은 SID 반납 15회가 통과했다. 페이지/콘솔 오류와 HTTP 요청은 없었다. [관측](../extracted/e2060-editor-grid9/report.json) · [실행 로그](../extracted/e2060-editor-grid9.log). 시험 옵션 입력은 슬롯 배치 검사용이며 설정 UI의 선택 동작을 검증한 것은 아니다. 도구 종료 코드는0이며 Electron 게임 프로세스 종료 코드 자체는 기록하지 않는다.

첫 시도 `e2060-editor-grid`~`grid5`의 일부 클릭은 시간 초과됐다. 진단에서 해상도 논리 크기가 바뀐 직후 Canvas CSS 배치가 이전 값을 잠시 유지해 클릭 좌표가 이동한 경합을 확인했다. 실제 두 표시 프레임과 CSS 크기 일치를 기다리고 이미지 중심 대신 현재 UI의 불투명 적중을 조회하도록 도구를 고쳐 `grid6`~`grid9`에서 통과했다. 첫 lint는 페이지의 `requestAnimationFrame` 전역을 명시하지 않아 실패했고 `window`를 붙여 재검사 통과했다. Electron lint·대응표·경계 검사도 통과했다. 일반 게임의24/25 경계와 자연 덱은 EL-DECKCOL-1b에 남는다.
