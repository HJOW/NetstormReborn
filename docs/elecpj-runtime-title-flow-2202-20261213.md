# 실제 Runtime 제목·메뉴 첫 프레임 대조 (E2202)

E2201의 첫 Capture에 실제 자산·화면·입력 큐·Native 상태 부모를 붙여 **b8b2b2b1 제목42→41→3 부분**을 마쳤다. 독립 검증 입력은 기존 E2199 `cpp-lan-frame-input-e2199`이며 새 C++ 실행이나 fixture 재생성은 하지 않았다.

`attachNetstormEditorClientScene`은 원점 준비가 끝난 앱에 기존 장기 자산·GameData·Screen·Guide·Gump·Renderer를 붙인다. 기존 `netstormEditorClientScene`도 같은 함수를 사용한다. 이 부착이 Clock·SP·난수의 재초기화나 첫 Capture 추가 조회를 만들지 않는지 세 시작으로 확인했다. 재생 함수의 자산/본문 콜백은 같은 시각 공급원 대여가 살아 있는 동안 실행하며 오류·중첩 실행 뒤 원래 공급원 복구도 검사했다.

제목은 실제 `requestInitialTitleBitmap`으로 next42만 예약한다. 실제 `NetstormEditorState.poll()`이 current42를 선택해 커서를 숨기고 대기한다. 새 창 없는 Screen 어댑터는 공유 `runTitleBitmaps`를 실행하며 실제 GIF/색표 읽기·DIB Lock/Blit/Present/Flip·입력 큐 Pop·게임/벽 시계·메시지 펌프 전진을 연결한다. 수억 회 반복도 생략하지 않는다. 세 기한이 실제 기록 시각으로 만료한 뒤에만 `_finishTitleScreens`가 같은 Native42 꼬리를 예약한다. 후속 Poll이 팔레트 복구·41→3·기존 인트로39/40/41·메뉴3 및 next4를 실행한다. 게임 시각은 C++ `ClientTitleBitmaps::Globals`처럼 같은 장기 FrameTime.game 참조로 쓰며 기대값을 대입하지 않는다.

시작 옵션은 `capture-cpp-lan-scene.py`의 `--set`과 같은 WelcomeGiven·autoDemo·tellTips·tracelevel·화면 크기·각 고유 등록 ID/마지막 Fort 이름을 사용한다. 전투 뒤 저장된 options/checkpoint를 부팅 입력으로 쓰지 않는다. 저장 reader와 편집 파일 장치는 매 클라이언트마다 새 임시 디렉터리를 사용하며 생성 역순으로 반납한다. 실제 사용자 자료·원본/CD는 수정하지 않았다.

| 같은 실행의 관측 | host | peer | remote |
| --- | --- | --- | --- |
| 제목 종료 시각 호출 소비 위치 | 795395714 | 791962202 | 793135506 |
| 제목 메시지 펌프 수 | 397697826 | 395981073 | 396567724 |
| 제목 벽 시각 조회 수 | 397697831 | 395981078 | 396567729 |
| 메뉴3 뒤 시각 호출 소비 위치 | 795395726 | 791962214 | 793135518 |
| 메뉴3 game double 비트 | 4688462096865647657 | 4688462286033187242 | 4688462475046108004 |
| 메뉴3 game 난수 | 2148389072 | 99492294 | 3819334050 |
| 메뉴3 CRT 난수 | 4291444457 | 2288194928 | 284945399 |

세 앱 모두 같은 첫 프레임2를 유지하고 current0·phase3·next4가 된다. game/wall/delta 비트와 두 난수는 같은 C++ 프레임의 입력 직전2번 관측과 전부 일치한다. peer/remote의 타이틀 내부 game 변경도 그대로 재현된다. 실제 Screen 출력은 세 그림과 마지막 검정의 네 번이며 각 그림에는 색 번호가 있고 마지막 화면은 모두0이다. 이는 CPP 화면 픽셀 오라클 대조의 의미는 아니다.

**명확히 남은 경계:** 메뉴3 뒤에서 C++ 입력 직전 표지까지 밀리초 조회3건과 표지1건이 남는다. 현재 테스트는 소비 위치가 관측 offset−4라는 사실을 명시 검사한다. 이 네 사건을 임의로 넘기지 않았다. 다음은 이 조회들의 실제 호출 위치 판정·입력/후반 본문·0/2/1 경계·Native 송수신 연결이다. 전체 Session 덤프/슬롯 대조, Deck·다른 Factory, 재접속 전체 복원은 미완료이며 b8b2b2b 상위 체크를 닫지 않는다. 실제 Electron의 시작 UI 경로를 이 시험 경로로 바꾼 것도 아니다.

검증: Node26 집중33/33(82,497.4251ms), Node22 집중33/33(161,350.2511ms), 모두 실패/취소/skip/todo0. Electron lint·대응표228행·공유 경계57파일/throw28곳·diff 검사 통과. 제품/공유 웹 소스와 번들은 변경하지 않았으며 정기 전체 차수는 Electron1/3·웹 Node26 1/4·Node22 7/8이다.
