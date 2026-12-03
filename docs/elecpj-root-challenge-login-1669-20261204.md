# E1669 — CCh 로그인 본문과 실제 TCP 소유권

EL-9a4d2c1의 `ChallengeLogin.cpp`(`5d41eca51df6798994f20cb2c4ad08b2819538d9`)를 `elecpj/src/root/challenge-login.js`로 옮겼다. 같은 RootLoginRequest의 이전 socket·실제 CCh/Transport·참가자 초기화·공유 wire 작성기를 사용한다. 미선택 독립 socket 생성은 메인 factory hook을 요구하며 원문/외부 클라이언트 검증을 다시 연결하지 않는다.

이름 X 치환은 이전 socket claim 전에 같은 요청에 적용한다. 현재 종료 카운터·선언 이름 길이·중복 subscriber·자동 ban/현재 차단·주소·독립 major/minor 버전 관문 뒤 첫 빈1..39를 게시한다. 실제 sender·buffered·188BYTE 초기화 뒤 Root17h·1Dh·MOD26h·버전 안내·현재 전투/참가자·주소·로그·뉴스·길드 순서다. IP 치환이 꺼져도 parseAddress를 호출하며, 마지막 길드 반복은 순회자가 아닌0번 subscriber를 원래 source에 보내는 원문 동작을 유지했다.

거부는 실제 응답/flush/close를 완료한다. 게시 전 예외만 소켓을 최선 반납하고 게시 이후 실패는 앞서 공개한 현재 연결/참가자를 되돌리지 않는다. 파일 저장/차단·Root 통지·실제 송신의 Promise가 끝날 때까지 기다리며 다음 현재 요청 인자를 다시 읽는다. 뉴스의 빈 문자열과 NULL을 구별하고 객체8BYTE 중 작성하지 않는3BYTE는 실제 host allocator 입력을 요구한다.

```powershell
cmake -S elecpj/tools/native-root-login-oracle -B elecpj/out/e1669-native-login -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1669-native-login --config Release
node elecpj/tools/root-challenge-login-oracle.mjs
node --test elecpj/tests/root-challenge-login.test.mjs
```

현재 CPP 라이브러리를 직접 링크한 실제 루프백 TCP24사례는 성공·거부 코드6/4/3/0/5·이름 정리·자동 ban·버전 AND 관문·MOD 첫NUL·전투0/2·기존 참가자/IP 치환/NULL/parse 실패·뉴스/빈 뉴스·flags·게시 전후 실패를 포함한다. 전체 CCh/scratch/입력/교차 이벤트와 각 peer의 실제 EOF까지 수신한 바이트가 일치했다. OS CRT 초기화 시각4BYTE와 뉴스 객체의 미작성3BYTE만 같은 host 입력으로 공급하며 작성 필드는 독립 계산한다. CPP 출력 정규화는 없다.

집중5/5(2.102초)와 E1669~1670 관련14/14(1.719초)를 통과했다. 추가로 실제 pending1Ch→RootLoginRequest claim→같은 CCh Login→기존 pending 소멸/같은 TCP의1Dh 응답, 미공개/게시 이후 예외, 실제 ban 저장 await 뒤 현재 subscriber, claim 뒤 바뀐 A0 거부를 검사했다. C++ 도구의 최초 Accept 인자/비공개 Flush 호출 오류는 실제 공개 API로 교정했고 최종 도구 빌드 무경고/오류0이다. lint의 미사용 검사 import를 제거했다. 최종 lint·E1669~1671 고정 작업본 Electron **627/627**(644.396초), 실패·취소·미실행0을 통과했다. 동일 전체 실행을 단위별 횟수로 합산하지 않는다.

fixture/출처는 `elecpj/tests/fixtures/root-challenge-login-cpp-20261204.{tsv,json}`이며 CPP6개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1669-cpp-{configure,build}.log`·`e1669-focused.log`·`e1669-1670-focused.log`·`e1669-1671-{lint,electron-full}.log`다. 게임/GUI·외부 서버는 열지 않았고 앱 안 최종 서버 owner/LAN 전투 완료로 세지 않는다. 웹 소스/번들은 변경하지 않았다.
