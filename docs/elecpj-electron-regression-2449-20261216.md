# Electron 정기 전체 회귀 (E2449, 2026-12-16)

E2446~E2448 뒤 고정 소스 `750d45791`에서 Node 26.13.0의 `npm --prefix elecpj test`를 `extracted/e2449-electron-user-data`로 격리해 실행했다. pretest host 빌드를 포함하며 소스 변경·다른 빌드·전체 회귀·실제 창 실행은 겹치지 않았다. 종료 직후 Git 상태는 깨끗했다.

**3,668/3,668 통과**, 실패·취소·skip·todo 0, 종료 코드 0, 소요 1,369,061.3203ms다. 로그와 종료 코드는 Git 제외 `extracted/e2449-electron-full.log`·`extracted/e2449-electron-exit.txt`다. E2444에서 실패한 같은 포트 재할당 검사도 통과했으나 이전 충돌 원인은 EL-9-54에 남는다.

회귀 중 E2448의 글꼴 측정기가 메뉴 생성 때 곧바로 측정 API를 요구한다는 점을 정적으로 확인했다. 기존 초기화 계약을 유지하도록 측정 호출 시 지연 생성하는 후속 작업이 필요하다. 회귀 전용 단위는 다른 주기에 포함하지 않으며 Electron 0/3·웹 Node26 3/4·Node22 4/8이다.
