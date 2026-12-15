# Electron 정기 전체 재회귀 (E2445, 2026-12-16)

E2444의 포트 충돌 실패 뒤 고정 소스 `ebe2ebb13`에서 Node 26.13.0의 `npm --prefix elecpj test`를 `extracted/e2445-electron-user-data`로 격리해 처음부터 다시 실행했다. pretest host 빌드를 포함하며 소스 변경·다른 빌드·전체 회귀·실제 창 실행은 겹치지 않았다. 종료 직후 Git 상태는 깨끗했다.

**3,665/3,665 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 소요 1,486,340.3928ms다. 로그와 종료 코드는 Git 제외 `extracted/e2445-electron-full.log`·`extracted/e2445-electron-exit.txt`다. E2444에서 실패한 같은 포트 재할당 검사도 통과했다. 이전 실패의 포트 번호가 없어 원인은 여전히 확인되지 않았고 EL-9-54로 남긴다.

자동 회귀이며 실제 NSInfo HUD 일치를 뜻하지 않는다. 회귀 전용 단위는 다른 주기에 포함하지 않으므로 Electron은 0/3으로 재시작하고 웹 Node26 0/4·Node22 1/8을 유지한다. 다음은 EL-9-46 실제 장치·HUD 결선이다.
