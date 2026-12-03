# E1667 — CCh 준비·시작/퇴장 요청

EL-9a4d2b3b의 `ChallengeReady.cpp`(`455bf786597ef56b4105184b87411f512ab11e19`)를 `elecpj/src/root/challenge-ready.js`로 옮겼다. subscriber의 첫0..39 일치(비활성0번 포함)·현재 target/전투·두 번의 flags 쓰기·reset/준비·시작/퇴장 선택과 현재 명단 통지를 보존했다. E1666의 실제 비동기 종료를 기다리므로 미발견 대상의 Kicking 로그를 먼저 쓰지 않는다.

reset은 입력 bit4000/2를 차례로 내리고 현재8명 bit2를 해제한다. 공유22h 작성 뒤 현재 target 소속을 다시 읽어 송신하며 입력/scratch 별칭을 유지한다. 시작 검사는 첫 미준비에서 멈추고 폐기 pirate 제한/외부 검증을 추가하지 않는다. 퇴장은 현재 요청 subscriber를 다시 찾고 현재 소속 관문 뒤 금지16칸을 겹침 이동·현재 subscriber 기록·실제 SailOut 순서로 처리한다. 미연결 선택 본문을 성공으로 바꾸지 않는다.

```powershell
cmake -S elecpj/tools/native-root-ready-oracle -B elecpj/out/e1667-native-ready -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1667-native-ready --config Release
node elecpj/tools/root-challenge-ready-oracle.mjs
node --test elecpj/tests/root-challenge-ready.test.mjs
```

CPP 직접 처리14사례의 전체 CCh/scratch/입력·로그·늦은 범위 실패가 무정규화로 일치했다. fixture/메타는 `elecpj/tests/fixtures/root-challenge-ready-cpp-20261204.*`이며 소스·도구·EXE·라이브러리·fixture SHA-256을 기록한다. 집중6/6(1.219초)은 실제 종료 완료/실패 전파·시작 API await/조기 복귀·미연결 퇴장 실패 접두·reset 뒤 현재 subscriber/소속·await 뒤 다음 현재 명단/소속을 검사했다.

직접 CPP14사례는 StartBattle/SailOut 선택 전의 본문 범위다. 두 실제 하위와의 결합은 E1668의 CPP 순수 Ready 퇴장/시작 실패3사례와 실제 TCP2peer Ready→Start→EndParticipant에서 보완했고 전체 CCh/scratch/RNG/입력·논리/원시 wire·교차 이벤트가 일치했다. 이 TCP 검사는 게임/GUI를 열지 않는다.

최종 lint와 E1665~1668 고정본 Electron **614/614**(436.416초), 실패·취소·미실행0을 통과했다. 동일 전체 실행을 단위별 횟수로 합산하지 않는다. Git 제외 근거는 `elecpj/out/e1667-cpp-configure.log`·`e1667-cpp-build.log`·`e1667-focused.log`·`e1668-focused.log`·`e1665-1668-lint.log`·`e1665-1668-electron-full.log`다. 웹 소스/번들은 변경하지 않았다. 실제 앱 LAN 전투는 후속이다.
