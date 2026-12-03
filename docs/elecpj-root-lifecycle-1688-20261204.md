# E1688 — 실제 서버 시작과 종료 수명

`Lifecycle.cpp/.h`(`9971c3cd9b0a7ef5f52a0cbe5e2511054357004a`)를 `RootLifecycle`에 이식했다. 시작은 선택 전역0/현재 pending 닫기·프로세스/소유 번호0·목록/설정·실제 시계·전체 패킷 등록·LAN 공지/Root listener·CCh/뉴스 순서다. 종료는 현재 일반0..255→CCh1..50→보조 서버이며 pending은 다음 시작에 남긴다. 같은 모듈/clock/history·난수/요청 전역을 새로 만들지 않는다. 비동기 재진입은 명시 거부한다.

```powershell
cmake -S elecpj/tools/native-root-lifecycle-oracle -B elecpj/out/e1688-native-lifecycle -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1688-native-lifecycle --config Release
node elecpj/tools/root-lifecycle-oracle.mjs
node --test elecpj/tests/root-lifecycle.test.mjs elecpj/tests/root-process-trace.test.mjs
```

CPP probe는 Server.cpp가 실제 구성한 모듈을 빌린다. 제품 private 선언/ABI를 고치지 않고 명시 인스턴스화로 검사 포인터만 조회했다. 실제 임시 설정/목록·OS Clock.Initialize/우선순위·TCP listener/UDP bind·LAN 공지의10사례다. diag receive/transmit·Root/CCh·잘못된 clientadmin/80BYTE 기록 이름·두 cycle·LAN Root/diag·미지원 IPX 실패를 포함한다. 전체256/32/51 번호표·카운터·선택 옵션/네트워크/프로세스 전역·138개 등록표(version/mismatch/길이/receiver)를 대조했다.

로그는 PID 한 필드만 각 실제 OS 프로세스 값으로 바꾸고 나머지 전체 raw 바이트를 유지한다. OS 시각/미작성 CCh padding을 동등성 필드로 세지 않는다. 실제 시계는 Node에서 UTC/uptime·우선순위 원복/frame 진행을 별도로 검사한다. C++ length_error와 JS RangeError는 같은 물리 범위 실패로 분류한다. 잘못된 UTF-8 목록을 실제 Trace가 재인코딩하지 않도록 raw 입력도 추가했다.

집중11/11(12.3473271초), 도구 무경고/오류0, lint·Electron696/696(491.2561397초), 실패·취소·미실행0을 통과했다. 추가 검사는 UDP/TCP 점유 실패·다음 현재 슬롯·일반→CCh→보조·pending/다음 시작·비동기 재진입·선택 PID 누락이다. 이 전체에 E1689/1690 새 검사는 미포함이다.

**정기 웹:** Node26 7,143/7,143(1177.1502053초), 실패·취소·미실행0 통과. Node22 7,143/7,143(1443.680501초)도 뒤에 순차 실행해 통과했다. 각 실패·취소·미실행0이다. 단위를 마감하며 다음 정기는 E1692 Node26이다.

Windows sendto의 목적지 포트0과 Node dgram 입력 제한의 차이를 확인했다. 정상 LAN 검사는 OS가 고른 유효 포트를 같은 입력으로 공급했다. Node 목적지 포트0을 지원한다고 표시하거나 성공값으로 바꾸지 않았다. LAN 공지는 원문의 실제 IPv4 broadcast이며 공용 IP/외부 서버/DNS는 사용하지 않았다.

fixture `elecpj/tests/fixtures/root-lifecycle-cpp-20261204.{tsv,json}`에 소스/probe/EXE/라이브러리/출력 SHA-256을 기록했다. 출력 `3046ef2b0d609c5de164f0a5b2385710e9c756ea46e3b8d7ce7b0be18745eef6`과 전체 source/probe 해시도 검사했다. Git 제외 근거는 `elecpj/out/e1688-cpp-{configure,build,collect}.log`, `e1688-{focused,lint,electron-full}.log`, `e1688-web-node26.log`다. 게임/GUI·웹 소스/번들은 변경하지 않았다. 최종 앱 owner/main은 후속이다.
