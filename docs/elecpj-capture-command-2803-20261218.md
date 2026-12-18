# elecpj Capture 명령 (E2803, 2026-12-18)

cpppj의 `Capture` 명령(녹화 중이면 종료, 인자 1이면 시작, 그 밖은 `BeginCapture` 창)이 Electron에서 어디에도 연결되어 있지 않았다.
`screen-capture.js`로 같은 순서를 구현하고, 원본의 연속 8비트 BMP(최대 1000장) 저장은 기존 `GameRecorder`의 화면·게임 소리 WebM 녹화로 대신한다(승인 전 적응이며 원본과 다른 점이다).
저장은 기존 내려받기 정책에 따라 사용자 `Captures`에 된다. 한도(1,800초·256MiB)로 스스로 끝난 녹화는 다음 `Capture` 명령에서 저장한다.

- 진입: Tell 본문의 `Capture,1` 단추(`BeginCapture`)와 입력 큐의 명령 사건이다. 일반 화면에서 `BeginCapture`를 여는 단추는 찾지 못했고 원본의 단축키도 확인하지 않았다.
- 검사: 순서·저장·실패 단위 4건. 실제 창 녹화는 확인하지 않았다(MCP 녹화 E2028과 같은 장치).
