# C++ 전체 LAN 장면의 실제 Native 패킷·시드 수집 (E2194)

E2193의 C++ 장면 수집 경로에 `LAN_SCENE_RECORD_PACKETS=ON` 검사 빌드 옵션을 추가했다. 기존 `ClientPacketRecord.cpp` 사본의 생성자에서 격리된 사용자 Diagnostics 파일만 열며, 21바이트 접두·기록 본문·실제 송수신 callback은 기존 코드를 사용한다. 기록 요청 DWORD·패킷·시드·State·성공 결과를 설정하지 않는다. 기본 OFF와 C++ 제품 파일은 유지한다.

HJOW-Athlon의 새 격리 데이터에서 실제 C++ 창 세 개로 로비 입장·Start·로컬 로그인/전체 덤프·정상 종료를 다시 실행했다. 이 실행은 E2193과 다른 무작위 장면이다.

| 관측 | host | peer | remote |
| --- | ---: | ---: | ---: |
| 실제 기록 파일 바이트 | 25,743 | 8,583 | 8,526 |
| 완성된 기록 수 | 275 | 116 | 114 |
| LoginBegin 송신 / 수신 | 3 / 1 | 0 / 1 | 0 / 1 |
| 후속 전체 슬롯(예약 포함) | 8,141 | 8,141 | 8,141 |
| 정상 종료 코드 | 0 | 0 | 0 |

총505건을 원래 파일 순서대로 읽었으며 부분/잘린 기록은 없었다. 호스트의 owner1·2·3 송신과 각 Client의 자기 LoginBegin 수신은 **각34바이트 전체가 같다**. 이번 일반 LAN 시작의 `beginSeed`(+22)·`battleSeed`(+30)는 모두0이고 Zone 여섯 바이트는 `000100b80000`이다. 해당0을 임의의 비영 seed로 바꾸지 않는다. 다른 전투·재접속에서도 항상0이라는 판정은 아니다. 이후 시각/난수 소비·다른 시작/재접속 패킷과 같은 입력의 JS 전체 장면은 별도 검증이 필요하다.

새 `cpp-packet-records.mjs`는 uint32 프레임/주소·signed sender와 double 시각의 uint64 원본 비트를 보존한다. 접두21바이트와 실제 선언 길이로 다음 기록을 찾으며 손상된 방향·부분 접두/본문은 실패한다. 독립 C++ FILE6관측의 두 완성 패킷과 부분 쓰기 자료로 파서를 검사했다. 모든 시드가0인 실제 자료만으로 오프셋을 추정하지 않도록, 기존 독립 `mission-login-x86.tsv`의 비영 시작 시드 `0x12345678`·전투 시드 `0x87654321`·Zone `818283848586`도 직접 해독했다.

완성된 세 기록과 전체 SHA-256·수집 결과·기존 C++ 라이브러리/기록기 및 컴파일 사본 해시는 [fixture](../elecpj/tests/fixtures/cpp-lan-packets-e2194/manifest.json)에 보존했다. 원시 MCP·PNG·전체 Session 두 시점·사용자 파일과 로그는 `extracted/e2194-cpp-three-packets`다. 기존 원본/CD·C++ 소스/라이브러리·기존 fixture는 바꾸지 않았다. 생성한 세 프로세스가 모두 종료0이고 선택 네 포트의 TCP listener·UDP endpoint도0이었다(`extracted/e2194-os-ports.json`).

```powershell
cmake -S elecpj/tools/lan-scene-oracle -B extracted/new-packet-scene-build -DLAN_SCENE_RECORD_PACKETS=ON
cmake --build extracted/new-packet-scene-build --config Release
python -X utf8 elecpj/tools/capture-cpp-lan-scene.py --exe extracted/new-packet-scene-build/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/new-packet-scene
node elecpj/tools/cpp-packet-records.mjs extracted/new-packet-scene/host/UserData/Diagnostics/lan-scene-packets.dat extracted/new-host-packets.json
```

실제 게임 창 실행에는 AGENTS.md의 확인·호스트 예외 규칙을 적용한다. 새 기록 경로를 사용한다. 자료 사본의 intro/선택 캐시 진단은 E2193과 같은 제한으로 원시 stderr에 보존하며 무오류 게임 실행이라고 합산하지 않는다.

Node26/22 각각 파서·실제 세 창 기록·기존 FILE/preload 수명·PacketSources·원본 로그인 검사33/33, Electron lint·대응표·공유 경계가 통과했다. 잘린4바이트 패킷의 마지막 바이트 제거를 ‘본문 부족’으로만 좁혀 기대한 첫 검사1건은 실제 ‘패킷 머리 부족’ 실패였으며, 두 종류의 올바른 거절을 함께 검증하도록 검사만 교정했다. 전체 회귀는 인계의3/4/8단위 주기를 따르며 이번 단위에서는 반복하지 않았다.

**잔여:** 이 실제 C++ 전체 패킷과 Fort/checkpoint·시계/난수 입력을 JS의 같은 시작 경로에 연결한 전체 비교, 자연 항목 Deck/다른 Factory, 재접속 전체 복원은 아직 완료하지 않았다. 패킷이 수집된 사실과 구현 동일성 판정을 구분한다.
