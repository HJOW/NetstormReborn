# E3008 — 공유 웹 경고 공장 허용 목록 위임(CPP1565)과 전투 메시지 kind 12~15(CPP1566) (2026-12-24)

작업 PC HJOW-Athlon. 공유 웹 코드(`webpj/www/ui`) 변경이며 webpj 단독 경로의 기존 동작은 바꾸지 않았다.

- **WB-CP1565-1:** `warning-messages.js`의 별도 `SUPPORTED` 목록(`1,2,3,4,5,7,9,11,16,17,18`)이 이미 복원된 6(무승부 요청)·8(동맹 파기)을 막아 elecpj LAN에서 그 안내가 오면 "다른 원본 메시지 생성자 미연결"로 던질 수 있었다(CPP 1565가 고친 것과 같은 꼴). 목록을 지우고 `MessageGump` 생성자의 지원 검사에 위임했다. 완료 안내 10만은 기존대로 호스트 확장(`campaign.warning.battleCompletion`, elecpj만 참)이 허용할 때만 만든다 — webpj 단독은 그대로 미연결 오류다.
- **WB-CP1566-1:** `message-gump.js`가 1~18을 받는다. 12~14 원문 문구·10초·Idle, 15 Cheated(경고음 뒤 현재 Player 색 `brwumylo`·현재 이름, 기한 없음). DN 2.442와 같은 값.
- 시험: `warning-messages.test.mjs`의 옛 기대("6·8·10은 미연결")를 새 계약(6·8 생성, 10만 미연결)으로 바꿨다. `message-gump.test.mjs`에 12~15 시험 추가. 웹 메시지·경고·보드 39건, elecpj 경고·메시지·LAN 관련 366건, 웹 번들 재생성(6.19MB, `bundle-fresh` 통과), elecpj `npm run build` 통과.
