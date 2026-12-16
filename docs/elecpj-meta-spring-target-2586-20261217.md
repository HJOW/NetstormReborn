# E2586 메타 spring 초기화와 목표

메타 카메라·섬 Rig가 공유할 `NativeSpring3d`의 92바이트 초기화와 목표 설정을 이식했다. 현재 시각과 빠른 높이 옵션을 호출할 때 빌리고, 두 완료 비트·선택 축·높이 속도 방향과 미작성 패딩을 보존한다. 시간 경과에 따른 Advance와 실제 Rig 호출은 아직 연결하지 않았다.

`elecpj/tools/meta-spring-probe`가 실제 cpppj 정적 라이브러리에서 초기화·선택 없음·수평·높이·빠른 높이·고정 플래그 여섯 사례의 92바이트 전체를 관측했고 JS가 일치했다. 원본 PE 관측이 아니며 모든 float 경계를 망라하지 않는다. `elecpj/tests/fixtures/meta-spring-target-cpp-20261217.tsv`는 1,146바이트, SHA-256 `5773df5d76f37f6551f344687308d9e5e0544ccc7d2bfb1d0fc8b30292eb3c45`다.

Node26·22 관련 각 3/3과 Electron lint·빌드·대응표·경계·diff 검사 통과. 대응표는 partial이며 Advance의 1/30초 경계와 실제 Rig 연결은 EL-9-19·20에 남는다. 게임 창은 실행하지 않았으며 기준은 E2585 `f91ec9dd6`다. 정기 차수는 Electron 1/3, 웹 Node26 4/4, Node22 1/8이므로 다음은 웹 Node26 전체 회귀다.
