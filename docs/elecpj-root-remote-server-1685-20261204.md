# E1685 — 원격 관리 서버의 실제 네 세션

EL-9a5c의 `RemoteCommandServer.cpp`/`RemoteCommand.h`(`2817e527d60046a4da92fff536c4040d6e636c42`)를 `remote-command-server.js`에 연결했다. 실제 socket 생성 장치를 상위 owner에서 빌리고 네 세션은 E1684 고정 생성 함수로 한 번 만든다. 생성/Bind는 포트를 열거나 handler를 추가하지 않는다. 원본과 같은 기본 비활성이다.

Open의 낮은WORD 포트·실패 listener 보관, 중복Open의333 진단 복귀와 이전 listener 지연 반납, 한 번accept/첫 빈4칸·다섯 번째 연결 닫기, 현재 서버 Started handler와 현재 세션 Poll 순서를 보존한다. Shutdown은 listener open일 때만 세션을 End하고, 최종 dispose는 이전 listener/역순 세션·남은 Node OS 종료를 반납하며 첫 오류를 전달한다. Sets는 nullable·중복·64상한·signed64 최대 관계를 유지하고 Bind는 read/NULL/error를 사용한다.

```powershell
cmake -S elecpj/tools/native-root-remote-server-oracle -B elecpj/out/e1685-native-remote-server -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1685-native-remote-server --config Release
node elecpj/tools/root-remote-server-oracle.mjs
node --test elecpj/tests/root-remote-server.test.mjs
```

CPP13사례의 실제0~5 TCP peer·현재 네 세션/전체 행·로그/handler 이벤트·각 EOF와 일치했다. 비활성/null 접근·범위·첫빈칸/포화·Started/Line 거부·callback 교체·중복Open/닫힌listener/실제 포트 충돌·선택 로그/진단 누락을 포함한다. Node token은 OS fd 숫자가 아니므로 Sets는 개수·세 집합 순서 동등성·signed 최대 관계를 대조한다. 실제 wire는 정규화하지 않는다. 검사의 생성/accept 관찰자는 실제 OS 반환을 그대로 전달한다.

집중3/3(1.009초), 도구 무경고/오류0이다. 추가 계약은 생성/Bind 무IO·64칸/nullable·4GB 초과 핸들·이전 listener 지연 닫기·닫힌 하위 소켓의 남은 세션 포인터/INVALID_SOCKET을 검사했다. E1681~1685 고정본 lint·Electron 전체682/682(611.6676009초), 실패·취소·미실행0을 통과했다. 정기 웹 E1684 Node26 7,143/7,143(898.1468308초)도 통과했다. E1686 이후 새 본문은 이 전체에 미포함이다. 최종 앱 서버 owner/Lifecycle는 후속 EL-9a1e3다.

fixture/출처는 `elecpj/tests/fixtures/root-remote-server-cpp-20261204.{tsv,json}`이며 실제 소스/도구/EXE/라이브러리/출력 SHA-256을 기록했다. Git 제외 근거는 `elecpj/out/e1685-cpp-{configure,build,collect}.log`·`e1685-focused.log`다. 게임/GUI/외부 서버·웹 소스/번들은 변경하지 않았다.
