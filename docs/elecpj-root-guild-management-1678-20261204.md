# E1678 — 현재 길드와 가입 요청 관리

EL-9a5a의 `GuildManagement.cpp`를 `elecpj/src/root/guild-management.js`로 옮겼다. 같은 실제 SharedFiles owner/현재 표·전체 사용자 저장소를 사용하며 생성 시 고정하는 `ROOT_SHARED_GUILD_MANAGEMENT_OPERATIONS`를 제공한다. 같은 길드명/암호의 CString·optional0·현재 회원/요청 순서를 보존한다. 원문 빈 리터럴 포인터 동일성은 명시 `ROOT_GUILD_NAME_SOURCE`로 구별하고 빈 복사 문자열 자체를 금지하지 않는다.

생성의 회원→중복 이름→리터럴 관문, 회원 끝 추가/첫삭제·빈 길드 제거, 정확히1인 모집 토글, 현재 암호 변경과 저장을 연결했다. GuildLogin은 어느 길드든 회원이면 지정 길드의 암호를 비교하는 원문 동작이다. 가입 요청은 길드 존재→정확한 모집1→회원→같은 길드/구독자 중복 순서이며 다른 길드/승인 상태로 거르지 않는다. 승인은 첫 일치만1로 쓰고 이미1이어도 저장한다. 구독자별 요청 제거는 원문0번 누락/매 제거 저장을 유지한다.

```powershell
cmake -S elecpj/tools/native-root-guild-management-oracle -B elecpj/out/e1678-native-guild-management -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1678-native-guild-management --config Release
node elecpj/tools/root-guild-management-oracle.mjs
node --test elecpj/tests/root-guild-management.test.mjs
```

CPP48사례는 현재 공개 API의 모든 반환/물리 오류·논리 길드/요청 표·실제 사용자 저장 BYTE를 대조했고 일치했다. 빈 리터럴/복사·긴 이름·첫NUL/UTF-8/raw 암호·중복 회원/요청·다른 길드 회원 로그인·모집 관문·optional0·첫 승인/0번 누락을 포함한다. 도구의 두 생성 호출은 C++ + 피연산자 평가 순서에 의존하지 않도록 명시 순서로 나눴다. 제품 결과 정규화는 없고 도구 빌드는 무경고/오류0이다.

집중4/4(0.438초)를 통과했다. 각 실제 요청 제거의 저장 횟수와0번 보존, 이미 승인1의 저장, 실제 저장 선택 실패의 현재 행/회원/승인 접두, 미선택 이름/암호·CString 소유 복사도 검사했다. 최종 lint와 E1677~1678 고정본 Electron 전체659/659(401.1951431초), 실패·취소·미실행0을 통과했다. 다음 정기 웹은 E1680 Node26→Node22다.

fixture/출처는 `elecpj/tests/fixtures/root-guild-management-cpp-20261204.{tsv,json}`이며 본문 기준 커밋과 CPP4개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1678-cpp-{configure,build}.log`·`e1678-focused.log`다. 고정 부모 조립/최종 서버 owner는 후속이다. 원본·게임/GUI·네트워크는 열지 않았고 웹 소스/번들은 변경하지 않았다.
