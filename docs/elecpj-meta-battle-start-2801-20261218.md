# elecpj 메타 전투 시작 수신과 State7 인계 (E2801, 2026-12-18)

## 구현

- `client-state-battle-start.js`: cpppj `InstallClientStateBattleStartReceivers`의 1ah(방장)·1bh(참가자) 수신기를 메타 연결과 전투 전송 분배표에 등록한다. 1ah는 Zone을 소유 복제해 next7을 예약하고 연결 10·11을 끊으며, 1bh는 주소·포트와 current7을 쓰고 즉시 실행한다.
- `netstorm-network-client.js`: `dispatchNativeBattleStart`(1ah는 같은 next7/Zone token이 남은 다음 Poll까지 Source 보관, 1bh는 즉시 실행)와 진행 중 State 부모를 수신 FIFO의 `pendingState`로 공개한다.
- `netstorm-editor-state.js`: `startNativeBattle`(대기실 요청/경로/MOD 없음, `nativeState`)과, State7 앞단이 메타 World를 정리하는 분기(EL-9-21). 1bh는 원문처럼 수신 callback 안에서 정리하므로 연결 유휴 관문을 두지 않는다.
- `netstorm-general-battle-start.js`: current7 직접 실행은 Run, 예약은 Poll하며 Source의 전송/메타를 전투 전송에 넘긴다.
- 공유 웹 소스: `campaign-client-services.js`에 `runCampaignCurrentStartingAsync` 추가(웹은 부르지 않는다).

## 검사와 한계

- 수신기 단위 3건, 1ah 예약 → State7/8 host 전투 준비 종단 1건(실제 TCP, 같은 PC), 제품 인계 관문 갱신. `netstorm-general-battle-start` 22/22, `product-test-battle-input` 9/9.
- 전투·네트워크 관련 226파일 묶음은 48분간 끝나지 않아 중단했다. 느린 것이 아니라 멈춘 것이었다: 묶음 실행 중(22:07) 추가한 종단 시험의 첫 판이 마지막 정리에서 실패해 소켓을 남겼고, `node --test`가 그 프로세스를 끝없이 기다렸다. 앞 파일(`netstorm-editor-state`, 81초) 뒤에 버퍼돼 통과 결과도 화면에 나오지 않았다. 시험을 고친 뒤 결과가 없던 32파일을 파일별 시간 제한으로 다시 돌려 226파일 모두 통과를 확인했다(제품 결함은 아니다).
- 실제 메타 World에서 시작한 인계, 참가자(1bh)의 방장 접속과 전투 진입, 개발/배포 두 앱 관측은 서로 다른 두 PC가 필요해 남는다(EL-9-65).
- cpppj는 인계 뒤 편집기의 메타 소유 참조를 놓는다. Electron 네트워크 Client는 같은 Meta Runtime을 계속 보유하며, 전투 뒤 메타 복귀에서의 수명은 확인하지 않았다(EL-9-46에서 함께 확인).
