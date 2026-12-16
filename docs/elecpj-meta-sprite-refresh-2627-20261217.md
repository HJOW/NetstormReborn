# E2627 메타 그림 갱신 본문

참가자·전투섬·일반 Sprite의 현재 화면 사각형을 확대 기준에 맞게 계산하고 연결 Form의 다음 SID를 갱신 전에 저장해 Gump를 다시 그리는 원문 본문을 이식했다. 일반 Sprite는 실제 표시 바이트도 원문 위치에서 초기화한다. 미연결 효과를 성공으로 대체하지 않는다.

현재 cpppj 제품 라이브러리의 독립 관측기 `elecpj/tools/meta-island-rig-probe/sprite-refresh.cpp`로 배율·종류·dead 진단·일반 Sprite 여섯 입력을 수집했다. `elecpj/tests/fixtures/meta-sprite-refresh-cpp-20261217.tsv`의 SHA-256은 `e91e60eeac956e683f2c0cc959238a7569db89431bf3f24d39022ffc95dc01cb`다. Node 26·22 각 2/2에서 이 여섯 출력과 Form 선저장·순환·미연결 경계를 확인했고 Electron lint·빌드·대응표·경계를 통과했다. 최초 관측기 설정 명령은 PowerShell 매개변수 표기 오류로 실패했고 경로 인자를 고쳐 다시 빌드했다.

실제 참가자 생성 장치를 Fort Client에 연결하는 초안은 Pop의 `metaRefresh` 미연결을 확인해 보류했다. Client 실제 화면 좌표·dirty·Gump 장치와 메타 그림 Draw 및 자연 메타 수신은 EL-9-20·22·26에 남는다. 초안은 `extracted/e2627-draft/`에 있으며 제품 성공 경로가 아니다.
