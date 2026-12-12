# Windows ZIP 배포본 1-1 자연 승리와 저장 (E2134)

현재 소스로 Windows x64 배포 스크립트를 실행해 `extracted/e2134-win-x64.zip`을 만들고 별도 폴더 `extracted/e2134-win-x64-unpacked`에 압축을 풀었다. 필수 실행 자료·원본 아이콘·외장 글꼴·FSR 고지도 배포 검증을 통과했다. 압축 해제본의 실제 `Netstorm.exe`와 새 격리 사용자 데이터로 1-1을 실행했다.

검사 전용 아군 AI 생성 전후 SP 3000·이름·동맹·기술을 보존했고 기본 난이도를 유지했다. 43,300프레임, 게임 시각 1080.75초에 실제 승리 창의 `Leave Missions`·`Next Mission`을 관측했다. 승패·진행값을 직접 쓰지 않았으며 원래 모든 게임 프레임을 실행했다. 승리 직후 `Saves/options.cfg`의 `DoneThewarbegins=1`과 사본을 확인하고, 배포 프로세스를 정상 종료한 뒤 같은 데이터로 재시작해 값이 유지됨을 확인했다.

재실행한 배포본에서 실제 1-2를 선택해 `MasterOfWhirligigs` World와 첫 브리핑까지 진입했다. 1-2의 Play Mission은 누르지 않았다. 페이지·콘솔 오류와 외부 요청은 없었다. 결과·승리 화면·진행 파일 사본은 `extracted/e2134-package-victory`, 다음 미션 첫 안내는 `extracted/e2134-package-unlock`에 있다. 개발 실행과 다른 새 저장 데이터로 자연 승리를 다시 얻은 결과다. 짧은 시작 사전 검사도 통과했다(`extracted/e2134-package-short`).

재현에는 `NETSTORM_TEST_PACKAGE`를 압축 해제 폴더의 절대 경로로 설정한 뒤 `node elecpj/tools/smoke-ally-campaign.mjs <새 폴더> victory`를 사용한다. 실제 배포 파일을 검증하고 로컬 CDP로 격리 자식 프로세스만 제어한다. 별도 브리핑 재확인은 같은 환경 변수와 `smoke-ally-unlock.mjs <UserData> <새 폴더>`를 사용한다. 웹·Electron 빌드와 Electron lint가 통과했다.
