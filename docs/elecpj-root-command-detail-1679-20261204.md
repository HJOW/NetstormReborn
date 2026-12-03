# E1679 — 명령 숫자·대문자X 쌍과 페이지 이동

EL-9a5d2의 `CommandDetail.h`(`43488d479be58e5f3612073052d32a865bd980fd`)를 `elecpj/src/root/command-detail.js`로 옮겼다. signed DWORD·하위32비트 덧셈, std::string 전체에서 대문자X 찾기, 각 시작점에서 첫NUL까지 실제 MSVC atoi, 현재 mutable 페이지9개 태그의 원문 순서/6행 이동을 보존한다. Pair는 첫NUL 뒤 X도 찾고 소문자x는 구분자로 쓰지 않는다.

```powershell
cmake -S elecpj/tools/native-root-command-detail-oracle -B elecpj/out/e1679-native-command-detail -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1679-native-command-detail --config Release
node elecpj/tools/root-command-detail-oracle.mjs
node --test elecpj/tests/root-command-detail.test.mjs
```

CPP83행(Pair20·Signed6·Add48·Navigation9)의 전체 raw BYTE/NUL/정수/치환 결과와 일치했다. 집중3/3(0.733초), 도구 무경고/오류0이다. 마지막에 삽입하는 현재 행의 태그를 재검색하지 않으며 UTF-8/raw 소유 BYTE와 signed overflow를 확인했다. fixture/출처 `elecpj/tests/fixtures/root-command-detail-cpp-20261204.{tsv,json}`는 소스/도구/EXE/라이브러리/출력 SHA-256을 기록한다. Git 제외 로그는 `elecpj/out/e1679-{cpp-build,focused}.log`다.

E1679~1680 고정본의 lint·Electron 전체666/666(713.382602초), 실패·취소·미실행0을 통과했다. E1681 새 본문/검사는 이 전체에 포함하지 않는다. 원본·게임/GUI·소켓은 열지 않았고 웹 소스/번들은 변경하지 않았다.
