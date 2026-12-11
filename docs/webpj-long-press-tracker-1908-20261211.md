# WB04-E1908 — 길게 누르기 순수 상태기계(WB-LPRC-2a1)

## 구현과 경계

CPP1452 `8b3b49574`의 `LongPressRightClick.cpp/.h`에서 입력 판정·보류 상태기계를 옮겼다. 설정·Tell/라벨은 E1906~E1907에 있고 이번 단위는 공개 순수 API `decideLongPress`·`LongPressTracker`다. DOM/게임 장치와 시계는 소유하지 않는다.

- 판정은 설정→물리 출처→다른 버튼→조각→캡처→UI/월드/메타 순서다. 정지/모달은 월드만 막고 UI 오른쪽 효과는 유지한다.
- 최초 논리 좌표·수정 키·시작 단조 초·기한을 고정한다. 짧게 뗌은 원래 Down/현재 Up, 축별8픽셀 초과나 취소는 원래 Down 한 번, 만료는 RDown/RUp 한 번과 실제 LUp 소비다.
- 보류/변환 뒤 LUp 대기 중 왼쪽 폴링의 Down·pressedSince만 숨긴다. 다른 버튼/수정 키/outside는 보존한다.
- CPP의 signed32 극단 좌표 차이는 JS 정확 정수 범위로 비교한다. float 시간과 원래 DWORD 사건 비트를 유지한다.

원본 이식 기준선1313 밖의 추가 기능이므로 기존1,007단위의 완료량에 가산하지 않는다. 웹 모듈 완전성 목록에는 기준선 밖 CP1452 대응으로 명시한다. 입력 허브가 아직 import하지 않으며 실제 클릭 동작을 바꾸지 않는다. 다음2b1에서 실제 UI/월드 대상을 먼저 조회하고, 이어2a2와2b2의 물리 Pointer Events·프레임 시계·문맥 취소·폴링을 함께 연결한다. 큐/폴링을 따로 활성화하지 않기 위한 순서다. 부모2a/2는 완료 처리하지 않는다.

## CPP 순수17사례 대응

| CPP 사례 | 웹 검사 |
| --- | --- |
| NormalizeEnabled·NormalizeMs·ConfigStringParsing | E1906 long-press-settings |
| ParseTargets·TimeLabels | E1907 long-press-options |
| GeneralGatesPassThrough·WorldTargets·EditorUsesWorldFacts·MetaTargets·UiTargets | E1908 long-press-tracker의 판정5건 |
| TrackerDisabledSequence·ShortClick·TimeBoundaries·MovementCancels·Cancellation·PollingAgreement·RejectedTargetsImmediate | E1908 long-press-tracker의 사건열7건 |

사실 입력의 편집/메타 검사는 실제 Electron 편집기/메타 장면 동작 검증과 구별한다. 물리 입력·실제 UI12사례·Playwright·L2/L3는 후속 단위다. D11 조각 회전 대체는 보류를 유지한다.

## 검증

- 웹 집중32/32(20,008.3366ms): 순수 상태기계12건, 설정5건·Options4건·브라우저 버튼/폴링·대응표 연관.
- Node22 v22.23.3 새 상태기계12/12(193.4929ms).
- Electron 설정/대응표 연관7/7(738.6797ms).
- 웹/Electron 분리2/2(56,128.0296ms). 첫 호출은 존재하지 않는 검사 파일명을 사용해 실행되지 않았으며 올바른 `elecpj-separation.test.mjs`로 확인했다.
- 양쪽 전체 lint 통과. 웹 대응표1,160행·오류0, Electron227행 원천 일치, 공유 경계57파일·직접 throw28곳/15파일 유지.
- 웹 운영 빌드 성공(108,943ms). 번들6,083,492바이트·한도 통과이며 재빌드 바이트가 HEAD와 같다. 미연결 순수 모듈이 운영 진입점에 포함되지 않기 때문이다. Electron 렌더러(98,283ms)·호스트(50,837ms) 빌드도 성공했다. 렌더러7,541,436바이트다.

정기 전체는 E1907에서 양쪽을 통과했으며 다음 차수는 Electron/웹 Node26 E1910·웹 Node22 E1915다. 이번 변경은 DOM/게임 창을 실행하지 않았다.
