# E1668 — CCh 전투 시작·퇴장·재배치

EL-9a4d2b4의 `ChallengeBattleLaunch.cpp`(`455bf786597ef56b4105184b87411f512ab11e19`)를 `elecpj/src/root/challenge-battle-launch.js`로 옮겼다. 실제 같은 CCh/시계/프로세스 난수·Move/Ready/참가자·공유 wire·전송/종료를 사용한다. SailOut은 임시 bit8/선택 bit10→원문 float32 난수 위치→현재 레코드id로 Move→원래 레코드 bit8 해제다. 재배치는 선택0도 optional 값으로 처리하고 이동 뒤 다음 현재 명단을 읽는다.

시작은 각 현재 참가자 bit20/22h 방송 뒤71BYTE 행을 만든다. 현재 슬롯의 주소·현재 이름32BYTE와 subscriber를 쓰고 이름/주소는 원문의 고정 strncpy 패딩/절삭을 지킨다. 현재 identity와 정확히 네 난수로 seed를 만든 뒤 master1Ah→현재 master peer/loopback local 치환→전체 명단1Bh→CCh40연결 flush→현재8명 종료→24h 방송→전체 전투344BYTE 초기화/현재 game 시각 순서를 보존한다. 미작성 주소 tail은 실제 host allocation 입력을 요구하며 실패를 전투 삭제 성공으로 만들지 않는다.

```powershell
cmake -S elecpj/tools/native-root-launch-oracle -B elecpj/out/e1668-native-launch -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1668-native-launch --config Release
node elecpj/tools/root-challenge-launch-oracle.mjs
node --test elecpj/tests/root-challenge-launch.test.mjs
```

현재 CPP를 직접 링크한 순수18사례는 전체/지정/0번 재배치·invalid/NaN 실패 접두·현재 레코드id·Ready의 실제 퇴장/시작 실패를 포함하며 전체 CCh/scratch/RNG/입력/이벤트가 같다. TCP 모드는 실제 C++ 소켓 두 peer를 CCh로 이전해 Ready→Start→EndParticipant를 실행했고, Node 실제 SocketDevice 두 peer의 결과와 대조했다.14개 논리 송신·25개 교차 이벤트·최종 CCh/scratch/RNG/입력과 실제 EOF까지 수신한265/142BYTE가 전부 일치했다. 전체 TCP 출력은31행이다.

ephemeral port를 비교 값에 섞지 않도록 두 구현에 같은 주소 formatter/local 장치 계약을 공급했다. 실제 peer IPv4 조회와 loopback 분기는 그대로 검사한다.1Bh에서 작성하지 않는 주소 tail만 CPP 관측 바이트를 입력으로 빌리며, 헤더/seed/주소 작성 영역은0xa5로 채워 시작하므로 해당 필드 누락을 기대값 복사로 숨기지 않는다. CPP 출력의 바이트 정규화는 없다. 원본 x86 실행/실제 앱 LAN 전투 확인으로 세지 않는다.

fixture/메타는 `elecpj/tests/fixtures/root-challenge-launch-cpp-20261204{-pure.tsv,-tcp.tsv,.json}`이다. 하위 CPP8개 소스·도구·EXE·라이브러리·두 fixture SHA-256과 환경을 기록했다. 초기 도구의 전송 초기화 괄호 누락을 고쳐 최종 빌드 무경고/오류0을 확인했고, 검사에서 file URL을 경로 문자열로 넘긴 실패는 URL 객체로 고쳤다.

집중5/5(0.895초)는 CPP18사례·실제 TCP2peer 전체 외에30BYTE 주소/선택 allocator/flush 실패 접두, 정확한4난수,1Ah 뒤1Bh/flush/종료 미진행, 실제 종료 뒤 현재 game 시각을 검사했다. 최종 lint와 E1665~1668 고정본 Electron **614/614**(436.416초), 실패·취소·미실행0을 통과했다. E1668 정기 웹 Node26도 **7,143/7,143**(634.732초), 실패·취소·미실행0을 통과했다. 최신 Node22는 E1664의7,143/7,143이며 다음 두 버전 정기는 E1672다. Git 제외 근거는 `elecpj/out/e1668-cpp-configure.log`·`e1668-cpp-build.log`·`e1668-focused.log`·`e1665-1668-lint.log`·`e1665-1668-electron-full.log`, `webpj/extracted/e1668-node26-full.log`다. 웹 소스/번들은 변경하지 않았다.
