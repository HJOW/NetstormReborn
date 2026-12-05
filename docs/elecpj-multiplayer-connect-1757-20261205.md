# E1757 — 일반 Connect0 예약과 마지막 Fort 진입

EL-9c3c4a의 일반 Connect0 명령을 현재 Client의 같은 입력 큐·Fort 이름·State6에 연결했다. 메인 메뉴 버튼 표시/실제 클릭과 Connect1 이후 LAN 선택·로비는 후속으로 남긴다. 완성되지 않은 Multiplayer 메뉴를 노출하지 않았다.

## 호출 관계와 구현

현재 CPP UberGump::MenuAction의 10.78 Multiplayer 버튼은 Connect(0x020000c4), y0을 같은 일반40칸 큐에 넣는다. UberEditor.inc::MultiplayerOptionsEvent는 release를 먼저 소비하고, y0이면 선택 모드0 → Config.PathSpec(lastMultiplayerFort) → pending → RequestFortRead(next6) 순서로 실행한다. 이 경로는 World 없는 메인 메뉴에서도 가능하며 일반 Fort/편집/Battle 관문보다 앞에 있다. y1 이후는 실제 Fort와 LAN 선택 caller가 필요하다.

렌더러의 multiplayer.connect 제공자는 같은0 예약만 수행한다. HTML Connect도 기존 원문 queueScriptCommand·현재 같은80문자열/40입력을 사용한다. 숫자로 시작한 인자는 원문 parser의 정수 변환을 사용하고, 음수/빈 인자 등은 문자열 토큰으로 남긴다. 새로운 Number/parseInt 해석으로 기존 토큰 규칙을 바꾸지 않는다.

World 없는 입력 프레임은 큐 머리의 ReadFort·Connect0/Connect release만 원래 순서로 소비한다. 비영 LAN 선택 앞을 추월하지 않는다. 현재 World가 있는 경우 Guide/Gump 뒤 일반 입력 부모에서만 소비한다. Config 조회 실패는 먼저 쓴 모드0을 남기고 이전 pending/next/World를 보존한다. 실제 재예약으로 재시도하며 callback에서 World를 설치하지 않는다. 다음 State Poll은 E1756의 같은 NativeBattleReturn/일반 Fort 설치/공통 확정 뒤 loaded/옵션을 사용한다.

기존 CPP의 공식 인터넷 유효성 검사 비활성화/안내 정책은 변경하지 않았다. 실제 메인 메뉴 표시·Cancel/검증 실패 안내와 NativeFortDescend/전체 snapshot의 접속 caller는 c3c4b~c에서 검증한다. LAN 선택/로비가 먼저 필요하므로 c4a/c4b를 선행한다. 메타19 장면과 전투·복구도 해당 후속에 남긴다.

## 검사

실제 앱/Client·보호 사용자 workspace·IPC·Config·입력 큐·World 설치를 사용해 메뉴용0 예약과 script0, World 없는 프레임/현재 Fort의 Guide·Gump 뒤 입력, 다음 Poll 전 World 보존, 실제 State6/일반 Fort/최종 loaded와 같은 Player/연결표 정체성을 검사했다. 경로 조회의 선택 실패/부분 효과/재예약, 비영 LAN 선택의 FIFO 장벽, raw Push의 release와 HTML 숫자/문자열 토큰도 검사한다. 처음 release 검사에서 PushCommand가 release를 제거한다는 원문 계약을 확인하고 실제 창 입력용 Push로 시험 입력을 바로잡았다.

UI 버튼이 보이는 자연 플레이를 완료한 것으로 세지 않는다. 실제 게임 창·원본/CD·외부 연결을 실행하지 않았으며 공격/포획/희생/승리는 수행하지 않았다. 다른 채팅의 DN 변경도 보존한다. 공유 웹 소스는 변경하지 않는다.

집중5/5(10.8046134초), Node22 집중5/5(14.0287017초), 기존 Fort/이름 UI·원문 script/입력 fixture·웹/EL 분리·대응표/경계 관련39/39(95.5380861초)와 lint를 통과했다. 최종 전체 빌드68.999/18.389초도 통과했으며 Electron 번들은6,398,653BYTE다. 실패·취소·미실행·todo0이다. 최신 정기 전체는 E1756 Electron1,007/1,007과 웹 Node26 7,171/7,171이며 다음 Electron 전체는 E1759, 웹 Node26/22는 E1760이다. 이번 단위는 공유 웹 소스를 바꾸지 않아 집중/연관·분리·lint/빌드만 실행했다. 로그는 Git 제외 elecpj/out/e1757-{focused,node22,related,lint,build}.log다.
