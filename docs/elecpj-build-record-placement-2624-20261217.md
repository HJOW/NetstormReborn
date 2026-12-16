# E2624 실제 건설 배치 기록

격리한 Electron 실제 창에서 캠페인 1-1의 사제를 우클릭하고 Construct → Altar를 선택해 합법 위치 `(89, 123)`에 제단을 배치했다. Ctrl+F6의 원래 권한 관문을 통과하기 위해 시험에서만 `player.special=1`을 설정했고, 건설 명령·좌표·기록 내용은 주입하지 않았다. 배치 직후 실제 제단 객체와 SP 3000→2500, 기록 시작·종료를 확인했다. 편집기와 공격·포획·승리는 사용하지 않았다.

실제 파일은 `dais (89.000000, 123.000000) canon=3 rotation=0 delta=0.100000` 및 CRLF다. 배치 전에 읽은 기록 시작 시각과 배치 후 기록 시각, 현재 미리보기의 좌표·인자·방향을 별도 MSVC C++ 프로그램에 전달해 Windows CRT 출력 전체 바이트가 실제 파일과 일치했다. 관측기 소스는 `elecpj/tools/observed-build-record-format/line-dynamic.cpp`이고 빌드·실행 방법은 아래와 같다.

```powershell
cmake -S elecpj/tools/observed-build-record-format -B extracted/record-oracle-build
cmake --build extracted/record-oracle-build --config Release --target record-line-dynamic
$env:NETSTORM_TEST_RECORD_PLACEMENT='1'
$env:NETSTORM_RECORD_FORMAT_ORACLE=(Resolve-Path extracted/record-oracle-build/Release/record-line-dynamic.exe).Path
node elecpj/tools/smoke-build-replay-complete.mjs extracted/새-결과-경로
```

실행 보고와 파일은 `extracted/e2624-placement-record-final/`에 있다. 콘솔 오류·외부 요청 0, Electron 종료 0이다. 기본 Ctrl+F7 재생 모드도 실제 제단 완공·종료 0으로 재검증했다(`extracted/e2624-replay-default/`). Node 26·22 관련 각 9/9, Electron lint·대응표·경계 통과. 이 결과는 한 건물의 실제 배치와 서식 대조이며 모든 건물·LAN 장면의 재생 일치를 뜻하지 않는다.

별도로 현재 제품 소스의 E2396 기록 재생은 host 진행창에서 C++ 868 대 JS 832로 이전 E2563과 같이 실패했다(`extracted/e2624-lan-replay.log`). 나머지 참가자와 안정화는 이 비교에 도달하지 못했으며 EL-9-46·51에 남는다.
