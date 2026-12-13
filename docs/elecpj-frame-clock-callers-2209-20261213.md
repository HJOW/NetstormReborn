# 메뉴/Fort 시각 호출자와 상쇄된 누락 판정 (E2209)

E2206~E2208의 프레임 경계 비트·난수·총 소비 위치는 맞았으나 실제 호출 종류까지 연결됐다는 근거는 부족했다. 첫 Fort 후반을 실제 입력·생산·Gump·Kernel·표시 본체로 조사해 종료 game 난수 일치와1조회 부족을 확인한 뒤, C++의 해당 구간을 별도 관측했다. **무음 C++의 연결 감시1조회 누락과 JS 비활성 SceneMusic Frame1조회 추가가 메뉴의 총수를 상쇄했다.** 숫자 경계 일치만으로 본문 결선을 완료로 판정하지 않는다.

기존 선택적 호출자 진단에 `NETSTORM_CALLERS_STATE=1..43`을 추가했다. 이 변수가 없으면 기존 제목 종료→첫 입력2 관측이고, 지정하면 해당 Native 상태의 최초 입력2→종료1만 읽는다. 게임/난수/시각을 변경하거나 추가 조회하지 않는다. 기존 호출자 파일 형식은 유지하며 실제 선택 상태·프레임은 manifest와 별도 프레임 표에 기록했다. 제품 CPP 코드는 바꾸지 않고 선택적 오라클 사본만 빌드했다.

HJOW-Athlon에서 VS18 x64 선택적 진단 실행본을 만들고 `extracted/e2209-state-callers-live-3/host/UserData`와 `...-6/host/UserData`의 실제 C++ 창을 순차 실행했다. 둘 다 정상 종료0이며 메뉴 또는 첫 일반 Fort까지 진행했다. 전투/배치/공격은 하지 않았다. SHA-256 `8eca8fede779f2b74d8ba4df0d114e4fb2ba9be1517a67acf045baf1a8778926`의 같은 실행본을 사용했다. E2199 원래 세 Client 기록을 새 수집으로 대체하지 않는다.

| 원문 입력 후 호출 순서 | Native3 첫 메뉴 | Native6 첫 Fort |
| --- | --- | --- |
| 1 | PollConnectionHealth | HTML 이름 입력창 TextEntry 생성 |
| 2 | Ambient | PollConnectionHealth |
| 3 | TextEntry Idle | Ambient |
| 4 | 자원 프레임 | TextEntry Idle |
| 5 | WaitPresentation | TextEntry Idle |
| 6 | lastDraw | TextEntry Idle |
| 7 | — | 자원 프레임 |
| 8 | — | WaitPresentation |
| 9 | — | lastDraw |

두 구간 모두 `SceneMusic::Frame` 조회가 없다. C++ 무음에서는 `audio_`가 없어 주루프의 `audio_->SceneFrame()`이 선택되지 않는다. 상태 전환의 음악 Start가 같은 native 음악 상태를 초기화하며 시각/난수를 소비하는 것은 E2203의 별도 관측 그대로다. 현재 JS의 출력 없는 감독은 Start뿐 아니라 `driver.frame()`도 실행해 한 번 더 조회한다. 또한 현재 제품의 호스트 연결 감시 제공자는 실제 LAN 전투 World만 처리하므로 메뉴/일반 Fort의 공통 감시가 빠져 있다. 이 둘을 실제 원문 순서로 교정해야 한다.

첫 Fort의 C++ 입력은 예약된 이름 입력 명령을 소비해 실제 HTML 입력창을 만든다. 현재 보조 재생은 네트워크 제공자만 붙여 정식 Editor 입력 명령 제공자가 없고, 원래 이름 명령이 일반 입력에서 미처리 기한 조회로 남는다. 따라서 실제 이름 입력창 생성/세 TextEntry Idle까지 같은 Native 부모로 연결해야 한다. 호스트 조사에서는 입력을 생략하면2조회 부족, 현재 입력을 붙이면1조회 부족이었다. 총수에 맞춰 시간을 읽지 않았다.

원시 호출자6/9건·실제 링크 기호29개·두 정상 종료/원래 경계·파일/소스/실행본 해시는 `elecpj/tests/fixtures/cpp-frame-callers-e2209/`에 보관한다. 이미지 밖 Windows 스택 주소는 호출자 분류에 사용하지 않는다. 집중/기존 제목 연관은 Node26/22 각4/4(110.5895ms / 158.287ms), Electron lint·대응표228행·경계57파일/직접 throw28곳 통과. Native4를 고른 첫 시도는 실제 표시 대기 반복이128건 제한을 넘어서 MCP EOF로 끝났고 정상 마감이 없어 성공 자료에 포함하지 않았다. 짧은 첫 Native3·6 구간으로 재수집했다.

**다음 구현:** 무출력 음악의 Start 수명은 보존하고 프레임 선택을 C++와 같게 만든다. 메뉴/Fort의 같은 공통 연결 감시를 주변음 앞에 연결한다. 실제 Editor 입력 제공자/Native 이름 창을 같은 앱에 붙인 뒤 첫 Fort 후반1·다음0·이후 프레임을 세 역할에서 재검증한다. 그 뒤 Host/Join·Native 전송·전체 Session/슬롯/장기 전역을 이어간다. 이 단위는 원인 판정이며 해당 구현 완료나 LAN 전체 일치로 세지 않는다.

E2206~E2209 네 비회귀 단위 뒤 예정된 웹 Node26 전체7,347/7,347(214,931.0964ms)이 통과했다. 실패/취소/skip/todo는 모두0이며 실제 C++ 창 검사가 모두 끝난 뒤 순차 실행했다. 제품 코드/번들은 변경하지 않았다. 완료 뒤 주기는 Electron2/3·웹 Node26 0/4·Node22 6/8이다.
