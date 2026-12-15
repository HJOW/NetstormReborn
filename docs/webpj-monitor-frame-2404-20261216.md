# 시간 감시 프레임과 채팅 연결 — WB E2404

원본처럼 주변음과 Wind 뒤에 같은 Client의 시간 감시를 실행한다. 비활성 상태에서도 첫 guard를 초기화하며, 활성 상태는 실제 벽시각·현재 이름·설정 서식과 장기 Chat manager의 임시 front 및 일반 제출을 사용한다. World가 없을 때의 이름은 별도 메뉴 사본이며 실제 World 반납 직전에 현재 이름을 복사한다. 로컬 fallback은 원본과 같은 20바이트 IPv4 zero 주소를 준비한다. 정상 제출은 front를 복원하고 실패는 원래 예외와 임시 상태를 보존한다.

웹 Node26·22 관련 각 48/48, Electron World 교체·편집 초기화 관련 각 8/8, 양쪽 lint/build, 웹 대응표·분리·번들 일치 12/12와 Electron 대응표·경계가 통과했다. 실제 Chromium 및 격리 Electron에서 고정 시각으로 180초 전후를 진행해 기한 전 송신 없음, 기한 도달 후 일반 Chat 경로와 서식 복원을 확인했다. Electron은 종료0·오류0이다. 로그는 `extracted/e2404-web-monitor.log`, `extracted/e2404-monitor-electron.log`, 보고서는 `extracted/e2404-monitor-electron-output/report.json`이다. 웹 최초 실행과 Electron 셸 검사도 통과했다.

E2396 자료에서 기록기 token 1을 진단으로만 가정한 별도 사본은 host begin의 감시 initialized와 주변음·청크가 일치한 뒤 진행 창 serial 868/312 차이로 멈췄다(`extracted/e2403-lan-recorder-diagnostic.log`). 진단 가정은 실제 기록기 구현이 아니다. 기록기와 serial의 생성 수명, 다른 참가자·시점의 실제 전체 재생 및 EL-9-03은 미완료다.
