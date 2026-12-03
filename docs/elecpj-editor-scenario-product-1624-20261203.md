# 실제 시나리오 편집 화면(E1624, EL-8e3b)

## 연결 범위

cpppj `UberScenario.inc`(`68a9545e25b148e5d4910fe532c9ec4009be8702`)의 `OpenScenarioPage`·`OpenScenarioField`·`CloseScenarioUi`·`ScenarioEvent`를 같은 실제 편집 World·보호 파일·HUD에 연결했다. 모델(E1621)/컨트롤러(E1622)와 공통 입력 모달(E1623)을 사용한다. `PrepareScenarioTest`와 Test Battle 시작 값 확인은 EL-8e4 후속이다.

현재 맵의 controller만 지연 생성하고 페이지 이동은 보류 문서를 유지한다. 메뉴 행 선택이 이미 닫은 토큰을 다시 Kill하지 않는다. 실제 같은 Gump의 장식 메뉴·문자 저장소·돌 버튼·IME/클립보드·경고를 사용하며 별도 World/Player/파일 사본을 만들지 않는다. 실제 기술 표와 사제 배치, 같은 Session의 AI 기본값과 staged Config를 읽는다.

Scenario 여섯 확장 명령과 ESC는 같은 입력 큐의 일반 모달보다 먼저 처리한다. 메뉴가 예약한 Page/Edit가 모달에 소실되지 않게 하며, 나머지 사건은 현재 Gump로 전달한다. 잘못된 입력은 경고와 기존 모달을 유지하고 필드 Cancel은 보류 문서를 유지한 채 같은 페이지로 돌아간다. Save만 파일을 저장하고 Discard/ESC는 저장하지 않은 변경을 버린다. World 반납 전에 보류 문서와 모달도 반납한다.

입력 callback은 동일 World·checkpoint·맵 identity를 확인한다. DOM 문자 입력은 현재 Scenario TextEntry에서만 원래 브라우저 문자 분배와 실제 textarea/IME를 빌리며 닫으면 이전 입력 방식과 Canvas 포커스를 복원한다. 창 없는 Client 검사에는 DOM을 요구하지 않는다.

영문 모드에도 한글 문구/이름을 표시할 수 있도록 같은 FontSet에 필요할 때만 배포판의 갈무리11 두 파일을 준비한다. 현재 언어/번역/문서는 바꾸지 않는다. 다른 맵/World나 앱 세대에 늦은 열기/경고를 적용하지 않는다. 외부 글꼴 URL과 Node API는 사용하지 않는다.

## 검사 진행

실제 앱/보호 파일/World 집중2/2는 자연 편집 설치 뒤 페이지·마우스·문자 입력의 SP/기술·AI 이름/동맹·저장/재열기, 입력 거부·필드 Cancel·Discard·모달 반납을 확인했다. 최신 IME 연결 뒤 같은2건은76.272초에 통과했다. 첫 기술 입력의 `Temple`은 실제 타입 표에 없는 시험 이름이라 기존 검증이 거부했고, 시험을 실제 `sunWalker;windBattery`로 바꿨다.

첫 실제 창 검사는 Canvas 대상 `insertText`로 문자를 전달하지 못해 빈 값으로 저장됐고, 영문 FontSet의 한국어 문구가 `?`로 출력됨을 확인했다. 별도 시험 UserData에만 발생했으며 원본은 수정하지 않았다. 실제 textarea/IME 활성화와 영문 모드의 로컬 갈무리11 준비를 연결하고, 자동 입력도40칸 원문 큐 안의 짧은 본문을 자연 프레임별로 전달하도록 고쳤다.

최종 실제 창(`elecpj/out/e1624-live-scenario-reviewed/report.json`)에서 실제 Edit ▸ Scenario 메뉴·마우스/문자로 SP9876·`sunWalker;windBattery`·한글 AI 이름·동맹1/3·한글 브리핑을 편집·저장·재열기했다. 동일 입력을 실제 CPP 컨트롤러에 전달한 저장 파일과 전체 바이트가 같았다(SHA-256 `93fd251c56be6a0c735049242e8073350eff9bf5f7f4b348fa779c2d271050db`). 원본과 입력 사본은 `a15d0c4e…5273` 그대로이며 오류/console/외부 HTTP(S) 요청0·Node API 비노출과 입력 방식/IME 반납을 확인했다. 브리핑 개행은 확정 문자 본문 대신 실제 Enter로 전달하며 의미 확인만 CRLF/LF를 같게 읽고 저장 바이트 대조에는 정규화를 적용하지 않는다.

화면 검토 중 스크롤 손잡이의 채움이 입력창 왼쪽으로 새는 현상을 확인했다. 실제 bounds는 정상이었고 단독 가상 Draw에서 Thumb만 외부2632픽셀을 채우는 것을 분리했다. Scenario 손잡이에 기존 Gump 클립을 적용하고 창 왼쪽 영역 불변 검사를 추가했다(관련9/9,5.285초). 마지막 실제 창의 재열기 화면에서도 외부 채움이 사라짐을 확인했다. 기존 메뉴 전체 검사의 옛3행 기대값도 새 Scenario 행을 포함한4행으로 갱신했다. 첫 전체는391통과/이 기대값1실패였으며 수정·최종 빌드 뒤392/392가 통과했다.

lint·제품/호스트 빌드(59.931초/11.470초)·대응표210행(todo146/port38/partial4)·웹 경계57파일/직접throw29곳·15파일이 통과했다. 정기 웹 Node26.13.0은7,135/7,135(1,330.439초), 뒤이어 순차 실행한 Node22.23.5도7,135/7,135(1,059.055초)를 통과했다. 각각 실패·취소·미실행0이다. Electron 번들은6,186,624바이트(Git 제외)이며 공유 웹 소스/번들5,916,017바이트는 변경하지 않았다.

Electron 최종 전체392/392(319.153초, `elecpj/out/e1624-tests-full-final.log`)와 최종 lint가 통과했다. 실패·취소·미실행0이다. 사용자의2026-12-03 요청에 따라 이 단위 검증·문서·커밋을 마친 뒤 목표를 일시 중지하고 EL-8e4는 착수하지 않는다. 다음 재개는 `PrepareScenarioTest`의 보류 문서 저장과 Test Battle의 실제 시작 값 확인이다. 다른 세션의 dotnetpj 변경은 stage하지 않는다.
