# E2764 메타 참가자 이동·좌석 효과·채팅·전투 제거 초안 적용 (EL-9-58·59·60)

2026-12-17 중지 때의 초안을 현재 소스에 적용했다. 선행 관계(22h 이동 결선은 채팅·항해·지면 효과에 의존) 때문에 한 단위로 처리했다. 각 적용 스크립트의 기준 문자열은 현재 소스에 정확히 한 번 있었다.

| 항목 | 초안 | 적용 내용 |
| --- | --- | --- |
| EL-9-58 | e2653 22h 이동·e2654 좌석 폭발·e2676 지면 충돌 공개·e2677 Client 슬롯 효과·e2678 Client 이동/추방 | `native-meta-participant-move.js`·`native-meta-slot-explosion.js`와 현재 Client 결선, 두 전송표의 22h 등록. `client-meta-seat.js`는 좌석 TYPE·SHP 장치를 슬롯 효과와 공유하도록 분리했다(계산 동일). |
| EL-9-59 | e2655 메타 채팅·e2675 채팅 접두 | `client-meta-chat.js`와 현재 Chat 창의 수신자 접두 갱신 |
| EL-9-60 | e2657 24h 전투 제거·e2659 Client 결선 | `native-meta-battle-remove.js`·`client-meta-battle-remove.js`와 두 전송표 |
| (선행) EL-9-62 일부 | e2660 항해 본문·e2661 Client 항해 | 22h 결선의 선행이라 함께 적용했다. 항해 실패·안내·메뉴(e2700~e2702·e2722)는 다음 단위다. |

**공유 웹 소스 2곳:** `raw-campaign-session.js`에 같은 Session의 `groundImpact`, `client-chat-window.js`에 현재 창의 `changeRecipient`만 추가했다. 웹 동작은 바꾸지 않으며 번들을 같은 커밋에 넣었다(6,157,866바이트).

## 검증

- 새 시험(네 CPP 관측 TSV 대조·실제 Client/전송 결선) 54/54(Node 22), 관련 메타·네트워크·전송·대응표 시험 278/278(Node 26).
- 웹 lint·빌드, `port-map` 오류0, `bundle-fresh`·`elecpj-separation`·채팅·Session 집중 914/914. Electron lint·빌드·`port-map`·`boundaries` 통과.
- 실제 게임 창은 실행하지 않았다. 실제 메타 장면의 표시·입력 확인은 EL-9-20·57과 EV-4 범위다.

대응표 `NativeMetaParticipantMove`·`NativeMetaBattleRemove`·`NativeMetaSail` 행은 partial로 올렸다.
