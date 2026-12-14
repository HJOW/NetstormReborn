# E2280 — Electron 건설 기록 입력 연결

Electron에서 보조 기능이 활성화된 비일시정지 게임의 Ctrl+F7을 고정 기록 파일 판독과 현재 Client의 건설 기록 재생 프로세스에 연결했다. Ctrl+Shift+F7은 원본의 다음 단계 입력을 예약한다. Electron 호스트 장치가 없는 웹에서는 기존 F7 처리와 Shift+F7 스크린샷 경로를 유지한다. 현재 Client가 교체된 뒤 이전 재생이 새 세대를 사용하지 않도록 수명을 검사한다.

실제 Electron 캠페인 1-1 창에서 격리 사용자 자료의 `Captures/BuildRecords/d/0.rec` 한 행을 읽고 Ctrl+F7을 눌렀다. 개발자 보조 키 관문만 디버그 장치로 활성화했고 게임 규칙이나 성공 상태는 변경하지 않았다. 현재 Session의 실제 송신 호출에서 대상 9의 25바이트 건설 요청 한 건(TYPE 128, 좌표 10.5, 10.5)을 관측했고 재생 상태는 0으로 돌아왔다. 오류와 외부 HTTP 요청은 0이었다. 기록은 Git 제외 `extracted/e2280-build-replay-confirm/report.json`, 재현 도구는 [smoke-build-replay.mjs](../elecpj/tools/smoke-build-replay.mjs)다.

이 관측은 요청 전달까지만 확인한다. 실제 건물 완성과 같은 기록을 사용한 C++ 실행 결과 대조는 아직 확인하지 않았다. E2278에 기록한 파일 수명 차이, 실제 C++ Session 사건 및 수입 할당 입력 수집과 동일 입력 재생도 남는다.

관련 Node 26·22 검사 각각 39/39, 웹·Electron lint와 빌드, Electron 대응표·경계 검사가 통과했다. 웹 번들 최신성 및 Electron 분리 검사도 3/3 통과했다.
