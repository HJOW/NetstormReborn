# E1634 — 서버 메인 반복과 예약

EL-9a1c의 메인 반복/파일 감시/예약 요청을 같은 현재 서버 전역에 옮겼다. 근거는 `MainLoop.cpp/.h`의 `b62f8f9a383ec6630b61723750e50bc7b0bf6ad2`와 `MainSchedule.cpp`의 `47d5d1e9da4e0570b4f1ef8e9181c85fe0304913`다. 실제 Challenge/전송/파일/최종 Lifecycle는 후속이다.

Step은 실제 RootClock Tick→51슬롯의 현재 token→조건부 동일 token의 두 번째 Tick→Network 바인딩/한 번의 Pump→뉴스/목록/블랙리스트 감시→예약 순서다. 원문의 최소식에 있는 두 번째 Tick을 제거하지 않는다. 파일 감시는 최초 표식과60초 엄격 부등식을, 예약 감시는300/60초 엄격 부등식·절삭 뒤 분+1·도달 시 예약0/요청 증가를 유지한다. callback 뒤 현재 시각/선택을 다시 읽는 위치도 보존한다.

예약 요청은 기존 예약이 있으면 장치를 요구하지 않는다. signed64 절삭의 lowDWORD가0이면 NOW 안내와 요청만 증가하며 예약/로그인 차단/안내 시각을 쓰지 않는다. 지연 요청은 현재 게임 시각+초→선택→로그인 차단→현재 안내 시각→현재 선택의 본문/로그다. 같은 장기 참조의 Bind는 MainLoop 구성 전에도 실제 예약 callback만 설치한다.

Run은11.01 banner·기존 LAN 선택→초기화/현재 모듈 경로 로그→전체 Step 반복→정상 Shutdown→reset0의 cycle을 같은 owner로 계속한다. Node의 실제 소켓 대기를 await하고 각 전체 Step 뒤에 이벤트 루프에 양보하며 추가 Tick/서버 준비 성공은 합성하지 않는다. LAN 콘솔 창 최소화/Windows broadcast는 임베디드 앱의 명시 호스트 장치로 대체할 경계이며, 이 장치가 서버 준비 완료를 뜻하지 않는다. 중복 Run/대기 중 Step 재진입은 거부한다.

집중6/6(0.519초), 새 파일 lint가 통과했다. 실제 RootClock과 명시 Challenge/전송/파일 계약에서 현재 token 변동/조건부 중복·전송 실패/부분 반환·엄격한 파일/예약 기한·현재값 callback·두 cycle 동일 owner·재진입을 검사했다. 실제 소켓 통신/서버 기동이나 새 원본 CPU 관측으로 세지 않는다.

E1633~E1636 코드를 고정한 묶음의 통합 집중32/32(0.910초)·Electron 전체441/441(530.294초), 최종 전체 lint가 통과했다.441건은 네 단위를 함께 검사한 실행이며 이 커밋 단독의 검사 개수로 세지 않는다. 관련 소스는 이후 바꾸지 않았으며 대응표/경계도 단위별 마감에서 확인한다. 다음 웹 Node26 정기는E1636이다. 증거는 `elecpj/out/e1634-main-focused.log`, `e1633-1636-root-focused-final.log`, `e1633-1636-electron-full.log`, `e1633-1636-lint-final.log`다.
