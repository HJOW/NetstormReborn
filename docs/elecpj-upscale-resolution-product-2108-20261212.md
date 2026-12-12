# Electron 고해상도 선택과 복구 (E2108)

Electron 제품 플랫폼에 E2107 표시 설정 경계와 실제 WebGL 장치를 연결했다. 지원되는 큰 해상도만 두 Options의 목록에 노출하고 선택하면 창 크기·native 설정·확대 활성화를 함께 바꾼다. 큰 크기에서는 확대 끄기를 막는다. 저장된 큰 크기로 시작할 때 장치 지원을 다시 확인하며 미지원이면 같은 화면비의 1280폭 일반 크기로 복구한다. 실행 중 GPU 출력이 실패하면 현재 그리기 뒤 일반 크기와 꺼진 설정으로 복구한다.

- 실제 Windows Electron 메인 메뉴에서 큰 해상도 12개를 마우스로 각각 선택했다. 1920·2560·3840폭의 각 화면비마다 창과 Canvas 크기, 1280×720/800/960/1024 논리 화면, 자동 확대 저장과 실제 GPU 프레임 처리가 일치했다. 1920×1080의 전체화면 전환·복귀와 저장 후 별도 프로세스 재시작도 확인했다(`extracted/e2108-resolution-all/`).
- 영어·한국어 캠페인 1-1의 게임 Options에서도 1920×1080을 선택했고 같은 World와 Session을 유지했다(`extracted/e2108-mission-resolution/`, `extracted/e2108-mission-resolution-ko/`). 브리핑을 닫는 것 외의 전투 목표나 편집기 유닛·다리 배치는 시험하지 않았다.
- 실제 Electron 문서를 다시 불러올 때 검사 스크립트로 WebGL2 부재를 주입하자 1280×720 복구, 확대 꺼짐, 일반 해상도 7개만 노출 및 큰 크기 직접 요청 차단이 확인됐다. 별도 사례에서 실제 WebGL `WEBGL_lose_context`로 실행 중 컨텍스트 손실을 모의해 같은 복구를 확인했다(`extracted/e2108-upscale-failure5/`). 이는 **같은 프로세스의 문서 재시작**과 모의 손실이며, WebGL 미지원 장치에서의 별도 프로세스 시작이나 물리적 GPU 제거는 아니다.
- Node26·22 관련 검사 각 19/19, Electron lint·운영 빌드·대응표·호스트 경계가 통과했다. 위 성공 사례의 페이지/콘솔 오류와 외부 요청은 없었다. 첫 창 전환 시험은 OS 응답 직후 아직 갱신 중인 Canvas를 읽어 다음 메뉴 클릭에 실패했고, 배치 안정 대기를 추가해 재시험했다(`extracted/e2108-resolution-window/`). GPU 비활성 명령줄 두 가지가 이 호스트에서 WebGL2를 끄지 못했고, 별도 시험 부트스트랩도 실행 대기 제한에 걸려 이후 문서 주입 방식으로 검증했다(`extracted/e2108-upscale-failure/`~`failure3/`).

실제 다중 모니터·다른 DPI와 WebGL 미지원 장치의 별도 프로세스 시작은 남는다. 독자 확대 방식이 AMD FSR 1.0에 준하는 시각 품질인지와 연속 프레임 성능도 아직 확인하지 않았다. [실제 해상도 도구](../elecpj/tools/smoke-upscale-resolution.mjs) · [실패 모의 도구](../elecpj/tools/smoke-upscale-failure.mjs)
