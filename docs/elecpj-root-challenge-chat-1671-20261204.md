# E1671 — CCh 41h 채팅과 현재 수신자/감시자

EL-9a4d2c3의 `ChallengeChat.cpp`(`7c9f4f9215948ed71fccf839d3acd22922907a52`)를 `elecpj/src/root/challenge-chat.js`로 옮겼다. 실제41h receiver·같은 mutable 입력/CCh·현재 옵션·실제 CRT 시계/송신을 사용한다. 종료/CHAL 진단·signed 존/현재 token 뒤 본문을 호출하며 별도 활성/로컬 관문을 추가하지 않는다.

본문 시작은 signed nameLen, 수신자 시작의 bufferLen은 unsigned WORD다. 첫NUL 원문 사본의 부분 검색 `.test`/`.test1`와 LF 개수·raw BYTE 오프셋의 모든 `~4` 치환을 보존했다. 줄/빈도 경고의 CP1252 92h를 UTF-8로 바꾸지 않는다. 빈도는 DWORD 차→signed idiv1000→float32·현재 penalty이며 동률이면 별도 두 번째 CRT 시각으로 재시작한다. 관리자BYTE가 정확히1인 경우만 제한을 우회하고 비영 관리자의 직접 수신/감시는 별도 규칙이다.

일반 채팅은 원래 수신자 수를 보관하되 같은 입력의 첫 대상DWORD를 계속 덮는다. 각 직접 송신 완료 뒤 현재 첫 subscriber/레코드id/연결·발신자 mute를 다시 조회한다. 마지막 감시자 순회도 현재 연결/비영 관리자와 최종 대상DWORD·addrLen1을 그대로 보낸다. 방송은 addrLen을0으로 바꿔 같은 실제 현재 CCh에 보낸다.

```powershell
cmake -S elecpj/tools/native-root-chat-oracle -B elecpj/out/e1671-native-chat -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1671-native-chat --config Release
node elecpj/tools/root-challenge-chat-oracle.mjs
node --test elecpj/tests/root-challenge-chat.test.mjs
```

실제 CPP 루프백 TCP3peer×24사례의 전체 CCh/scratch/입력/이벤트와 각 실제 EOF 바이트가 일치했다. 방송/명령·다중 줄/빈도·UTF-8 앞의 색상 치환·muted/비활성 수신자·관리자1/2·빈/음수 이름 길이·잘못된 bufferLen/존·중복 수신자·0번 첫일치·exit/진단을 포함한다. 현재68/재시작6c DWORD만 실제 CRT clock 입력으로 공급하고 CPP 출력 정규화는 하지 않는다. 최종 서버 owner가 이 CRT 시계 장치를 연결해야 한다.

집중4/4(4.571초)를 통과했다. 별도 동률/정수초/두 번째 clock/NaN threshold, 직접 송신 await 뒤 현재 대상과 관리자 변경·마지막 대상 감시 송신, 명령 대소문자/원문 보존·줄 거부의 시계 미호출·92h raw BYTE를 검사했다. 도구 빌드는 무경고/오류0이다. lint의 미사용 검사 import를 제거했다. 최종 lint·E1669~1671 고정 작업본 Electron **627/627**(644.396초), 실패·취소·미실행0을 통과했다. 동일 전체 실행을 단위별 횟수로 합산하지 않는다.

fixture/출처는 `elecpj/tests/fixtures/root-challenge-chat-cpp-20261204.{tsv,json}`이며 CPP5개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1671-cpp-{configure,build}.log`·`e1671-focused.log`·`e1669-1671-{lint,electron-full}.log`다. 게임/GUI·외부 서버는 열지 않았고 앱 서버/LAN 전투 확인으로 세지 않는다. 웹 소스/번들은 변경하지 않았다.
