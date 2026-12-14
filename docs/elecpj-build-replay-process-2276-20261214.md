# E2276 — 건설 기록 재생 프로세스 수명

`ClientBuildReplayProcess`를 `SquidProcess`로 구현했다. 생성자는 같은 Client의 현재 context와 `playing=1`을 먼저 공개하고 E2275 바이트 판독기를 실행한다. 판독이 실패하면 현재 context를 반납하되 원문과 같이 playing은 지우지 않는다. 각 프레임은 현재 context를 보유하고 기존 `runBuildReplayFrame`을 사용한다. 완료 시 실제 호스트의 `kill`을 호출하며 Kernel 소멸이 실행 중인 프레임의 context를 먼저 반납하지 않도록 마지막 복귀까지 보유한다. 25바이트 송신 버퍼의 최초 0은 C++ 호스트의 명시 초기 상태와 같다.

실제 `SidPool`·`SquidFactory`·`SquidProcessHost`·`Kernel`로 합성 기록 한 행을 부착해 시각 경과 뒤 목적지 9 패킷, 다음 프레임 자연 종료·Form 반납, Kill 중과 복귀 뒤 context 수명을 확인했다. 생성 중 긴 이름 오류의 publish/playing·반납도 검사했다. 이는 장치 입력을 공급한 실제 JS 프로세스 검사이며 제품 메뉴를 통해 기록 파일을 읽었다는 의미는 아니다.

Node26.13.0·Node22.23.5 관련 검사 각각 22/22, 양쪽 lint·빌드, 웹 번들 최신성/배포 분리 3/3, 양쪽 대응표와 Electron 경계가 통과했다. 최신 `.rec` 선택·호스트 파일 접근·현재 Player source/TYPE 조회·제품 부착·F7 입력과 실제 C++ 기록 재생 비교는 미완료다. 게임 창을 실행하지 않았다.
