# Electron 정기 전체 회귀 (E2438, 2026-12-16)

사용자 재개 지시에 따라 중단된 E2436을 새 격리 사용자 자료 경로 `extracted/e2438-electron-user-data`에서 처음부터 다시 실행했다. 고정 소스는 `b318a6326`, 명령은 `npm --prefix elecpj test`이며 pretest의 host 빌드를 포함한다. 회귀 중 제품 소스 수정, 다른 빌드·전체 회귀·실제 창 실행은 겹치지 않았고 종료 직후 Git 상태는 깨끗했다.

Node 26.13.0에서 **3,660/3,660 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 소요 시간 1,502,721.2615ms다. 로그는 Git 제외 `extracted/e2438-electron-full.log`, 종료 코드는 `extracted/e2438-electron-exit.txt`다. E2436의 중단 기록은 성공으로 세지 않는다.

이 결과는 자동 회귀이며 실제 NSInfo HUD·LAN 화면의 일치를 뜻하지 않는다. 다음 구현은 EL-9-46이다. 회귀 전용 작업은 다른 주기에서 제외하므로 Electron은 0/3으로 재시작하고 웹 Node26 1/4·Node22 6/8을 유지한다.
