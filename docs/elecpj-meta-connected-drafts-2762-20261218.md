# E2762 메타 연결 상태 초안 적용 (EL-9-56)

2026-12-17 중지 때 회귀 대기 중 만든 초안(`extracted/e2666-*`·`e2667-*`·`e2669-*`·`e2670-*`·`e2671-*`)을 현재 소스와 대조해 적용했다. 각 적용 스크립트의 기준 문자열이 현재 소스에 정확히 한 번 있었다.

| 초안 | 적용 내용 | 제품 연결 |
| --- | --- | --- |
| e2666 master 통지 | `client-meta-master-notify.js`: 현재 CS에 master 플래그를 쓰고 같은 연결표의 1fh 송신 | `MetaConnectionRuntime.notifyMetaMaster` |
| e2667 7ch 로그인 | `client-meta-game-login.js`: 방장·자기 참가자를 TCP9로 송신 | `MetaConnectionRuntime.sendMetaGameLogin` |
| e2669 peer BYTE 주소 | `local-tcp-transport.js`에 44BYTE 주소 경계의 peer 연결 | TCP 전송 |
| e2670 State28~33 실행기 | `runConnectedState`가 현재 Client·NSInfo·연결표와 UI를 `runNativeMetaConnectedStateAsync`에 결합 | 아래 상태 경로 |
| e2671 상태 경로 | `NetstormNetworkState`가 28~33을 `runConnectedState`로 분배 | 자연 Client 상태 분배기 |

e2649의 State28~33 초안은 E2668이 같은 대상 파일을 이미 적용해 쓰지 않았다. e2671은 별도 적용 스크립트가 없고 e2670 스크립트가 같은 라우팅과 시험을 포함해 함께 반영됐다.

## 시험 기대 변경

`netstorm-network-client.test.mjs`의 두 로그인 시험은 28 경계에서 "실제 부모 미연결: parentState" 오류를 기대했다. 이제 28이 실제 본문에 연결돼 State19가 준비하는 CS가 없는 시험 장면은 첫 CS 조회(`현재 CS의 실제 할당 물리 미등록`)에서 멈춘다. 경계를 새 오류로 바꿨다. 실제 흐름의 State19→28 연속 확인은 EL-9-55·57 범위다.

## 검증

- 새 시험(master 통지·7ch 로그인과 실제 TCP9·peer 주소·28~33 실행기/상태 경로)과 `netstorm-network-client`·`meta-connection-runtime`·`local-tcp`·`native-meta-connected` 관련 시험 Node 26 113/113(기대 변경 2건 포함), Node 22 새 시험과 network-client 46/46.
- Electron lint·renderer/host 빌드·`port-map`·`boundaries` 통과. 실제 창은 실행하지 않았다(자연 메타 진입 전).
