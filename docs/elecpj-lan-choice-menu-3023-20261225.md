# WB E3023 — elecpj LAN 선택 창의 Cancel이 화면 밖으로 나가던 문제 (2026-12-25)

작업 PC HJOW-Athlon. [DN 2.466](dotnet-canon-2466-20261225.md)에서 cpppj·dotnetpj의 LAN 창을 나란히 비교하다 elecpj에서 발견했다.

## 문제

멀티플레이 Fort에서 Connect!를 누르면 나오는 `Local TCP/IP Battle` 창이 선택 여섯 개를 가로 단추로 늘어놓았다. 1024×768에서도 창이 화면보다 넓어 Cancel이 오른쪽 밖으로 나갔다. 800×600처럼 더 좁은 화면에서는 더 많은 단추를 누를 수 없다. E3007에서 서버 접속 단추 두 개를 더한 뒤 생겼다.

## 고친 것

cpppj·dotnetpj처럼 다섯 선택은 세로 메뉴로, Cancel은 그 아래 단추로 둔다. 이 창을 만드는 `src/network/client-login-window.js`가 대본의 `$Menu=라벨,명령,인자`를 그리지 못했기 때문에 게임의 메뉴 부품을 이었다. 메뉴는 처음 쓸 때 만들고 창과 함께 없앤다. `*TECHLIST*` 같은 목록 메뉴는 여전히 지원하지 않고 전처럼 오류를 낸다.

webpj 소스와 번들은 바뀌지 않았다.

## 확인

- 실제 창 두 개(`elecpj/tools/smoke-multiplayer-lobby.mjs`): 메뉴 모양이 cpppj와 같고, 주소 입력·Host·Join·Cancel·재주최·정상 종료가 된다. 이 도구는 예전 단추 네 개를 기대하고 있어 현재 목록에 맞게 고쳤다.
- 여섯 선택이 모두 화면 안에 있는지 검사하는 시험을 추가했다. LAN 선택·대기실·옵션·한국어 관련 46개 통과, lint·대응표·경계 검사 통과.
- 2026-12-14의 cpppj 실행 기록을 재생하는 시험 네 파일은 단추를 누를 때의 시각 조회까지 맞춘다. 그래서 이 시험에서만 기록 당시의 단추 모양으로 되돌린다(`tests/recorded-lan-choice-buttons.mjs`). `cpp-runtime-crt-start` 시험이 스스로 하던 옛 단추 제거(7·9번)도 메뉴 행을 함께 지우게 고쳤고 9/9 통과했다.
