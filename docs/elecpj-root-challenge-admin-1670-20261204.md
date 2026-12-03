# E1670 — CCh 83h 관리자 명령

EL-9a4d2c2의 `ChallengeAdmin.cpp`(`47d5d1e9da4e0570b4f1ef8e9181c85fe0304913`)를 `elecpj/src/root/challenge-admin.js`로 옮겼다. 기존83h receiver/현재 CCh·Move/Reposition/StartBattle·실제 Transport와 같은 함수 표로 연결한다. 암호 전처리는 입력을 바꾸지 않는 지역 위상30회이며 현재 암호/요청의 첫NUL BYTE·대소문자를 그대로 비교한다.

명령0은 활성 여부와 무관한 첫 subscriber의 현재 레코드id로 하위 OS 소켓만 닫는다. CCh token/참가자/상위 노드를 지우지 않는다.3은 signed 초를 현재 예약 장치에 전달한다.4/5는 지정0도 보존한 재배치,6은 원문174/175→166/170 필드 순서의 이동,7/8은 실제 allocator124BYTE→본문/LF/NUL→정확히122BYTE와 현재 확장 여부 방송,9는 현재 관리자BYTE1,10은 실제 전투 시작이다.1/2/그 외의 무동작 분기에서 하위 장치를 요구하지 않는다.

```powershell
cmake -S elecpj/tools/native-root-admin-oracle -B elecpj/out/e1670-native-admin -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1670-native-admin --config Release
node elecpj/tools/root-challenge-admin-oracle.mjs
node --test elecpj/tests/root-challenge-admin.test.mjs
```

실제 CPP 등록83h receiver21사례의 전체 CCh/scratch/RNG/입력/이벤트가 일치했다. 모든 명령·암호 불일치/대소문자/첫NUL·지정0·잘못된 레코드id/전투/참가자·짧은 입력·전체 안내 경계를 포함한다.124BYTE 중 작성하지 않는 안내 tail만 CPP allocator 입력으로 빌리며 작성 접두는0xa5에서 독립 작성한다. CPP 출력 정규화는 없다. 도구 빌드는 무경고/오류0이다.

집중4/4와 로그인/시작 포함14/14(1.719초)를 통과했다. 별도 실제 TCP2peer 검사에서 하위 socket만 닫히고 CCh token/참가자·상위 Node가 남는 것을 확인했다. 실제122BYTE/확장 선택, allocator/예약 실패, 선택되지 않은 장치와 비동기 이동 완료/필드 순서도 검사했다. 최종 lint·E1669~1671 고정 작업본 Electron **627/627**(644.396초), 실패·취소·미실행0을 통과했다. 동일 전체 실행을 단위별 횟수로 합산하지 않는다.

fixture/출처는 `elecpj/tests/fixtures/root-challenge-admin-cpp-20261204.{tsv,json}`이다. 본문과 CPP 하위7개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1670-cpp-{configure,build}.log`·`e1669-1670-focused.log`·`e1669-1671-{lint,electron-full}.log`다. CPP 관측 자체는 소켓/게임/GUI를 열지 않으며 별도 Node 검사는 로컬 TCP만 쓴다. 최종 앱 서버/LAN 전투 완료로 세지 않는다. 웹 소스/번들은 변경하지 않았다.
