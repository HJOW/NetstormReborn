# E2485 Electron 한국어 섬 배치 대화상자

- 사용자 보고를 한국어 실제 Windows 배포판에서 재현했다. 새 맵 진입 시 `PlacingIslands` 한국어 섹션이 없어 `ClientEditorIslandWindow.open()`이 예외로 중단됐고 메뉴 명령도 같은 오류를 냈다. 영어 개발 빌드는 정상이라 초기 영어 검사만으로는 원인을 발견하지 못했다. 재현 로그: `extracted/e2485-island-package-korean2/report.json`.
- 공통 한국어 자산에 이미 있는 섬 배치 안내를 웹 번역 원본과 공개 자산에 반영했다. HTML 파서는 1바이트 본문을 받으므로 안내에 UTF-8 바이트를 사용하고 화면 글자 장치에서 복원해 한국어가 빈 화면이 되는 문제도 고쳤다. 매니페스트를 갱신했다.
- 실제 Windows x64 배포판에서 한국어 신규 맵 자동 창·Done 뒤 메뉴 재열기·기존 TEST01 메뉴 열기, 21개 후보와 한국어 본문을 모두 확인했다(`extracted/e2485-island-verified/report.json`, 화면 `new-auto.png`). 동일 기능의 영어 실제 배포판도 통과했다(`extracted/e2485-island-final-english/report.json`). 사용자 자료는 각 결과 폴더에 격리했고 섬 배치는 수행하지 않았다.
- Node 26/22 관련 웹 Tell·Electron 편집기 각 38/38, 양쪽 lint/build, 자산 510개 복사본·매니페스트, Electron 경계·대응표 통과. 줄바꿈 정리 뒤 Node 26/22 한국어 Tell 각 12/12와 한국어 실제 배포판을 재확인했다.
- 제품 검증용 빌드: `extracted/e2485-package-final/build-fIG4dK/Netstorm-win32-x64/Netstorm.exe`. 사용자의 기존 배포판은 덮어쓰지 않았다.
- Electron 3/3, 웹 Node26 4/4 정기 전체 회귀 차례이며 Node22 1/8이다. 사용자 요청에 따른 장애 확인 뒤에도 NSInfo 실제 HUD 결선과 나머지 원래 목표는 남는다.
