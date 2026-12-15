# 주변음의 장기 Client 상태 연결 — WB E2403

앱의 주변음 프레임이 기한은 실제 Client 상태에 쓰면서 종류와 강제 값은 별도 임시 객체에 보관해 실제 관측 상태와 어긋났다. 원본처럼 같은 `ClientLocalStateGlobals.ambientSound()`에서 세 값을 모두 읽고 쓴다. 기존 LAN 기한 검사도 제거된 임시 객체 대신 이 실제 소유자를 읽는다.

강제된 고래 소리·공유 기한, 독립 원본 관측 및 관련 검사 Node26·22 각 34/34, 양쪽 lint/build, 웹 대응표·분리·번들 일치 12/12와 Electron 대응표·경계가 통과했다. E2251 실제 기록 입력의 프레임·주변음 기한 재생은 1/1 통과했다(85,450.3941ms, `extracted/e2403-replay-e2251.log`). 해당 검사는 별도로 보고된 SP 풀 차이까지 전체 동등하다고 뜻하지 않는다.

격리된 실제 Electron 시작·메뉴 검사와 Chromium 최초 실행 검사가 통과했다. 웹 첫 실행 검사는 기존 기대값에서 이미 제공되는 길게 누르기 설정 두 개가 빠져 먼저 실패했고 기대값 교정 후 통과했다(`extracted/e2403-web-first-run.log`, `extracted/e2403-web-first-run-retry.log`). Electron 결과는 `extracted/e2403-shell/`이다.

E2396의 별도 진단에서만 기록기 token 1과 아직 제품에 반영하지 않은 시간 감시 초안을 가정하면 host begin의 주변음 종류 차이가 사라지고 진행 창 serial 차이 868/312만 남았다(`extracted/e2403-lan-recorder-diagnostic.log`). 기록기는 구현되지 않았고 실제 전체 LAN 재생 일치와 시간 감시 연결은 미완료다.
