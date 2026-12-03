# E1672 — 서버 관리 파일 저장소와 실제 텍스트 입력

EL-9a5b1의 `SharedFileStorage.cpp`(`5a40ee379d7ce6d0f6f2ad3771da3b78757fa3da`)를 메인 전용 `elecpj/main/root-shared-file-storage.js`로 옮겼다. 생성은 경로만 보관하고 실제 IO는 선택된 메서드에서 수행한다. 사용자 루트는 기존 `resolveUserDataRoot`가 반환한 값을 빌리며 상대 루트도 cpppj UserDataRoot처럼 절대화한다. 렌더러/모드에는 Node API를 노출하지 않는다.

읽기는 현재 사용자 `Saves`의 같은 파일명→현재 CWD/dataPrefix 순서다. 세.server만 두 경로에 없으면 모듈 옆 불변 `server` 자산을 읽는다. 존재/조회 오류·존재하지만 읽기 불가인 사용자 파일을 번들로 바꾸지 않는다. 자동 저장은 단일 이름 검증 뒤 `Saves`를 만들고 그 안에만 쓴다. 설치 원본을 생성/수정하지 않는다. blacklist/chatlist는 현재 순서/중복·signed DWORD·endl, 주소는 현재16BYTE 첫NUL·raw BYTE를 보존하고 다시 정규화하지 않는다.

`RootTextFileInput`은 실제 파일의 open/eof/fail과 미소비 peek/get을 보관한다. Windows CRLF→LF·CTRL-Z EOF와 get(buffer,30,NUL)의 최대29BYTE/빈 추출 실패·미소비 NUL을 구현했다. 다른 OS 텍스트 모드도 선택 가능하며 파일 열기/읽기/닫기 실패는 원문 기본 iostream 상태로 보관한다. 쓰기 실패/부분 반환 뒤 stream 쓰기는 억제하되 호출자의 현재 목록 조회/물리 검사는 계속한다. 동기 OS 쓰기는 endl 배출을 구현하며 디스크 fsync를 추가하지 않는다.

```powershell
cmake -S elecpj/tools/native-root-storage-oracle -B elecpj/out/e1672-native-storage -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1672-native-storage --config Release
node elecpj/tools/root-shared-storage-oracle.mjs
node --test elecpj/tests/root-shared-storage.test.mjs
```

실제 CPP의 독립 임시 파일36관측은 사용자/설치·현재 dataPrefix/상대 leaf 선택,9개 이름의 읽기/쓰기 관문, signed DWORD/IP 저장 바이트·실패 후 접두, CRLF/끝CR/CTRL-Z/상위BYTE/NUL/빈파일/29·30·58BYTE get의 eof/fail, 누락/모듈 옆.server를 포함한다. JS 실제 파일 결과가 모두 일치했다. 경로 보고만 각 독립 임시 루트 상대 표기이며 파일 바이트/stream 상태는 정규화하지 않았다. CPP 관측 도구는 무경고/오류0이다.

집중5/5(0.383초), lint를 통과했다. 추가로 사용자 파일 읽기/조회 EACCES의 무fallback, 생성 없는 읽기·설치 입력 보존, 한글/공백 경로·raw 주소·명시 POSIX LF, 경로 탈출 거부, read/close 실패·중복 close, write/open/짧은 반환의 현재 목록/물리 검사·반납을 확인했다. Windows CPP36 관문 대조는 Windows에서 실행하며 다른 OS의 실제 실행 확인을 대신하지 않는다. 최종 Electron **632/632**(613.258초), 실패·취소·미실행0을 통과했다. E1672 정기 웹 Node26 **7,143/7,143**(559.434초)→Node22 **7,143/7,143**(905.620초)도 순차 통과했고 각각 실패·취소·미실행0이다. 다음 정기는 E1676 Node26이다.

fixture/출처는 `elecpj/tests/fixtures/root-shared-storage-cpp-20261204.{tsv,json}`이며 CPP2개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1672-cpp-{configure,build}.log`·`e1672-focused.log`·`e1672-lint.log`·`e1672-electron-full.log`, `webpj/extracted/e1672-node{26,22}-full.log`다. 길드/요청 전용 writer와 관리 표/명령 페이지·최종 서버 owner 접합은 별도 단위다. 원본·게임/GUI·네트워크는 열지 않았고 웹 소스/번들은 변경하지 않았다.
