# E1680 — 관리자 페이지와 현재 제재·소켓

EL-9a4d2c4의 `ChallengeCommandAdmin.cpp`를 `elecpj/src/root/challenge-command-admin.js`로 옮겼다. 같은 runtime/state/store/scratch·현재 SharedFiles/CommandPages/Transceiver를 사용한다. `ChallengeCommands.cpp`의 실제 `CommandFiles`/`CommandPage` 두 공통 본문은 `challenge-command-common.js`이며 나머지 명령은 후속이다. 이 두 공통 함수만으로 전체 ChallengeCommands를 완료 처리하지 않는다.

비영 관리자 권한, DWORD 곱/덧셈 뒤 실제 남은 CCh 물리, 현재 존/유효 필드·13개 치환 순서, signed 페이지 이동과 최대50 안내를 보존한다. GETPLAYER는 빈 페이지도 송신하고 다른 페이지는 빈 결과를 생략한다. std::string 명령 비교는 첫NUL 뒤 tail도 포함한다. SHUTUP의 현재 marked/저장, ADMIN 토글, FORTBAN/IPBAN 저장 뒤 현재 하위 소켓 닫기, 무효 대상에도 고정 새로고침을 연결했다. 하위 소켓 닫기는 참가자/상위 node/token을 삭제하지 않는다.

```powershell
cmake -S elecpj/tools/native-root-command-admin-oracle -B elecpj/out/e1680-native-command-admin -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1680-native-command-admin --config Release
node elecpj/tools/root-challenge-command-admin-oracle.mjs
node --test elecpj/tests/root-challenge-command-admin.test.mjs
```

실제 CPP TCP2peer×38사례의 전체 CCh/scratch·확장/wire 이벤트·세 사용자 저장 파일·각 EOF BYTE와 일치했다. 원문 물리40번 권한은 연결29 token과 겹치므로 뒤 실제 flush 실패도 별도 관측했다. x86 객체8BYTE의 미작성1..3만 현재 CRT 입력으로 빌리고 작성5BYTE는 독립 A5로 시작한다. 제품 출력은 정규화하지 않았다. private 본문은 명시 템플릿 인스턴스화의 접근 규칙으로 실제 멤버 포인터만 빌린다. 제품 헤더/본문/접근제어/ABI는 변경하지 않는다. 초기 도구의 private 매크로는 MSVC 멤버 심벌을 바꾸므로 폐기했고 최종 도구는 무경고/오류0이다.

집중4/4(3.304초)를 통과했다. 권한2/없는 권한·빈/소문자X·음수/존 경계·32비트 감김·raw FF80/삽입 태그·빈/누락 섹션·미연결 선택 실패와 파일 실패 접두·실제 IO 완료 뒤 소켓 닫기/참가자 보존을 확인했다. 초기 검사 입력의 남아 있던 주소 표·Buffer 타입·실패 주입 메서드를 원문 입력/실제 API에 맞춰 교정했다. 제품 본문은 관측과 처음부터 일치했다.

출처/fixture는 `elecpj/tests/fixtures/root-challenge-command-admin-cpp-20261204.{tsv,json}`, Git 제외 근거는 `elecpj/out/e1680-cpp-{configure,build}.log`·`e1680-focused.log`다. E1679~1680 고정본 lint·Electron 전체666/666(713.382602초), 실패·취소·미실행0을 통과했다. E1681 새 본문/검사는 미포함이다. 정기 웹 Node26 7,143/7,143(870.5725272초)→Node22 7,143/7,143(1260.6567959초)도 순차 통과했다. 각 실패·취소·미실행0이다. 원본/게임/GUI/외부 서버는 열지 않았고 웹 소스/번들은 변경하지 않았다. 전체 CCh 함수 표·최종 서버 owner/앱 LAN은 후속이다.
