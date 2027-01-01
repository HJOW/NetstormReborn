# E3088 — elecpj 편집기에서 단독 편집과 LAN 나누기(2027-01-01, WB-CMAP-1)

작업 PC HJOW-Athlon. [23차 webpj용 커스텀 맵](webpj-custom-map-contract-20270101.md)의 첫 단계다. 편집 모듈을 웹과 함께 쓸 수 있게 elecpj 안에서 나누기만 했다. 웹으로 옮기지 않았고 `webpj/www`는 바꾸지 않았다. 화면과 동작의 변화는 없다.

## 결과

맵 편집에 필요한 모듈 103개가 이제 LAN 모듈을 하나도 import하지 않는다. 전에는 편집 상태 모듈 하나가 LAN 모듈 117개를 끌고 왔다.

| 파일(`elecpj/src`) | 맡은 일 |
| --- | --- |
| `editor/solo-editor-state.js`(새 파일) | 맵 열기, 편집, 저장, 시나리오, Test Battle, 메인 메뉴 복귀 |
| `editor/netstorm-editor-state.js` | 위 클래스를 확장해 일반 요새(State6)·LAN 전투·재접속·메타를 더한다 |
| `platform/solo-editor-runtime.js`(새 파일) | 편집의 명령·입력·메뉴·반납을 게임의 확장 이름에 연결한다 |
| `platform/editor-runtime.js` | 맵 목록, LAN·메타, 녹화, 사용자 캠페인을 위 연결에 끼운다 |

- **순서를 지키는 방법.** LAN 코드가 있던 자리마다 이름 있는 갈고리를 두었다. 단독 편집에서는 아무 일도 하지 않는다. 상태 쪽 갈고리는 맡았을 때 `{ result }`를 준다. 결과가 `undefined`인 경우와 맡지 않은 경우를 구별하기 위해서다.
- **LAN 형식 검사.** `client-packet-sources.js`는 LAN 전송 형식을 직접 import하지 않는다. 그 형식을 정의한 모듈이 적재될 때 스스로 등록한다.
- **네이티브 수신기.** `native-fort-state.js`는 호출자가 준 `devices.installNativePacketReceivers`를 쓴다. 구현은 `network/native-fort-packet-receivers.js`다. 웹은 네이티브 전송 장치를 켜지 않아 필요 없다.
- **옮긴 것.** 복구 실패 안내는 `network/recovery-failure-tell.js`로, LAN과 무관한 반납 검사는 `editor/client-disposal-guard.js`로 옮겼다.

## 확인

- 나누기 전후의 소스를 줄 단위로 대조했다. 확장 이름 37개와 메서드 66개가 모두 있고, 그대로 옮겨지지 않은 줄은 모두 갈고리 자리다.
- 새 시험 `tests/solo-editor.test.mjs` 5건. 단독 편집 모듈이 LAN이나 호스트 전용 모듈에 닿으면 그 길을 보여 주며 실패한다(일부러 넣어 확인). LAN 부품 없이 맵 열기·편집·다른 이름으로 저장·메뉴 복귀·Test Battle 시작도 된다.
- **elecpj 전체 회귀 4,195/4,195, 실패·취소·제외 0(506초).** 첫 실행의 lint와 번들 빌드는 새 시험 파일의 쓰지 않는 import 한 줄 때문에 실패했다. 그 줄을 지운 뒤 lint, 빌드, 그 시험, 번들을 읽는 시험 30건이 통과했다. 제품 소스는 회귀 뒤 바뀌지 않았다.
- 실제 창: `smoke-editor-menus`, `smoke-map-list`, `smoke-nsmap` 29/29, `smoke-multiplayer-lobby`, `smoke-multiplayer-cancel`, `smoke-lan-battle-start`(전투 시작, 서버 인수, 재접속, 이탈 뒤 이어하기) 통과.

## 확인하지 않은 것

- **메타 전투의 시작.** `smoke-meta-start`는 방장의 Start 단추 자리에서 실패한다. 나누기 전 코드도 같은 값으로 실패한다. 같은 PC의 앱 둘로는 시작할 수 없다는 기존 판정대로다([E2969](../LEFT_JOBS.webpj.md)). 두 컴퓨터 확인은 하지 않았다.
- 배포본. `dist/`의 E3087에는 이 변경이 없다. 사용자가 볼 차이가 없어 새로 만들지 않았다.
- webpj 회귀. 웹 소스를 바꾸지 않아 돌리지 않았다.

## 다음(WB-CMAP-2)

[E3089](webpj-shared-editor-3089-20270101.md)에서 끝났다. 위 표의 새 파일 두 개는 지금 `webpj/www/editor`에 있다. 아래는 그 전에 적은 내용이다.

옮길 모듈은 새 시험의 `SOLO_ENTRIES`에서 닿는 것 전부다. 맵 목록 창의 부품(`map-list-dialog.js`·`map-list-model.js`)과 `host-display-shadow.js`도 여기에 들어 있다. 웹에 필요 없는 것을 함께 옮길지, 주입으로 뺄지 그때 정한다.
