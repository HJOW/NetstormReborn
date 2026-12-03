# E1653 — Root 안내·로그인 차단과 비동기 메인 접합

EL-9a2j의 `RootBroadcast.cpp`(`47d5d1e9da4e0570b4f1ef8e9181c85fe0304913`)를 `elecpj/src/root/root-broadcast.js`로 옮기고 같은 RootRouting 공개 API에 연결했다. 실제 Root/local CCh·현재 개수·INVALID_SOCKET 관문 뒤 sender=zone<<8/NULL로 현재 receiver를 직접 호출한다. 폐기7f/80·미등록 타입은 제외한다.

일반/확장41h는 첫NUL 문자열+실제 종단 또는 명시 길이 raw 본문을 구별한다. UTF-8·BYTE5의1/81·ff 미작성 BYTE·객체/WORD 본문 폭과 원문 직접 호출의 선언 길이4를 유지한다.10h는8BYTE에 DWORD 차단값 자체를 쓴다. 전체51표의 현재 비영 항목을 호출 순서로 읽으며 callback 뒤 바뀐 다음 슬롯/같은 packet을 재사용한다. Bind는 같은 CCh hook 객체에 라우터 완료 Promise를 돌려주는 두 장치를 설치한다.

실제 안내가 비동기이므로 기존 메인 Step/예약 감시·즉시/지연 예약 요청도 완료를 기다리게 연결했다. 조건부 같은 token의 Tick 두 호출도 각각 완료된 정수를 비교한다. 차단 뒤 현재 시각/goingDown, 안내 뒤 로그/마지막 시각 순서를 유지하며 실패 뒤 종료 요청·성공 로그를 만들지 않는다. 기존 동기 API 검사는 await 계약으로 갱신했다.

안내 집중4/4와 바이트/라우팅 포함11/11, 메인/안내 통합12/12(1.223초), lint와 최종 Electron 작업본558/558(620.345초)가 통과했다. 전체558에는 갱신된 메인8건이 포함된다. 일반/확장 전체BYTE·첫NUL/명시 길이·65,535 본문 경계·현재 표 변경·NULL 무검증 직접 호출·await/예외와 실제 예약/로그 순서를 검사했다. 실패·취소·미실행0이다. Git 제외 증거는 `elecpj/out/e1651-1653-focused.log`, `e1653-async-integration.log`, `e1651-1654-lint.log`, `e1655-1657-electron-full.log`다.

후속 실제 CCh runtime 호출부도 반환 Promise를 기다려야 한다. 앱 서버 기동/전체 LAN 전투 증거로 세지 않으며 웹 소스/번들은 변경하지 않았다.
