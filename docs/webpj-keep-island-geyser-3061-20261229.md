# E3061 · DN 2.499 — 21차 캠페인의 간헐천 아랫부분이 잘려 보이던 결함 (2026-12-29)

작업 PC HJOW-Athlon. 사용자 제보: "Keep Your Island Sacred 캠페인에서 간헐천 모양 하단부가 이상하게 출력되고 있어. (webpj 기준)"

## 원인과 수정

일반 미션은 섬 밖에 간헐천을 만들 때 먼저 3×3칸의 받침(TYPE 157 `noIsland`)을 확정하고 그 위에 간헐천을 놓는다. 받침이 아래로 좁아지는 바위를 그린다. 21차의 시작 배치는 간헐천만 놓아 밑이 평평하게 잘려 보였다. 배치 코드를 공유하거나 옮겨 쓴 webpj·elecpj·dotnetpj가 모두 같았다.

이제 섬 지면이 아닌 자리의 간헐천마다 일반 미션과 같은 요청으로 받침을 먼저 놓는다.

- webpj·elecpj: `webpj/www/core/keep-island-world.js`의 `#support`
- dotnetpj: `KeepIslandWorld.Build` → `HostSession.ConfirmGeyserSupport`

간헐천의 좌표, 매장량, 하얀 다리의 모양과 개수는 바뀌지 않았다.

![수정 전(왼쪽)과 수정 뒤(오른쪽)](webpj-keep-island-geyser-3061.png)

## 확인

| 판본 | 확인한 것 |
| --- | --- |
| webpj | Chromium 1280×960에서 여섯 스테이지의 시작 화면. 받침이 1-1의 간헐천과 같은 모양이다. 페이지 오류 0 |
| elecpj | 개발 실행 1920×1080, 향상된 에셋을 켠 1스테이지. 오류 0, 종료 165ms |
| dotnetpj | 개발 빌드 1280×960의 1·4·6스테이지에서 300프레임 대기. 받침 36·54·72개(간헐천마다 9개), 종료 0 |
| 자동 시험 | `keep-island.test.mjs` 32/32(받침 개수와 3×3칸 확인 추가), DN KeepIsland 관련 10/10(받침 요청 확인 추가) |

승리·패배는 창에서 재현하지 않았다. 배포 ZIP은 아직 새로 만들지 않았다.
