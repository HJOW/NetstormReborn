# FSR 배포판 시작 크기 복원 (E2125)

FSR 제품 번들을 포함한 Windows x64 배포판에서 저장된 1920×1080 설정을 처음 실행했을 때, 저장값과 FSR 선택은 복원됐지만 실제 Canvas가 1779×1001이었다. 창 생성 시 운영체제가 콘텐츠를 작업 영역에 맞게 줄였기 때문이다. 첫 검사와 진단 재시험은 `extracted/e2125-fsr-package`, `e2125-fsr-package2`에 남겼다.

메인 창을 표시한 뒤 창 모드라면 저장된 콘텐츠 크기를 다시 적용하도록 수정했다. 전체화면이면 크기 변경을 건너뛰고 적용 오류는 로그에 남긴다. 새 Windows x64 배포판 `extracted/e2125-packages-fixed/build-YSLzf3/Netstorm-win32-x64`에서 FSR 고지 바이트와 필수 자료가 검증됐고, 격리된 저장 설정으로 실제 실행해 1920×1080 출력·1280×720 논리 화면·FSR 프레임 처리, 캠페인 1-1 진입 및 정상 종료를 확인했다(`extracted/e2125-fsr-package3`). 페이지 오류와 외부 요청은 없었다.

시작 크기·전체화면 예외·오류 보고 및 고해상도 복구 집중 검사는 Node 26·22 각각 5/5 통과했다. 실제 영어 전체화면의 확인·시간 초과·재시작과 미션 화면 전환도 통과했고(`extracted/e2125-fullscreen-regression2`), WebGL 부재 문서 재시작과 컨텍스트 손실 복구도 통과했다(`extracted/e2125-startup-failure`). 전체화면 첫 검사는 추가된 Multiplayer를 누락한 오래된 7개 메뉴 기대값 때문에 실패했고 8개로 바로잡았다(`extracted/e2125-fullscreen-regression`). Electron lint·대응표·웹 경계 검사도 통과했다. 별도 프로세스에서 WebGL이 처음부터 미지원인 장치, 다른 DPI·다중 모니터 검증은 아직 남는다.
