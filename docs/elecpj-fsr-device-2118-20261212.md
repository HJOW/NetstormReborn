# 독립 Electron FSR 출력 장치 (E2118)

`elecpj/src/platform/fsr-upscaler.js`는 Electron 전용 생성 헤더를 이용해 실제 Canvas 입력을 AMD FSR 1.0 EASU와 RCAS 두 WebGL2 패스로 출력한다. RCAS 선명도는 C++ 출력기와 같은 0.2다. 장치는 텍스처와 프레임 버퍼를 재사용하고 출력 크기 변경, GPU 크기 한도 확인, WebGL 오류와 반납을 처리한다. 원본 헤더의 저작권과 라이선스는 생성 문자열에 그대로 남는다.

Node 26과 22의 헤드리스 Chromium 집중 검사에서 네 합성 Canvas를 8×6에서 48×36으로 확대해 C++ 기준 전 픽셀을 비교했고, 크기 변경·잘못된 입력·중복 반납도 확인했다. 각 2/2 통과했으며 Electron lint도 통과했다. 실제 Electron의 격리 렌더러에서도 같은 네 장의 평균·최대 오차가 E2115와 같았고 오류와 외부 요청이 없었다(`extracted/e2118-fsr-device-electron2`). 최초 직접 모듈 로드는 앱 보안 프로토콜에서 차단됐으며(`extracted/e2118-fsr-device-electron`), 재시험은 로컬 루프백 시험 서버와 sandbox·context isolation을 켠 별도 렌더러를 이용했다. 게임의 저장 데이터는 격리했다.

이 장치는 아직 사용자 화면에 연결되지 않았다. 향후 제품 연결 시 사용자 옵션과 기존 실패 복구·고해상도 동작, 실제 게임 장면의 품질·성능, 배포 시 라이선스 고지를 함께 확인해야 한다.
