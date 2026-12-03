# E1675 — 길드와 가입 요청의 실제 저장

EL-9a5b5의 `SharedGuildStorage.cpp`(`46ca7472d43e3d467c41a767e4f21b03a6a53b15`)를 메인 전용 `elecpj/main/root-shared-guild-storage.js`로 옮겼다. `RootSharedGuildStorage`는 E1672 일반 저장소를 상속해 같은 사용자 경로/reader·blacklist/IP writer와 길드/요청 writer를 함께 제공한다. 최종 서버 owner는 같은 생성 인자로 이 전체 저장소를 생성해야 한다. 생성은 IO를 하지 않는다.

길드는 현재 행 수→signed 모집상태·이름·비밀번호·회원 수·각 signed DWORD 회원/마지막 공백·endl 순서다. 이름/암호를 인용하거나 공백/중복을 제거하지 않는다. 요청은 현재 행 수 뒤 길드·요청자·subscriber/endl→선두공백·현재 승인DWORD/endl의 두 줄이다. 첫NUL 뒤는 CString으로 절삭하고 raw BYTE/UTF-8을 보존한다.

원문 ofstream의 현재 접두를 버퍼에 복사하고 endl마다 실제 OS로 배출한다. 다음 현재 승인값은 첫 줄 flush 뒤 읽는다. write/open/부분 반환은 stream 실패를 유지하되 caller의 필드 조회/물리 검사는 수행한다. 예외 종료에서도 앞서 쓴 접두를 최선 flush하고 파일을 반납한다. 모든 자동 쓰기는 상속한 `Saves` 경로만 사용한다.

```powershell
cmake -S elecpj/tools/native-root-guild-storage-oracle -B elecpj/out/e1675-native-guild-storage -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1675-native-guild-storage --config Release
node elecpj/tools/root-shared-guild-storage-oracle.mjs
node --test elecpj/tests/root-shared-guild-storage.test.mjs
```

현재 CPP의 실제 파일6사례는 빈/복합/첫NUL·UTF-8·공백·중복 회원·signed 범위·비bool 승인값과 CRLF/endl을 포함하며 전체 저장 BYTE가 일치했다. CPP 소스 기준 커밋은 fixture 메타에 기록했다. 출력 정규화는 없고 도구 빌드는 무경고/오류0이다.

집중4/4(1.537초)를 통과했다. 실제 전체 저장소의 일반 writer/사용자 우선 reader/공통 추출 결합, 첫 줄 endl 뒤 현재 승인값, 범위 실패의 행 접두·write/open 실패의 필드 조회와 close를 검사했다. 최종 E1673~1676 고정본 lint·Electron **649/649**(653.851초), 실패·취소·미실행0을 통과했다. 같은 전체 실행을 단위별 횟수로 합산하지 않는다.

fixture/출처는 `elecpj/tests/fixtures/root-shared-guild-storage-cpp-20261204.{tsv,json}`이며 CPP2개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1675-cpp-{configure,build}.log`·`e1675-focused.log`다. 현재 표/최종 SharedFiles owner·실제 앱 서버는 후속이다. 원본·게임/GUI·네트워크는 열지 않았고 웹 소스/번들은 변경하지 않았다.

공통 전체/lint 근거는 `elecpj/out/e1673-1676-{lint,electron-full}.log`다.
