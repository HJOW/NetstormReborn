# E1687 — 현재 Root 진단과 실제 연결

`RootDiagnostic.cpp`(`344cf3393dc0bb06f0a80916b62e8a4ea69c6160`)의 연결·0x11 요청·0x12 응답과 `createRootControl` 고정 표를 이식했다. 실제 transport·주소·RootClock을 사용한다. 연결 전후 게임 시각을 각각 캡처하고 원문 `%f`/128BYTE 로그를 만든다. 요청은 종료/모드 관문·낮은WORD callback 포트·주소 캐시·현재 sender 정리를 보존한다. 응답은 exit 관문을 추가하지 않으며 identity 진단 뒤 현재 주소/응답·Flush 순서를 따른다.

```powershell
cmake -S elecpj/tools/native-root-diagnostic-oracle -B elecpj/out/e1687-native-diagnostic -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1687-native-diagnostic --config Release
node elecpj/tools/root-diagnostic-oracle.mjs
node --test elecpj/tests/root-control.test.mjs elecpj/tests/root-diagnostic.test.mjs elecpj/tests/root-socket-tcp.test.mjs
```

CPP32사례의 전체 번호표/상태·입력·로그/이벤트·실제 TCP2peer/EOF·역방향 callback 연결을 대조했다. 실제 RootClock 정지 상태123.5/125.75를 연결 전후에 읽으며 캐시 주소127.0.0.1:6799와 OS 소켓의 별도 실제 포트는 명시된 다른 입력이다. 12BYTE 응답에서 미작성+8 DWORD만 CPP wire로 빌리고 작성0..7은 A5로 오염시켜 독립 검사했다. 실제 host 시각 구현을 임의0으로 대체했다고 주장하지 않는다.

첫 대조에서 요청 포트65536이0으로 잘린 뒤 Node가 새 연결을 남기는 차이를 발견했다. CPP의 c/cb 실제 포트0 연결은10049·닫힌 flags20/21이다. `root-socket-device.js`는 LAN 정책 확인 뒤 포트0을10049로 실패/반납하며, 후속 닫힌 peer 조회10038은2000 플래그를 추가하지 않는다. 이 부분도 실제 TCP 연관 검사에 추가했다. 소스에 없는 exit 관문/가짜 로그·장치를 추가하지 않았다.

진단 집중4, 인사/LAN4·TCP9를 합친 연관17/17(2.0468818초), lint·Electron 전체691/691(635.2696692초)이 통과했다. 도구 무경고/오류0, 실패·취소·미실행0이다. 전체는 E1686과 공유한 한 번의 고정 작업본 실행이며 후속 Lifecycle 검사는 미포함이다. 최종 앱 owner/OS 장치 조립은 EL-9a1e3이다.

fixture `elecpj/tests/fixtures/root-diagnostic-cpp-20261204.{tsv,json}`에 모든 SHA-256을 기록했다. 출력 SHA는 `4d125e7497239e459f736a630f130bad12b2c13efb8788f99dfac32368d01048`이다. Git 제외 근거는 `elecpj/out/e1687-cpp-{configure,build,collect}.log`, `e1687-zero-target.txt`, `e1686-1687-{focused,lint,electron-full}.log`다. 게임/GUI·외부 서버·웹 소스/번들은 변경하지 않았다.
