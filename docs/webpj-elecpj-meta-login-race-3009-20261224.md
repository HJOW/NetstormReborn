# E3009 — elecpj 메타→전투 초기 Login 경합 수정(CPP1563, EL-CP1563-1) (2026-12-24)

작업 PC HJOW-Athlon. elecpj 전용 소스만 바꿨다(webpj 배포물 영향 없음). DN 2.443과 같은 값이다.

- `native-login-packet-receivers.js`: 27h를 따로 등록해 서버(`game.server().value`)가 아니면 Session·Login 조회 전에 보낸 연결만 닫는다(`disconnectNative`). `pauseNativeMetaLoginFrame({...})`: 배정 상대의 완성 27h(또는 평탄한 집합)만 참.
- `local-tcp-transport.js`: `setReceiveBarrier(판정, 1..5000ms)`. 참이면 frame을 `TcpWireBuffer.restore`로 같은 입력에 되돌리고(observer·기록·consumed 없음) 최초 대기 때 정한 기한(`performance.now`)까지 기다린다.
- `meta-connection-runtime.js`: 메타 TCP에 장벽 설치. 모드 관문(서버·Player·메타·전투)을 CS 조회보다 먼저 본다.

## 검증

- `tests/meta-login-barrier.test.mjs` 3건, 로그인·TCP·wire·메타 런타임·전투 시작·LAN 관련 460건 통과, `npm run build`(eslint) 통과.
- `smoke-meta-start.mjs`(두 elecpj 앱 메타 링 Start)는 Host Start 단추가 안 보여 실패했지만, 장벽과 27h 접두를 모두 임시로 끈 빌드에서도 같았다(원래대로 되돌림). 같은 PC 두 앱의 링 Start는 원리상 불가로 이미 판정돼 두 PC 항목에 있다(`c5df40d9d`). 실제 시작 교차는 두 PC 확인으로 남는다.
