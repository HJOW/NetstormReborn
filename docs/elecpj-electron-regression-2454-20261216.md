# Electron 정기 전체 회귀 (E2454, 2026-12-16)

E2450·E2452·E2453 뒤 고정 소스 `ddf927ad5`에서 Node 26.13.0의 `npm --prefix elecpj test`를 `extracted/e2454-electron-user-data`로 격리해 실행했다. pretest host 빌드를 포함하며 소스 변경·다른 빌드·전체 회귀·실제 창 실행은 겹치지 않았다. 종료 직후 Git 상태는 깨끗했다.

**3,672/3,672 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 소요 1,376,016.872ms다. 로그와 종료 코드는 Git 제외 `extracted/e2454-electron-full.log`·`extracted/e2454-electron-exit.txt`다. E2444에서 실패한 같은 포트 재할당 검사도 통과했으나 이전 충돌 원인은 EL-9-54에 남는다.

자동 회귀이며 실제 NSInfo HUD 일치를 뜻하지 않는다. 회귀 전용 단위는 다른 주기에 포함하지 않으므로 Electron은 0/3으로 재시작하고 웹 Node26 2/4·Node22 7/8을 유지한다. 다음은 NSInfo 실제 메타 송신 장치다.
