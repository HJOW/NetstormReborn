# Electron 확대 설정 IPC (E2086)

기존 표시 IPC와 sandbox preload에 `fsr1`의 고정 읽기·불리언 쓰기만 추가했다. 메인은 신뢰된 발신자와 정확한 요청 필드를 확인한 뒤 E2084 저장소를 호출한다. 저장 실패는 오류로 돌려주고 파일 경로, Node API, 임의 IPC는 렌더러에 전달하지 않는다.

Node26·22에서 IPC·preload·저장 및 기존 해상도 관련 검사 각 11/11, Electron lint가 통과했다. 격리 사용자 자료를 사용한 실제 Electron 메인 메뉴에서 preload 읽기→켜기→다시 읽기가 `false → true → true`였고 같은 native 파일을 별도 저장소로 읽어 `true`임을 확인했다. 페이지/콘솔 오류와 외부 요청은 없었다(`extracted/e2086-upscale-ipc-window/`). 편집기 배치는 시험하지 않았다.

아직 이 IPC를 옵션 메뉴 또는 표시 장치에 연결하지 않았다. 기존 해상도 저장의 `fsr1=0` 강제 제거, 지원 탐색 실패 시 선택 차단, 설정 복원과 표시 갱신은 후속 작업이다.
