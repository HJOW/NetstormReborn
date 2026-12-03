# E1681 — 전체 87h 길드·페이지 명령

EL-9a4d2c5의 `ChallengeCommands.cpp`(`43488d479be58e5f3612073052d32a865bd980fd`) 나머지를 `elecpj/src/root/challenge-commands.js`로 옮겼다. E1680의 실제 공통 파일/페이지 함수에 더해 현재 요청/모집 길드 행·원문88h 빈 이름 방송과 전체15상위 명령을 연결했다. 템플릿 실제 재읽기 완료→operation/first/second/section 소유 복사→대소문자 구분 선택 순서다.

optional0번 길드, 정확한 모집1, 승인 상태와 무관한 요청 순번/개수, 전체 std::string 길드명 비교와 signed 숫자/페이지를 보존한다. GUILDSUBMIT/GUILDSETPASS는 공통 TIME/존 확장을 하지 않는다. 해산은 먼저 회원 사본을 만든 뒤 제거/실제 저장·회원마다 같은 CCh88h 방송을 순서대로 완료한다. 탈퇴의 응답 뒤 subscriber 재읽기와 신규 길드의 응답/현재 이름 방송도 보존한다. 빈 복사 길드명은 원문 리터럴 포인터와 다르다.

```powershell
cmake -S elecpj/tools/native-root-commands-oracle -B elecpj/out/e1681-native-commands -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1681-native-commands --config Release
node elecpj/tools/root-challenge-commands-oracle.mjs
node --test elecpj/tests/root-challenge-commands.test.mjs
```

실제 CPP87h 입구/TCP2peer×50사례의 전체 CCh/scratch/입력·논리 길드/요청 표·사용자 파일5개·템플릿 로드/확장/wire 이벤트·각 EOF BYTE와 일치했다. 객체8BYTE의 미작성1..3과88h의 실제 미작성 tail만 host 입력으로 빌리고 header/subscriber/이름/종단은 독립 값으로 시작한다. 빈/재읽기 템플릿·두 실제 요청·회원/이름/암호/모집/중복·음수/포화 숫자·raw FF80/NUL·없는 장치/문자열 끝/물리40을 포함한다. 도구 무경고/오류0이며 제품 결과는 정규화하지 않았다.

집중4/4(4.325초) 통과. 템플릿 비동기 완료 후 복사, 저장 실패의 이미 변경한 행/무응답, 확장 뒤 현재 표 조회, full string/NUL과 승인/모집 구별, 탈퇴 응답 뒤 현재 subscriber와88h 잔여 BYTE를 추가 검사했다. 초기 오류 정규식은 원문처럼 실제 NUL 없음 오류도 받도록 고쳤다. 제품 본문은50사례 모두 일치했다.

fixture/출처는 `elecpj/tests/fixtures/root-challenge-commands-cpp-20261204.{tsv,json}`이며 실제 소스/도구/EXE/라이브러리/출력 SHA-256을 기록한다. Git 제외 근거는 `elecpj/out/e1681-cpp-{configure,build,collect}.log`·`e1681-focused.log`다. E1681~1685 고정본 lint·Electron 전체682/682(611.6676009초), 실패·취소·미실행0을 통과했다. E1686 인사/진단 이후 새 본문은 이 전체에 미포함이다. 최신 정기 웹 E1680 Node26/22 각7,143 통과, 다음 E1684 Node26 진행 중이다. 최종 고정 함수 표/서버 owner·앱 LAN은 후속이다. 원본/게임/GUI/외부 서버·웹 소스/번들은 변경하지 않았다.
