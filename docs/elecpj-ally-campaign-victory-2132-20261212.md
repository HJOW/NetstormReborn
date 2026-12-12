# Electron 개발 실행의 1-1 자연 승리와 저장 (E2132)

E2131의 검사 전용 아군 AI를 이용해 격리된 Electron 개발 실행에서 캠페인 1-1을 자연 진행했다. 시작 SP 3000·이름·동맹·187개 기술 판정은 AI 생성 전후 같았고 기본 난이도도 유지했다. 플레이와 승패·완료값을 직접 변경하지 않았다. 고정 시각의 모든 게임 프레임은 실행하고 마지막 Canvas 출력만 관찰 중 미뤘다.

43,300프레임, 게임 시각 1080.75초에 실제 완료 창의 `Leave Missions`와 `Next Mission`을 관측했다. `Saves/options.cfg`에서 실제 진행값 `DoneThewarbegins=1`을 읽어 승리 직후 파일 사본을 보존했다. 같은 격리 사용자 데이터로 별도 프로세스를 재시작했을 때 완료값이 유지됐고, Campaign → Struggle For Freedom에서 1-2를 실제 선택해 `MasterOfWhirligigs` World와 첫 브리핑을 확인했다. 1-2의 Play Mission은 누르지 않았다. 게임 오류와 외부 요청은 없었다.

자연 승리와 저장·재시작 기록은 `extracted/e2132-ally-victory`의 `report.json`, `victory-options.cfg`, `terminal.png`, `unlocked.png`에 있다. 실제 1-2 브리핑의 별도 재실행 기록은 `extracted/e2132-ally-unlock`이다. 재현 명령은 `node elecpj/tools/smoke-ally-campaign.mjs <새 폴더> victory`, 저장된 같은 격리 데이터의 1-2 첫 안내 재확인은 `node elecpj/tools/smoke-ally-unlock.mjs <UserData> <새 폴더>`다. Electron lint가 통과했다.

이는 개발 실행의 자연 승리와 파일 복원이다. Windows x64 ZIP 압축 해제본에서 같은 자연 승리·저장·재시작을 확인하는 EL-SPV-1b는 남는다.
