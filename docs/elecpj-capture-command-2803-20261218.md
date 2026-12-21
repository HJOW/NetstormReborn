# elecpj Capture 명령 (E2803, 2026-12-18)

cpppj의 `Capture` 명령(녹화 중이면 종료, 인자 1이면 시작, 그 밖은 `BeginCapture` 창)이 Electron에서 어디에도 연결되어 있지 않았다.
`screen-capture.js`로 같은 순서를 구현하고, 원본의 연속 8비트 BMP(최대 1000장) 저장은 기존 `GameRecorder`의 화면·게임 소리 WebM 녹화로 대신한다(2026-12-21 사용자 D-EL-8에서 현행 유지로 승인한 원본 대비 차이다).
저장은 기존 내려받기 정책에 따라 사용자 `Captures`에 된다. 한도(1,800초·256MiB)로 스스로 끝난 녹화는 다음 `Capture` 명령에서 저장한다.

- 진입: Tell 본문의 `Capture,1` 단추(`BeginCapture`)와 입력 큐의 명령 사건이다. 일반 화면에서 `BeginCapture`를 여는 단추는 찾지 못했고 원본의 단축키도 확인하지 않았다.
- 검사: 순서·저장·실패 단위 4건. 실제 창 녹화는 확인하지 않았다(MCP 녹화 E2028과 같은 장치).

2026-12-21 E2826: WebM 유지로 확정했다. 명령 자체의 실제 창·파일/트랙 검증은 [EL-9-72](../LEFT_JOBS.webpj.md#el-9-devhelp)에 미완료로 등록했다.
