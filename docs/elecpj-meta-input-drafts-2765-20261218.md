# E2765 메타 항해·설명·입력 초안 적용 (EL-9-61·62·63)

2026-12-17 중지 때의 남은 메타 초안 15개를 번호 순서로 적용했다. 적용 스크립트의 기준 문자열은 현재 소스에 모두 정확히 한 번 있었다. e2702의 보조 수정 스크립트(position-fix·fix-storage·pre-projection·screen-position)는 초안 파일에 이미 반영된 상태였다.

| 항목 | 초안 | 적용 내용 |
| --- | --- | --- |
| EL-9-62 항해·오류 | e2700 항해 실패·e2701 객체 안내(공유 웹 소스)·e2702 Client 항해 오류·e2722 빈 공간 항해 메뉴 | `native-meta-sail-error.js`·`client-meta-sail-error.js`·`client-meta-sail-menu.js`, `client-production-hint.js`의 객체 안내(E2660·E2661은 E2764에서 적용) |
| EL-9-61 전투 설명 | e2703 71h 본문·e2704 Client 표시·e2705 송신·e2706 두 전송표/TCP11·e2710 CS 주소 | `native-meta-battle-description.js`·`client-meta-battle-description.js`·`native-meta-description-send.js`·`client-meta-description-address.js` |
| EL-9-63 입력 | e2712 객체 입력·e2713 존 입력·CRT 서식·e2716 Client 객체 입력·e2723 포인터 분배·e2724 공유 입력기 결선(공유 웹 소스)·e2725 명령 장치 | `native-meta-object-input.js`·`native-meta-zone-input.js`·`native-meta-crt-format.js`·`client-meta-object-input.js`·`client-meta-pointer.js`·`client-meta-command.js`, `campaign-user-input.js`의 `bindMetaPointer`, 장면 준비/반납과 결선 |

**공유 웹 소스 4개**(`campaign-user-input.js`·`client-production-assembly.js`·`client-production-hint.js`·`client-production-panel.js`)를 바꾼다. 웹 동작을 바꾸지 않도록 메타 포인터는 결선한 호스트에서만 쓴다. `client-production-hint.js`의 미사용 private 억제가 필요 없어져 `eslint-suppressions.json`에서 제거했다. 호스트 경계 목록은 두 해시·줄 번호만 갱신했다(파일·직접 throw 수 동일). 번들 6,159,379바이트를 같은 커밋에 넣었다.

**시험 보정 1건:** 장면 준비가 실제 포인터 결선을 요구하게 되어 `netstorm-network-client.test.mjs`의 'Form 호스트 없는 World' 시험에 해제 함수만 돌려주는 입력을 두었다.

## 검증

- 메타·네트워크·전송·대응표 관련 Electron 시험 306/306(Node 26), 새 시험 21/21(Node 22).
- **웹 전체 7,413/7,413**(Node 26.13.0, 203,804ms, 실패·취소·skip·todo 0; `extracted/e2765-web26-full.log`), 웹 lint·빌드·`port-map` 오류0.
- Electron lint·빌드·`port-map`·`boundaries` 통과. 실제 게임 창은 실행하지 않았다. 실제 메타 장면의 표시·입력·메뉴 확인은 EL-9-55·57과 EV-4 범위다.
