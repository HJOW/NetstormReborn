# Electron 정기 전체 회귀 (E2431, 2026-12-16)

EL-9-43(E2426)·EL-9-44(E2428)·EL-9-45(E2430)의 세 구현 단위 뒤 Electron 정기 전체 회귀를 마쳤다. 소스는 E2430 `45e3907b1`로 고정하고 `NETSTORM_USER_DATA=extracted/e2431-electron-user-data`에서 `npm --prefix elecpj test`를 순차 실행했다. pretest의 host build와 전체 검사가 종료 코드0으로 끝났다.

Node 26.13.0에서 **3,656/3,656 통과**, 실패·취소·skip·todo0, 소요 `1,448,919.6743ms`였다. 로그는 Git 제외 `extracted/e2431-electron-full.log`, 종료 코드는 `extracted/e2431-electron-exit.txt`다. 회귀 중 소스·번들·대응표를 수정하지 않았고 다른 빌드·전체 회귀·실제 창 실행을 겹치지 않았다. 종료 직후 Git 상태도 깨끗했다.

최신 NSInfo 조립은 실제 공장의 생성·정리까지 검증했으며 입력·출력·TYPE·번역·메타 배치는 대역이다([E2430](elecpj-ns-info-create-2430-20261216.md)). 이번 전체 회귀를 실제 HUD·LAN 화면 일치로 확대하지 않는다. 다음 구현은 EL-9-46 실제 장치·HUD 결선이며 E2396 진행창 재대조는 EL-9-51이다.

회귀만 수행한 E2431은 다른 주기의 비회귀 작업 수에 포함하지 않는다. Electron은 **0/3**으로 재시작하며 웹 Node26 **1/4**(E2430), Node22 **2/8**(E2428·E2430)을 유지한다. ID 대응표의 EL-9-43·44에 남아 있던 미완료 표기도 기존 완료 근거 E2426·E2428에 맞게 정정했다.
