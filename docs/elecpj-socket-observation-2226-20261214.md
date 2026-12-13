# E2226 — 같은 C++ 실행의 실제 Winsock/부분 BYTE 관측

기존 검사 실행본에 기본 꺼짐인 `LAN_SCENE_RECORD_SOCKETS`를 추가했다. 켜려면 같은 실행의 시각/프레임 관측도 필요하다. 제품 `cpppj/src`와 원본 파일은 보존하며 생성한 `LocalTcpTransportScene.cpp`의 OS 호출 이름만 관측 래퍼로 연결한다. 실제 OS 함수를 한 번 실행하고 원래 반환값·Winsock 오류를 그대로 돌려준다. 관측 쓰기 뒤에는 원래 Winsock 오류 상태를 복원한다.

소켓 생성/비차단/bind/listen/connect/select/accept/recv/send/close와 원래 MOD 장치가 요청한 GetTickCount64를 기록한다. 요청 길이와 실제 양수 소비 길이, would-block·EOF·부분 BYTE, select 입력/출력 집합과 원격 주소를 구분한다. 각 행은 현재 프레임·0/2/1 위치·이미 소비한 게임 시각 호출 수를 담는다. 기록을 위해 OS 게임 시계를 추가 조회하거나 프레임을 전진시키지 않는다. 기존 파일 덮어쓰기·실제 사용자 폴더 사용은 거부하고 정상 마감 표지를 남긴다.

VS18 2026 x64 Release 검사 실행본 SHA-256은 `d101194dcc45f01d6f13820db7f785baddc362ff315d0c2c82bc1e3cb6855b12`다. HJOW-Athlon에서 기존 수집기로 새 격리 `extracted/e2226-socket-scene`의 실제 세 C++ 창을 실행했다. 원래 메뉴/이름/Host·Join·세 명단/Start·세 State14/Ready 뒤11.397827초를 자연 대기했고 begin/settled 전체 Session과 각976바이트 저장을 보존했다. Host/Peer/Remote의 begin 프레임은1684/946/201, settled는2478/1769/1098이고 종료 코드 모두0이다. 실제 공격·포획·희생·승리나 편집 배치는 수행하지 않았다.

소켓 원문은 Host5,500행/334,973바이트, Peer3,712행/224,097바이트, Remote2,250행/138,426바이트다. 생성과 accept를 포함한 실제 핸들은 모두 같은 순서의 close로 끝났다. 새 `cpp-lan-socket-input-e2226` fixture는29파일/1,701,750바이트이며 압축 앞/뒤 해시·전체 패킷/Fort/최종 cfg/checkpoint·서로 다른 두 Session·원래 MCP 입력16건과 전체 출처 해시를 함께 묶는다. 최종 cfg/checkpoint를 시작 입력으로 사용하지 않는다. `pack-cpp-lan-socket-fixture.py`는 게임을 실행하지 않고 정상 종료 자료를 신규 허용 폴더에만 보관한다.

새 reader는 정상 마감/실제 순서·정수 폭·수신/송신 BYTE 길이·select의 요청/준비 집합과 반환을 검증한다. 모든 행을 동일 실행의 시각/프레임 경계와 대조한다. 기존 전체 재생 입력 reader가 LoginBegin·참가자/전체 Session/저장도 확인한다. 미마감·순서 누락·BYTE 변조·미지원 API·준비0 위조·다른 프레임/시각 혼합은 거부한다.

이 실행에서 Peer는71프레임에159바이트 MOD 제안을 보냈고72프레임의16바이트 응답 요청은 실제 Winsock10035였다.73프레임에16+143바이트 응답을 받고56바이트 ACK와51바이트 Join을 보냈다. Remote는 같은 응답/ACK/Join을72프레임에 처리했다. 두72프레임의0→2 게임 밀리초 조회 수는 각각1/2다. 이 차이를 실제 부분 IO와 연결해 볼 수 있지만, E2199 Canonical에 새 실행의 바이트/시각을 대입하지 않는다. E2225 Peer72 실패를 해결했거나 전체 JS 재생을 통과한 것으로 합산하지 않는다.

최종 Node26·Node22 관련 각18/18(1,150.2428ms / 1,263.6259ms), 실패/취소/skip/todo0이다. 최초 lint의 미사용 초기 대입1곳은 제거한 뒤 최종 lint를 통과했다. 실제 C++ 관측 빌드·기본 꺼짐 configure·시각/프레임 없이 켠 configure 거부, 대응표228행·공유 경계57파일/직접 throw28곳도 통과했다. Electron/웹 제품 소스·번들은 바뀌지 않아 E2225의 최종 배포용 빌드를 유지한다.

이번 단위는 실제 IO 관측과 같은 실행 reader 완료다. 다음은 이 기록을 소비하는 명시 IO 장치와 실제 보호 채널의 경계 비교, 이어서 전체 장면 재생이다. E2226 뒤 주기는 Electron1/3·웹 Node26 1/4·Node22 7/8이다. 다음 비회귀1단위 뒤 웹 Node22,2단위 뒤 Electron,3단위 뒤 웹 Node26 전체를 순차 실행한다. 최신 정기 전체는 E2225 Electron3,408/3,408·웹 Node26 7,349/7,349와 E2219 웹 Node22 7,349/7,349다.
