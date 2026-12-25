# WB E3022 — elecpj가 cpppj의 맵 삭제 기록을 이어받음 (2026-12-25)

작업 PC HJOW-Athlon. dotnetpj 쪽 짝은 [DN 2.464](dotnet-canon-2464-20261225.md)이다.

## 문제

Windows에서는 네 판본 가운데 cpppj·dotnetpj·elecpj가 같은 사용자 폴더(`Saved Games\Netstorm`)를 쓴다. 게임은 처음 Edit에 들어갈 때 설치 폴더의 맵을 `CustomMaps`로 한 번 복사하고, 복사한 이름을 장부에 적어 두어 플레이어가 지운 맵이 다시 생기지 않게 한다. elecpj는 자기 장부(`Editor/electron-catalog-v1.json`)만 보았기 때문에, cpppj에서 맵을 지운 뒤 elecpj의 Edit을 처음 열면 그 맵이 다시 나타났다.

## 고친 것

`elecpj/main/editor-catalog-workspace.js`: 자기 장부가 없을 때 같은 폴더의 cpppj 장부(`catalog-v1.dat`)를 읽어, 복사를 마친 이름을 이어받는다.

- cpppj 장부는 읽기만 한다. 두 판본의 잠금은 지금처럼 따로다.
- cpppj 장부가 손상돼 읽을 수 없으면 경고를 남기고 전처럼 새로 복사한다.
- 자기 장부가 생긴 뒤에는 cpppj 장부를 읽지 않는다.

## 남는 한계

elecpj에서 먼저 지운 맵은 cpppj·dotnetpj의 Edit을 처음 열 때 다시 나타난다. 이쪽은 두 판본이 elecpj 장부를 읽어야 막을 수 있어 바꾸지 않았다. 다시 나온 맵은 그 판본에서 한 번 더 지우면 유지된다.

## 확인

- `editor-catalog-workspace`·`editor-catalog-ipc` 시험 27/27(이어받기, 손상 장부 3종 추가), lint 통과
- 실제 창(`elecpj/tools/smoke-editor-shared-ledger.mjs`): cpppj와 dotnetpj가 쓰고 `Alerted`를 지운 폴더의 사본에서 Edit 목록을 열었다. 고치기 전 코드로는 맵이 다시 생겨 실패하고, 고친 코드로는 유지된다. cpppj 장부 바이트도 그대로다
