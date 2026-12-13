# 실제 C++ 시각 호출 관측과 JS 원점 준비 대조 (E2198)

동일 조건 재생 b8b의 선행인 **b8b1 시각 관측**을 완료했다. C++ 제품 파일과 기존 라이브러리를 바꾸지 않고 검사 CMake의 `LAN_SCENE_RECORD_TIME`(기본OFF)에서 `ClientTimeSource.cpp` 사본의 세 정의만 이름을 바꿔 링크한다. 각 교체 표지는 정확히 한 번 있어야 한다. wrapper는 원래 함수를 한 번 실행한 반환값만 기록한다. 유효성 오류는 원래 몸체에서 전파하며 시간·시드·성공값·ACK를 설정하지 않는다.

`observed-time.cpp`는 명시된 `NETSTORM_USER_DATA` 없이는 거부하고 같은 제품 `UserDataRoot`의 Diagnostics 아래 새 `lan-scene-time.dat`만 만든다. 기존 기록은 덮어쓰지 않는다. 파일 머리 NSTIME02, 연속 두 호출과 반복 수의14BYTE 구간, 정상 종료 표지로 전체 순서를 보존한다. 파서는 부분/누락 마감·종류/값/영 반복·마감 뒤 자료를 거부한다. `CppTimeTapeSource`는 종류가 맞을 때만 호출을 소비하며 불일치 뒤에도 현재 위치를 보존한다. 호출 누락을 임의의 시각으로 보충하지 않는다.

첫 수집은 한 호출 반복 압축으로 실제 세 창/종료0을 확인했지만 약4.86GB를 기록했다(`extracted/e2198-cpp-three-time`). 시작·타이틀 화면의 `Client::PumpMessages()`도 `AdvanceFixedClientTime`을 호출하고 밀리초 조회와 교대하기 때문이다. 따라서 이 전진 호출은 실제 게임 캡처 프레임 수가 아니다. 두 호출 묶음 압축으로 교정한 뒤 **다른 새 격리 루트**에서 다시 수집했다. 첫 자료와 새 전투를 섞지 않는다.

| 두 번째 실제 실행 | host | peer | remote |
| --- | ---: | ---: | ---: |
| 기록된 시각/전진 호출 수 | 1,024,367,382 | 961,361,667 | 824,360,087 |
| 압축 구간(종료 표지 제외) | 18,099 | 18,701 | 11,792 |
| 원시 기록 바이트 | 253,408 | 261,836 | 165,110 |
| 후속 전체 슬롯 수 | 7,613 | 7,613 | 7,613 |
| 후속 캡처 프레임 번호 | 1,759 | 1,032 | 302 |
| 프로세스 종료 코드 | 0 | 0 | 0 |

총2,810,089,136호출을680,354바이트로 보존했다. 시작 화면 바쁜 대기의 실제 호출 횟수이며 게임 프레임이나 게임 규칙 실행 횟수로 해석하지 않는다. 기록 자체의 I/O 비용이 실제 OS 진행 시각에 영향을 줄 수 있으나, 반환값을 다시 계산하거나 동일한 시각으로 간주하지 않는다.

[동일 실행 fixture](../elecpj/tests/fixtures/cpp-lan-time-e2198/manifest.json)에 결과 선언·6전체 덤프·3패킷·3Fort·3checkpoint·3설정·3시각 기록(22자료)을 묶었다. 전체 fixture 크기는1,115,884바이트다. E2196 입력 reader는 선택된 같은 실행의 시각 기록도 해시·정상 마감까지 확인한다. E2194의 시각 기록 부재는 그대로 유지한다. 수집 시 실행본·원문·실제 컴파일 사본의 해시는 manifest에 있다. 원시 MCP·PNG·로그·전문은 `extracted/e2198-cpp-three-time-v2`다.

JS의 **기존 제품 함수 `prepareClientClockOrigin`**에 각 실제 기록을 공급했다. SP 초기화·메시지 펌프의 선행 세 호출을 명시적으로 소비한 뒤 최초 밀리초→time32 초 경계 대기→밀리초/현재초→최초 캡처 시각까지 같은 순서로 소비했다. 같은 공급원으로 원점 준비 부분을 대조한 것으로, 전체 Netstorm 초기화/시작·LAN 재생을 완료했다는 의미는 아니다.

수집은 HJOW-Athlon의 AGENTS 실행 확인 예외에 따라 진행했다. 두 번째 실행 후 선택 네 포트의 TCP listener·UDP endpoint는0이었다(`extracted/e2198-os-ports.json`). 원본/CD·사용자 저장 폴더·C++ 제품 변경은 없다. 자료 사본의 intro/종료 선택 캐시 진단은 기존 E2193과 같이 원시 stderr에 보존하며 무오류 게임 실행으로 합산하지 않는다. 공격·포획·희생·승리·편집 배치를 수행하지 않았다.

Node26/22 시각 기록·동일 실행 입력·패킷·공유 시계/덤프 집중 검사 각25/25, Electron lint·대응표228행·공유 경계57파일/throw28곳·diff 검사가 통과했다. 정기 Electron 전체3,341/3,341(231,178.4575ms, 실패/취소/skip/todo0)도 통과했다. 현재 주기는 Electron0/3·웹 Node26 1/4·Node22 3/8이다.

```powershell
cmake -S elecpj/tools/lan-scene-oracle -B extracted/new-time-build -DLAN_SCENE_RECORD_PACKETS=ON -DLAN_SCENE_RECORD_TIME=ON
cmake --build extracted/new-time-build --config Release
python -X utf8 elecpj/tools/capture-cpp-lan-scene.py --exe extracted/new-time-build/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/new-three-time
```

**남음:** b8b2는 실제 앱 초기화·입력·Native 전송/수신을 같은 시각 호출 경계에 연결하고 전체 JS Session 덤프를 생성한다. 전진 호출과 실제 캡처 프레임·메뉴 사건을 구별하고, 필요하면 검사 사본의 읽기 관측을 보완한다. b9 전체 슬롯 원인 판정·b10 자연 항목 Deck·b11 다른Factory·전체 재접속 복원도 계속 미완료다.
