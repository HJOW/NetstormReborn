# E1663 — CCh 주기·난수·전투/가상 참가자 배치

EL-9a4d2a의 `ChallengePeriodic.cpp`(`7087ed4d688d3a77b3f8f8684bb3fd92709586ef`)를 `elecpj/src/root/challenge-periodic.js`로 옮겼다. 실제 `RootChallengeRuntime`에 공급할 함수 표는 identity/core 난수·전투 생성·배치·Tick을 연결한다. 같은 프로세스 `RootRandom`·현재 clock/options·CCh 물리·공유 wire 작성기와 비동기 송신을 사용한다. 최종 서버 owner의 전체 함수 표 조립은 EL-9a4d2d다.

identity는 두 난수, core는26개 난수를 원문 순서대로 소비한다. 배치는 y→x 순서로 최대5후보를 만들고 dx/dy/최종 거리·위치의 float32 저장 경계를 유지한다. 비활성 전투10개와 원문의 stale 참가자0+10/+14를 그대로 읽는다. 이를 의도한 참가자40개의 위치 조회로 바꾸지 않는다. 최선 후보가 미초기화인 경우와 정수 오버플로로 제수가0인 경우는 난수 소비 뒤 명시 오류로 남긴다.

Tick은 전투1..9·참가자1..39의 현재 활성 수를 먼저 센다. 전투 목표는 옵션과 무관한10이며 삭제 대기는 `battleDeadTime < game - lastTime`의 엄격한 부등식이다. 재생성 전 ring 위치를 복사하고 공유23h 송신을 기다린 뒤 다음 현재 슬롯·옵션·시각을 조회한다. 가상 참가자는 기존188BYTE 생성자·25개 이름·실제 CRT clock 장치를 쓰며 전투 배정은8칸 중 빈칸이4보다 많을 때만 한다. 빈칸이 없으면 마지막39번 포인터가 남고 `count > 39` 판정은 생성 시도 뒤에 있다. clock·범위·송신 실패 전 쓰기와 난수 소비를 되돌리지 않는다.

실제 CPP Release 라이브러리에 링크한 검사 도구를 추가했다. 제품 헤더/본문은 수정하지 않고 명시 템플릿 인스턴스화로 private 멤버 포인터를 빌린다. 초기 접근 지정자 매크로는 MSVC의 private/public 심볼 차이로 링크에 실패해 제거했다. 첫 도구 실행의 필수 시계/기록 장치 누락도 수정했고 최종 도구는 예외 원인을 stderr에 남긴다. 도구는 게임·GUI·소켓을 열지 않는다.

```powershell
cmake -S elecpj/tools/native-root-periodic-oracle -B elecpj/out/e1663-native-periodic -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1663-native-periodic --config Release
node elecpj/tools/root-challenge-periodic-oracle.mjs
node --test elecpj/tests/root-challenge-periodic.test.mjs
```

21사례는 난수4개 seed·전투 생성1·배치8·실제 Tick8이다. 좌표 IEEE 비트·최종 난수 DWORD·전체 CCh와5000BYTE 공유 scratch를 비교했다. Tick 활성 참가자의 외부 CRT clock4BYTE(+6c)만0으로 정규화하며 다른 미작성 바이트는 고정 입력에서 그대로 비교한다. 원본 x86 실행 관측으로 세지 않는다. fixture와 메타데이터는 `elecpj/tests/fixtures/root-challenge-periodic-cpp-20261204.*`에 있고 소스·도구·EXE·라이브러리·fixture SHA-256을 기록한다.

집중4/4(0.242초)는 CPP21사례 전체 대조 외에 위치 snapshot/await 후 현재 값, clock·송신 실패의 접두, 옵션 재조회/마지막39번/후단 count 관문을 검사한다. lint·대응표210행(오류0)·경계57파일/직접 오류29곳을 통과했다. E1663~1664 고정본의 최종 Electron591/591(715.278초)도 실패·취소·미실행0으로 통과했다. 동일 전체 실행을 두 단위의 별도 횟수로 합산하지 않는다.

첫 Electron 전체는586개 중584통과·2실패(552.512초)였다. 두 실패는 기존 `editor-scenario-model-cpp.json`·`editor-scenario-controller-cpp.json`의 CRLF 체크아웃 때문에 기대 SHA-256 검사에서 발생했다. LF로 돌린 바이트가 각각 Git HEAD blob과 기존 기대 해시 `e7796c4e…827aa7`·`7552ae32…9d4a25`에 정확히 일치함을 확인했다. fixture 기대값은 변경하지 않고 Git 저장 바이트를 복원했으며 `.gitattributes`에 두 JSON의 LF와 신규 주기 관측의 바이트 보존 규칙을 추가했다. 복원 후 기존 시나리오4+신규 주기4의 집중8/8(11.998초)을 통과했다. 전체는 E1663~1664 고정본으로 다시 실행한다.

복원 자료 점검으로 Chromium 고정 시각4/4(4.2분)를 통과했다. 세 화면비에서 화면 차이0픽셀·덤프 허용 밖 차이0을 유지한다. `extracted/webpj-oracle/225553df/Netstorm.exe`의 존재도 확인했다. 사용자 요청대로 E1664의 정기 웹 Node26→Node22에서 빠진 전체 차례를 회복한다.

Git 제외 근거는 `elecpj/out/e1663-cpp-build.log`·`e1663-focused.log`·`e1663-lint.log`·`e1663-electron-full.log`, `webpj/extracted/e1663-restored-fixed-time.log`다. 웹 소스/번들은 변경하지 않았다. 실제 OS CRT clock 공급·최종 서버 owner·앱 LAN 전투는 후속이며 완료로 세지 않는다.
