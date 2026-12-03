# E1673 — 명령 페이지의 BYTE 치환과 현재 템플릿

EL-9a5d1의 `CommandPages.cpp`(`2113a51ecce636d6bd2fd0e2bbc28891eb8c4172`)를 `elecpj/src/root/command-pages.js`로 옮겼다. `RootCommandPage`가 가변 std::string의 전체 raw BYTE/NUL tail을 소유한다. 호출자는 mutable page를 치환/확장한 뒤 `bytes()`를 실제 wire 작성기에 전달한다. 현대 CPP 문자열 인자는 UTF-8, 파일/wire 인자는 raw BYTE를 유지한다.

섹션은 첫NUL·끝NUL 위치의 검색 제외·시작 마커 부재의 -1+길이 뒤 END 검색 순서를 따른다. 치환은 원문 사본의 겹치는 일치도 세며 현재 문자열의 inclusive erase/insert 관문·DWORD 위치 보정·limit0/음수와 signed 정수 출력을 보존한다. 삽입한 tag를 다시 검색하지 않고 첫NUL 뒤 tail도 현재 쓰기 뒤까지 유지한다.

Load는 실제 E1672 저장소의 Admin.server→Update.server→Guild.server를 매번 새로 열어29BYTE get/NUL 미소비로 구분자 없이 잇는다. Expand는 실제32비트 OS 현지시각의 영어 asctime 앞19BYTE+`: `→현재0..50 비NULL 존 순서다. 링크의 원문 `herf` 철자/괄호 없는 X1도 유지했다. 생성/Bind는 IO를 하지 않으며 같은 장기 owner를 CCh의 `commandTemplates`/`expandCommandPage` hook에 빌린다.

```powershell
cmake -S elecpj/tools/native-root-pages-oracle -B elecpj/out/e1673-native-pages -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1673-native-pages --config Release
node elecpj/tools/root-command-pages-oracle.mjs
node --test elecpj/tests/root-command-pages.test.mjs
```

CPP46행은 섹션15·겹침/limit/UTF-8/NUL 치환17·signed 정수4·실제 파일 Load6/재읽기1·현재 Expand1·독립 localtime 입력2다. JS 전체 BYTE/NUL tail/오류와 실제 파일 결과가 일치했다. 달력은 별도 CRT localtime 필드만 같은 host 입력으로 공급해 다른 OS 시간대에서도 제품 결과 복사를 피한다. CPP 출력 정규화는 없다. 도구 빌드는 무경고/오류0이다.

집중5/5(1.253초)를 통과했고 lint를 수행했다. 실제 현재 파일 재읽기, 빈 사용자 파일 우선, 텍스트 CRLF/NUL/CTRL-Z, TIME 뒤 현재 존 변경·시계 한 번/태그 부재에도 시계 호출, 생성/Bind의 IO 미호출·선택 파일 실패, 소유 BYTE/반환 사본·잘못된 mutable 페이지/달력 관문도 검사했다. 최종 E1673~1676 고정본 lint·Electron **649/649**(653.851초), 실패·취소·미실행0을 통과했다. 같은 전체 실행을 단위별 횟수로 합산하지 않는다.

fixture/출처는 `elecpj/tests/fixtures/root-command-pages-cpp-20261204.{tsv,json}`이며 CPP3개 소스·도구·EXE·라이브러리·출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1673-cpp-{configure,build}.log`·`e1673-focused.log`·`e1673-lint.log`다. 최종 CCh Command/CommandAdmin과 서버 owner 접합은 후속이며 원본·게임/GUI·네트워크는 열지 않았다. 웹 소스/번들은 변경하지 않았다.

공통 전체/lint 근거는 `elecpj/out/e1673-1676-{lint,electron-full}.log`다.
