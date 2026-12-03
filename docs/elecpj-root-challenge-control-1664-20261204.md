# E1664 — CCh 전투 제어 수신·옵션·설명

EL-9a4d2b1의 `ChallengeBattleControl.cpp`(`43488d479be58e5f3612073052d32a865bd980fd`)를 `elecpj/src/root/challenge-battle-control.js`로 옮겼다. 수신·옵션 변경·옵션 조회·설명 변경을 실제 runtime 함수 표에 공급한다. 이동·준비·관리 본문은 해당 후속 단위에서 같은 표에 연결하며 선택된 누락 본문은 명시 오류를 유지한다. 최종 서버 owner 조립은 EL-9a4d2d다.

수신은 종료 요청의 비복귀 장치·CHAL 진단·signed 존·현재 CCh 토큰 관문을 차례로 적용한다. 10h 카운터 요청은 참가자 권한/요청 수치 대신 비영 여부만0/1로 쓴다. 나머지는 같은 mutable packet을 하위 본문에 전달하고 비동기 완료를 기다린다. 등록 session의 대여가 await 중 유지되고 signed 음수 존은 실제 입력 필드를 읽기 전에 돌아간다.

옵션 변경은 최초 자기 전투의 DWORD 물리 주소를 고정한 뒤 현재 소속/master 관문과 요청 길이를 조회한다. 길이가160 이하일 때만 해당 범위를 복사하며 보관 길이는 낮은BYTE만 쓴다. 길이가 초과돼도 오류 로그 뒤 현재 명단 bit2 해제/22h와 원래 입력 송신을 계속한다. 공유 packet 작성 뒤 요청의 전투BYTE를 다시 읽으므로 입력과 scratch가 같은 물리인 경우에도 원문 별칭을 보존한다. 송신 실패는 앞선 옵션 복사/첫 참가자 갱신만 남긴다.

옵션 조회는 논리10칸 검사 없이 요청 BYTE의 DWORD 주소 계산 뒤 전체 CCh 물리를 확인한다. 유효 비트가 있으면 소속/master·보관 길이와 무관하게160BYTE 전체를67h로 응답한다. 전투10 주소가 실제 참가자0 물리와 겹치는 사례도 원문과 같다. 설명 변경은 관리자 예외·marked 관문 뒤 요청 전투가 아닌 자기 전투에 쓴다. 길이0은 설명 직전 옵션BYTE를0으로 바꾸며 길이42 이상은 보관만 생략하고 입력71h 전체 방송을 계속한다.

```powershell
cmake -S elecpj/tools/native-root-control-oracle -B elecpj/out/e1664-native-control-final -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1664-native-control-final --config Release
node elecpj/tools/root-challenge-control-oracle.mjs
node --test elecpj/tests/root-challenge-control.test.mjs
```

실제 CPP 등록 receiver21사례(옵션9·설명10·카운터2)의 전체 CCh·5000BYTE scratch·입력·UTF-8 로그와 명시 실패가 일치했다. 정규화한 바이트는 없다. fixture·메타데이터는 `elecpj/tests/fixtures/root-challenge-control-cpp-20261204.*`이며 소스·도구·EXE·라이브러리·fixture SHA-256을 기록한다. 게임·GUI·소켓을 열지 않는 CPP 호출 관측이며 원본 x86 실행 동일성으로 세지 않는다.

집중5/5(0.378초)는 CPP 전체 대조 외에 receiver/session 대여·signed 존·종료, 공유 입력 별칭과 송신 실패 접두,160BYTE 조회/물리 범위, 관리자/marked/길이0/초과 설명을 검사했다. 초기 검사에서 마지막 TSV 행의 빈 로그 열을 `trimEnd()`가 지운 문제와 session 생성 전 등록으로 대여 표식이 없던 시험 구성을 수정했다. 제품 본문을 기대값에 맞춰 변경하지 않았다. C++ 도구의 narrowing 경고도 명시 BYTE 값으로 고쳤으며 최종 빌드 경고/오류0이다.

lint와 E1663~1664 고정본 Electron591/591(715.278초)을 통과했다. 동일 전체를 두 단위의 별도 실행 횟수로 합산하지 않는다. 첫 정기 웹 Node26은7,143개 중7,141통과·2실패(1320.612초)였다. 두 실패는 `fonts/Galmuri11-LICENSE.txt`의 CRLF 체크아웃 때문에 자산/매니페스트·한국어 글꼴 원문 비교에서 발생했다. Git 원본·웹 배포본·매니페스트는4,360BYTE/SHA-256 `86a3ee9495f942f0243f18c103da9faca27adb88142613edb8bb852e56c892c1`로 같았다. 소스 라이선스를 Git 바이트로 복원하고 `.gitattributes`에 바이트 보존 규칙을 추가했으며 기대값/배포본/매니페스트는 변경하지 않았다. 복원 후 check-assets와 관련28/28(4.239초)을 통과했다.

최종 정기 웹 Node26 **7,143/7,143**(643.736초)→Node22 **7,143/7,143**(1196.478초)를 순차 통과했다. 각각 실패·취소·미실행0이다. E1652·E1656·E1660의 빠진 차례는 사용자 결정대로 이번 E1664로 회복했고 다음 정기는 E1668 Node26이다. 근거는 Git 제외 `elecpj/out/e1664-cpp-configure.log`·`e1664-cpp-build.log`·`e1664-focused.log`·`e1663-1664-lint.log`·`e1663-1664-electron-full.log`, `webpj/extracted/e1664-assets-audit.log`·`e1664-assets-restored.log`·`e1664-assets-focused.log`·`e1664-node26-full.log`·`e1664-node26-full-final.log`·`e1664-node22-full-final.log`다. 웹 소스/번들은 변경하지 않았다. 실제 앱 LAN 전투 완료로 세지 않는다.
