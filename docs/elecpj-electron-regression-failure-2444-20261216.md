# Electron 정기 전체 회귀 실패 (E2444, 2026-12-16)

고정 소스 `f9e3e01ca`에서 Node 26.13.0의 `npm --prefix elecpj test`를 `extracted/e2444-electron-user-data`로 격리해 실행했다. 3,664/3,665 통과, 실패 1·취소/skip/todo 0, 종료 코드 1, 1,479,942.8033ms다. 로그는 Git 제외 `extracted/e2444-electron-full.log`다. 소스 변경·다른 빌드·전체 회귀·실제 창 실행은 겹치지 않았고 종료 직후 Git 상태는 깨끗했다.

`lan-battle-lobby.test.mjs`의 OS listen 준비 취소 후 같은 포트를 새 owner가 여는 검사에서 Winsock 10048이 발생했다. 같은 검사를 별도 프로세스로 순차 60회 재실행했을 때는 60/60 통과했다. 전체 회귀 로그에 포트 번호가 없어 타 프로세스의 점유와 기존 listener 반납 지연을 구별할 수 없다. 해당 재할당 실패에만 포트 번호를 출력하도록 검사를 보완했으며 실패를 무시하거나 재시도하지 않는다. 보완 뒤 대기실 전체 집중 25/25와 Electron lint가 통과했다. 제품 코드 변경은 없다.

E2444는 정기 성공으로 세지 않는다. Electron 3/3을 유지하고 새 격리 경로에서 전체를 다시 실행한다. Node26 0/4·Node22 1/8은 유지한다. 실제 HUD 결선은 EL-9-46에 남는다.
