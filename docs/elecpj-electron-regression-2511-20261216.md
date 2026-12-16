# E2511 Electron 전체 회귀

- 기준 소스 `8f2a2702a2d43647e68216d3fc82314232d410d8`, Node.js 26.13.0. 사용자 데이터는 `extracted/e2511-electron-user-data`로 격리했다. 검사 중 webpj·elecpj 소스와 번들은 변경하지 않았다.
- `node --test 'tests/*.test.mjs'`: 3,713/3,713 통과, 실패·취소·skip·todo 0, 종료 코드 0, 1,469,380.3471ms. 전체 로그는 `extracted/e2511-electron-full.log`, 종료 코드는 `extracted/e2511-electron-exit.txt`에 있다.
- E2510에서 중단된 Electron 전체 회귀를 새 격리 경로에서 처음부터 완료했다. E2303 세 참가자 재생도 통과했다. 이 회귀는 실제 창 시험이나 미완료 NSInfo HUD 결선의 완료를 뜻하지 않는다.
- 회귀 전용 단위는 다른 주기에 포함하지 않는다. E2510을 반영한 현행 차수는 Electron 0/3, 웹 Node26 2/4, Node22 7/8이다. 다음은 EL-9-46 실제 HUD 결선이다.
