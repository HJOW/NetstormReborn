# E1762 — 메인 Multiplayer와 실제 개발/배포 대기실 진입

EL-9c3c4b의 실제 메뉴·옵션 Connect1/Cancel·실패 안내를 연결했다. 웹 고정 시각4/4와 정기 Electron 전체1,049/1,049를 통과했다.

## 메뉴와 원문 경계

공유 MainMenuScreen은 `canMultiplayer`가 참일 때 원문 Multiplayer 칸을 표시한다. Netstorm은 `hasLan` 기능 선언과 실제 `multiplayer.connect` 제공자를 함께 검사하고 기존 원문 Connect0 큐로 보낸다. Electron은 일반 Fort/파일 부모와 실제 네트워크 대기실 제공자가 함께 있을 때만 선언한다. 웹 기본값·원본 비교 메뉴·다른 칸의 명령/번역/배치를 보존한다.

같은 큐의 Connect0→마지막 Fort→State6·이름 입력·원문 옵션 창을 사용한다. 옵션 Connect!는 같은 Connect1로 LAN 선택을 열고 옵션 Cancel은 CPP `RawMenuMultiplayer.inc`/`UberEditor.inc`처럼 자기 창을 닫고 Tell BLANK를 예약한다. 이 취소는 실제 일반 Fort를 보존한다. 공식 클라이언트 유효성 검사/업데이트 서버를 연결하지 않는다. 현재 앱 시작 안내의 검증 제외 정책을 유지하며 실제 검사 중 외부 HTTP(S) 요청은0이다.

## 실제 창 검사

새 `smoke-multiplayer-lobby.mjs`는 개발/배포 실행 파일 두 개를 각각 독립 사용자/Chromium 프로필로 띄운다. 원문 MainMenu 돌 버튼·HTML 단추·Gump 자식 경계를 실제 마우스로 누르고 이름은 실제 키/문자 입력으로 확정한다. 준비 값은 정상 Config API의 Fort 이름·제어 포트·loopback 주소뿐이며 loaded/State/Player/성공 비트를 쓰지 않는다. 옵션 Cancel 뒤 재진입만 원래 Connect0 parser를 사용한다.

개발본 `elecpj/out/e1762-dev2/`와 새 Windows x64 배포본 `elecpj/out/e1762-package1/`에서 각각 두 앱의 메인 Multiplayer→State6/이름/옵션, 옵션 Cancel, Host/Join과 두 명의 현재 명단, 참가자 Cancel/한 명 갱신, 같은 Client 재참가, host Cancel/상대 fatal 안내, Cancel 뒤 같은 실제 포트 재호스트, 두 앱 정상 종료를 확인했다. 실제 Windows 표시 창 handle도 확인했다. 전 과정의 pageerror·console error·외부 HTTP(S) 요청0, 렌더러 process/require 미노출, 제한된 LAN 포트 API를 확인했다. 옵션/양쪽 명단/실패/재시도 PNG와 원문 stdout/stderr·OS 창·State 관측은 각 report.json에 있다.

첫 개발 시도 `e1762-dev1`은 검사 도구가 Gump 버튼 token 대신 숨은 TextEntry 필드를 좌표 조회에 사용한 오류로 중단됐다. 제품 오류/정상 종료 성공으로 세지 않는다. 실제 버튼 token을 조회하도록 고친 뒤 위 전체 개발/배포 검사를 통과했다.

## 종료 관측과 남은 범위

개발본 host/peer 종료는430.42/695.80ms, 배포본 host/peer는1,449.12/20,001.53ms이며 모두 OS exit0이다. 30초 초과·강제 종료·기한 연장은 성공에 포함하지 않았다. 배포 peer의 약20초 지연은 새 관측이며 현재 원인을 확정하지 않았다. 창 반납/CDP·잔류 자원의 원인 확정은 EL-5a1b에 계속 남긴다. 이번 미재현으로 과거30초 초과 항목을 완료 처리하지 않는다.

대기실의 실제 입장/취소·재시도 근거를 EL-9c4b3에 보탰지만 Start 뒤 State7의 전투 World 소비는 EL-9e1 미구현이다. 따라서 c4b3·c4a 제품 시작 합의·EL-9g LAN 전투는 계속 미완료다. 이번 검사는 공격·사제 포획/희생·시나리오 승리를 수행하지 않았다.

## 정적·회귀 검증

집중39/39(28.3697177초), 웹/Electron lint·양쪽 제품 빌드 통과. 웹 번들은5,922,589BYTE, Electron 번들은6,770,353BYTE다. 빌드는 웹77.696초·Electron 렌더러67.389초/호스트11.939초다. 웹 메뉴의 기본5칸·기존 원본 픽셀 검사와 새 실제 Multiplayer 클릭/같은 큐/State6, 기능 선언/제공자 누락 관문을 포함한다. 웹 대응표1,160행/오류0·새 판정 필요0, Electron211행/원천 일치, 공유 경계57파일/직접 throw29곳·15파일을 재검사했다. 고정 시각 Chromium4/4(3.6분)에서 4:3·16:9·16:10 화면 차이0픽셀과90/130프레임 덤프 허용 밖 차이0을 확인했다. 첫 정기 Electron 전체는1,048/1,049(644.8711277초)였다. 이름 표시 전용 검사1건의 모의 등록소가 새 미등록 LAN 정리 확장의 fallback을 거부했다. 해당 검사는 실제 HostExtensions로 교체해 미등록 정리가 등록/상태를 만들지 않음도 확인했다. 최종 집중29/29(27.5611323초)와 lint를 통과했으며 제품 소스/번들은 바꾸지 않았다. 전체 재시험1,049/1,049(487.9926328초), 실패·취소·미실행·todo0을 통과했다. 실패 재시험을 새 정기 단위로 합산하지 않으며 다음 Electron 전체는 E1765다. 웹 Node26/22 전체는 각각 E1764/E1768이다.

로그는 `elecpj/out/e1762-{focused,final-focused,web-lint,final-lint,web-build,build,fixed-time,electron-full,electron-full-retry,package,dev1,dev2,package1}.log`다. 전체 검사 중 다른 채팅의 DN 전체 실행도 관측했으며 그 프로세스는 조작하지 않았다.

실제 창 도구와 무거운 전체 검사는 순차 실행했다. 원본/CD·기존 fixture·AGENTS·다른 채팅의 DN 변경은 수정하지 않는다.
