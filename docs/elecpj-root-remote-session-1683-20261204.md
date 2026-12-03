# E1683 — 원격 세션의 현재 입력·출력과 종료 수명

EL-9a5c를 세션 본문→실제 printf→서버 부모로 나눴다. `RemoteCommand.h`의 현재 상태/이벤트와 `RemoteCommandSession.cpp`(`2817e527d60046a4da92fff536c4040d6e636c42`)의 바이트 입력·붙이기/부분 송신·IAC·CR/BS/에코/마스크·현재 callback을 `remote-command-state.js`·`remote-command-session.js`에 연결했다. 이 단위의 printf 장치는 명시 입력이며 실제 좁은 CRT 서식/고정 생성은 E1684다. 서버4칸/포트 부모는 E1685다.

같은4800/160BYTE 버퍼는 최초BSS0 한 번만 만들고 Start는 길이/masking만0으로 만든다. 협상 상태·마스크 문자·사용자 uintptr·버퍼 tail을 지우지 않는다. callback은 현재 함수의 lease/같은 세션/행 전체를 빌린다. End는 소켓 포인터를 먼저 반납하고 이미NULL이어도 Ended를 통지한다. 일반 Poll은 부분 송신/0을 남기고 FlushComplete는 첫 짧은 송신에서 End한다. Node OS 종료 완료는 최종 dispose에서 기다리고 callback의 첫 오류를 보존한다.

```powershell
cmake -S elecpj/tools/native-root-remote-session-oracle -B elecpj/out/e1683-native-remote-session -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1683-native-remote-session --config Release
node elecpj/tools/root-remote-session-oracle.mjs
node --test elecpj/tests/root-remote-session.test.mjs
```

CPP 순수9·실제 TCP21사례의 모든 현재 필드/4800·160BYTE/현재 callback/각 EOF와 일치했다. signed 길이와 실제 물리 관문·겹침 복사·IAC의 비표준 FA/F0 분기·literalFF 무에코·159행에서 나머지 수신 버림·종료 재진입·현재 mask/userData/재시작 tail을 포함한다. 실제 WinSock FIONREAD와 Node의 추가 readonly `availableBytes()`로 이미 보낸 작은 입력 전체가 큐에 도착한 뒤 같은 한 Poll을 실행한다. 반환/버퍼를 주입하거나 출력 정규화하지 않는다.

집중4/4(5.822초) 통과. 별도 명시 OS 계약은 Poll 부분2와 FlushComplete 짧은 송신·callback 교체/비동기 완료·잘못된 Promise 반환 거부·선택 printf의 지역 경계를 확인한다. 닫힌 하위 소켓의 INVALID_SOCKET과 실제 포인터 존재 구별/최종 OS 반납은 E1685 결합 검사에도 포함된다. 도구 무경고/오류0이다. E1681~1685 고정본 lint·Electron 전체682/682(611.6676009초), 실패·취소·미실행0을 통과했다. E1686 이후 본문은 이 전체에 미포함이다.

fixture/출처 `elecpj/tests/fixtures/root-remote-session-cpp-20261204.{tsv,json}`에 소스/도구/EXE/라이브러리/출력 SHA-256을 기록했다. Git 제외 로그는 `elecpj/out/e1683-cpp-{configure,build,collect}.log`·`e1683-focused.log`다. 게임/GUI/외부 서버·웹 소스/번들은 변경하지 않았다.
