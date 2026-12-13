# 같은 Native HTML 공장의 일반 본문 진입점 (E2216)

E2215 `7ff75968b`가 확인한 Host70의 두 기한 조회를 실제 부모에서 실행하기 위한 선행 공개 API다. cpppj 제품1465 `e2b0cf431`의 HTML/돌 버튼 공장과 기존 `ClientLoginWindow` 조립을 재사용했다. 아직 LAN 선택/명단 호출자를 옮긴 것은 아니다.

`ClientLoginWindow.showHtml(value, width, height)`는 일반 표시 본문을 같은 Native `HtmlWindowFactory`에 보내고 실제 HTML serial/모달/표시기를 공개한다. 진행 창 전용 Cancel이나400×30 크기를 덧붙이지 않는다. 명시440×0 크기의 Host/Cancel 두 단추를 같은 `HtmlWindowGumpNode`·`ClientStoneControls`·Gump 입력/수명에 만들 수 있다. 일반 Tell도 이 진입점을 거쳐 기존 지역 param/현재 설정 본문·serial·진행 transient 구분을 유지한다. 임의 시각 조회나 별도 버튼 상태를 추가하지 않았다.

집중 검사는 실제 앱 자산/글꼴·HUD·Native 루트·공장·표시기의 포인터 큐를 사용한다. 누름을 큐에 넣는 시점에는 시각을 읽지 않고, 실제 입력 소비에서 원래 OS 벽시계 두 반환을 각각0.4/0.05초 기한으로 저장한다. 같은 실제 버튼의 pressed와 비즉시 플래그도 확인한다. 뗌은 Native HTML 부모를 Kill 예약하고 같은 큐에 `Connect` DWORD와 두 인자2만 남긴다. 원래 Cleanup에서 인스턴스/모달이 반납되는 것을 검증한다. 시계 관측 래퍼는 실제 반환을 그대로 반환하며 조회값·State·ACK/Ready를 합성하지 않는다.

Node26 본체/호출자12/12(2,089.2831ms), 일반 전투 시작/취소·복귀·기존 Tell/Native 수명을 합친 Node26 33/33(35,020.5864ms), Node22 33/33(50,798.4204ms)과 Electron lint/build·대응표228행·공유 경계57파일/직접 throw28곳이 통과했다. Git 제외 Electron 번들은7,878,711바이트다. 공유 웹 소스/커밋 번들은 바꾸지 않았다. LAN 호출자 교체와 실제 두 창 UI 확인은 다음 단위이며 최근 실제 두 창의 설정 해석/Ready·저장·종료 근거는 E2214다.

E2214~E2216 세 비회귀 단위 뒤 정기 Electron 전체3,368/3,368(240,519.849ms)이 통과했다. 실패/취소/skip/todo0이다. 빌드와 전체 회귀는 순차 실행했다. 완료 뒤 주기는 Electron0/3·웹 Node26 3/4·Node22 5/8이며 다음 구현 뒤 웹 Node26 전체를 실행한다. 웹 전체의 최근 성공은 E2213 Node26 7,349/7,349와 E2211 Node22 7,347/7,347을 유지한다.

**남은 연결:** LAN 선택/명단/실패 창을 이 API에 옮기면서 현재 HTML의 실제 내용/단추·원시 큐·기한·반납을 같은 Client로 유지해야 한다. 그 뒤 Host/Join70 이후 같은 실행 재생과 전체 Session/50바이트 슬롯·장기 전역을 비교한다. 일반 HTML API를 만들었다는 이유로 Host70 재생·전체 UI/픽셀 동일성을 완료로 표시하지 않는다.
