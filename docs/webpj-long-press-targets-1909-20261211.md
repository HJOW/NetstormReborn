# WB04-E1909 — 실제 길게 누르기 대상 조회(WB-LPRC-2b1)

## 구현과 범위

CPP1452 `8b3b49574`의 `RawButtonControls::LongPressAt`, `RawMenuControls::LongPressExcluded/LongPressRightTag`, `RawProductionControls::LongPressRightTarget`, `InventoryItemGump::RightTarget`, `ScrollingTextGumpWidgets::HasRightTagAt`을 같은 실제 웹 Client 소유자에 연결했다. 기준 base 뒤 다섯 소스/헤더의 변경은 모두 해당 CP1452 조회 추가뿐임을 `git diff`·`git log`로 확인하고 대응표 base를 올렸다. 웹/Electron은 공유 구현을 사용한다.

- 현재 모달 또는 원래 `pickTopLevel`의 같은 노드를 시작으로 자식 우선 순회한다. visible/dead·부모 밖 자식 통과·HELP 플래그, 원래 자식/next 순서와 방문 한도1,000을 유지한다. UI는 있어도 오른쪽 효과가 없으면 월드에 전달하지 않는다.
- 실제 파생 소유자는 `bindLongPressTarget`에 제외 여부 또는 현재 이미지/표시 조각의 조회만 등록한다. 버튼은 실제 `ButtonGumpNode`와 현재 `buttonFlags`를 읽는다. 도움말 없는 자식 버튼도 부모 도움말을 차단하며 생산 이미지 대상은 CPP처럼 버튼 관문보다 먼저 본다.
- Slider·화살표·손잡이와 TextEntry/Console은 즉시 끌기·반복·문자 입력을 유지한다. 생산 항목은 기존 지식/입력 관문과 실제 자식 이미지 적중을 읽는다. 오른쪽 태그는 실제 표시 조각 적중이며 태그 값0인 글자도 포함한다. 빈 글자 영역은 제외한다.
- 등록된 조회는 실제 노드 삭제·미등록 할당 반납·Client dispose와 함께 해제한다. 입력 처리기·생산 선택·부모 명령·도움말 열기·캡처·레이아웃 갱신을 호출하지 않는다. 기존 Bounds/HitTest의 지연 위치 캐시는 원문과 같은 계산이다.
- `Netstorm._longPressFacts`는 CPP UberGump의 현재 일반 관문·UI 우선·월드 지도 경계·선택 모드와 Ctrl 강제 Pick 조건을 조회한다. 꺼짐이면 대상 조회를 생략한다. 보류 재검사는 enabled를 명시해 설정 변경을 다음 누름부터 적용할 수 있다. 월드 Pick 본체는 기존 구현이며 실제 입력을 보내지 않는다.

물리 허브는 아직 이 조회/상태기계를 호출하지 않는다. 다음2a2/2b2에서 단조 벽시계·Pointer Events·문맥 취소와 실제 폴링을 함께 연결한다. 부모 WB-LPRC-2a·2b·2는 완료 처리하지 않는다. 메타 전용 조회는 기존 EL-LPRC-2b 선행을 유지한다. D11 조각 회전 대체는 보류다.

## 검증

- 최종 집중39/39(3,594.1615ms), Node22 동일39/39(7,545.9996ms). 실제 공통 Gump 자식/버튼/모달/수명/손상 한도, 실제 Slider 네 부분·편집기/Console 제외, 생산 원본132행과 조회 관문, 실제 SHP 투명/불투명 픽셀, 실제 글자 버퍼/표시 조각 및 월드 허브의 Pick 인자/부작용을 확인했다.
- UI·생산·메뉴·순수 상태기계 연관70/70(8,276.0099ms). CPP UI 집중12건의 도움말/버튼·원본132행·생산 관문/이미지·실제 트리 회귀 범주에 대응하며 새 웹 검사 개수와 CPP 검사 개수를 같다고 세지 않는다.
- Electron 설정/대응표 연관7/7(397.3053ms). 웹 대응표 집중7/7(19,695.1122ms), 웹 대응표1,160행·오류0와 Electron227행 원천 일치, 경계57파일·직접 throw28곳/15파일을 확인했다. 경계 목록은 netstorm.js 정규화 해시1개만 갱신했다.
- 웹 첫 lint는 새 검사에서 기존 미사용 `GumpCreateNode` import를 사용하게 되어 낡은 suppression1건을 검출했다. `--prune-suppressions`로 그 항목만 제거했고 최종 전체 lint 통과. 새 억제 항목은 추가하지 않았다. Electron 전체 lint도 통과했다.
- 양쪽 운영 빌드 성공: 웹90,930ms·6,086,952바이트(한도 통과), Electron 렌더러64,259ms·7,544,896바이트/호스트17,941ms. 최종 번들 바이트 일치/웹-Electron 분리3/3(86,214.3257ms) 통과. 정기 전체는 다음 E1910(Electron·웹 Node26), Node22는 E1915다.

첫 새 대상 검사9/11의 실패2건은 테스트의 빈 큐 getter를 함수처럼 호출한 오류와 지연 Bounds 캐시를 미계산 상태로 비교한 오류였다. 큐 getter를 그대로 사용하고 같은 원래 Bounds를 먼저 계산한 뒤 비교했다. 이어진 집중35/36의 글자 노드도 같은 지연 위치 캐시 기대 오류였으며 같은 방식으로 준비했다. 제품의 위치 계산·기존 fixture·기대 입력/명령은 바꾸지 않았다. 원시는 `webpj/extracted/webpj-e1909-*.log`다.

원본/CD·AGENTS.md·README 개요를 바꾸지 않았고 실제 게임/별도 창을 실행하지 않았다. 실제 대상별 물리 오른쪽 클릭/길게 누르기 동등성은 WB-LPRC-3b와 EL-LPRC-2에서 검증한다.
