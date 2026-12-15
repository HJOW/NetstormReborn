# Electron 전체 회귀 중단 인계 (E2436, 2026-12-16)

사용자의 일시 중지 요청에 따라 실행 중인 정기 전체 회귀를 Ctrl+C로 중단했다. 고정 소스는 E2435 `4188b115c`, `NETSTORM_USER_DATA=extracted/e2436-electron-user-data`, 명령은 `npm --prefix elecpj test`다. 실행 세션은 종료 코드 1로 끝났고 관련 `node --test` 프로세스가 남지 않았음을 확인했다. 로그 `extracted/e2436-electron-full.log`에는 검사 통과 표식 902건·실패 표식 0건이 있었으나 최종 결과가 없으므로 전체 회귀는 실패 또는 통과로 판정하지 않는다. 로그의 Runtime 전역 차이 진단도 최종 테스트 판정이 없어 기존 문제의 해결이나 새 실패로 단정하지 않는다.

재개하면 다른 빌드·실제 창·전체 회귀와 겹치지 않게 새 격리 사용자 자료 경로에서 Electron 정기 전체를 처음부터 다시 실행한다. 최신 성공은 E2431 3,656건이고 현재 정기 차례는 Electron 3/3, Node26 E2435 뒤 0/4, Node22 E2427 뒤 5/8이다. Electron 전체 성공을 기록한 뒤 EL-9-46 실제 NSInfo 장치·HUD 결선과 EL-9-50·51을 잇는다. E2433은 선택 공장 전달만, E2434는 PlayerInfo 독립 본문만 완료해 실제 UI·CS·LAN 연결은 남았다.

중단 뒤 Git 상태에서 cpppj의 `ProductVersion.rc`, `ClientMain.cpp`, `ClientTitleBitmaps.cpp`, `EditorMapCatalogFiles.cpp`, `Screen.cpp`, `Screen.h` 변경과 `Loading-147.bmp` 미추적 파일이 새로 나타났다. 별도 작업일 수 있어 확인·수정·스테이징하지 않았다. 재개 시에도 다른 작업의 변경을 보존하고 소스 고정 여부를 확인한다.
