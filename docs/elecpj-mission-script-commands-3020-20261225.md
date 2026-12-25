# E3020 — elecpj 사용자 제작 미션 시작과 대본 명령 (2026-12-25)

작업 PC HJOW-Athlon. User Made Campaigns 목록의 미션을 실제로 시작하고, 그 대본이 쓰는 명령을 실행하게 했다. 공유 웹 소스에는 선택 연결점만 늘었고 webpj의 동작은 그대로다.

## 고친 것

| 이전 | 이후 |
| --- | --- |
| 목록의 미션 단추를 누르면 "아직 연결되지 않았습니다"로 끝났다 | 설치 폴더 → 사용자 폴더 → 게임 자료 순서로 대본과 맵을 읽어 시작한다. 선택한 언어의 대본이 없으면 영어 대본을 쓴다 |
| `AddRandom`·`DestroyAt`·`CreateAt`·`StartSmoke`·`Lightning`·`GetTechnology`·`InflictDamage` 등 대본 명령이 실행되지 않았다 | World 설치 뒤 첫 입력 프레임부터 예약한 순서로 실행한다. 한 명령이 실패해도 다음 명령을 계속한다 |
| 대본에 없는 기술 이름이나 치환되지 않은 `{변수}`가 있으면 시작 중 멈췄다(sw_m17) | 그 이름만 건너뛰고 경고를 남긴다(DN과 같은 규칙) |
| 대본만 있고 맵 파일이 없는 미션(Temple·Strike·Sun·george1) | "맵을 찾을 수 없습니다" 안내를 띄우고 메뉴에 머문다(6개 언어) |

## 구현

- `elecpj/src/platform/mission-script-commands.js`: 명령 이름 → 원본 번호, 예약·실행, `DestroyAt`/`CreateAt` 몸체, 미션 파일 읽기, 맵 없음 안내.
- `elecpj/src/platform/editor-runtime.js`: `campaign.missionSource`·`editor.command`·`input.frame` 연결.
- `webpj/www/netstorm.js`: 공식 목록 밖 이름은 `campaign.missionSource` 훅이 읽기 함수를 줄 때만 시작한다. 기본 웹은 훅이 없어 전과 같다.
- `webpj/www/core/raw-campaign-session.js`의 `runScriptBody`, `raw-campaign-session-install.js`의 `addRandomObjects`(기존 배치 코드를 메서드로 분리), `raw-player-technology.js`의 선택 훅 `unknownTechnology`.

## 확인

실제 Electron 창에서 `elecpj/tools/smoke-user-mission-commands.mjs`로 안내 창을 연 뒤 미션을 시작했다(고정 25ms 프레임).

| 미션 | 결과 |
| --- | --- |
| sw_m17 | 22초 진행, `AddRandom` 73회 모두 객체 생성, 화면에서 나무·보석·반짝임 확인 |
| sw_m1·m4·m15·m21a·m25a | 브리핑 → 게임 시간 약 28초, 오류·미구현 0 |
| sw_m10·m22·m30 | 오류 0. `StartSmoke`·`InflictDamage`가 가리키는 객체(6005번대)가 없어 건너뛴다 |
| Imp1 | 브리핑 메뉴 창까지. 메뉴 줄은 도구가 누르지 않았다 |
| Temple | 맵 없음 안내 |

- sw_m10 등의 객체 번호는 CD 10.72의 번호(6000부터)다. 10.78은 15000부터 번호를 매기므로(cpppj `Bridge.cpp`의 `first`) 원본 10.78에서도 대상이 없다. 번호를 바꿔 맞추지는 않았다.
- 단위 시험: `mission-script-commands` 5건(실제 Fort Session에서 생성·삭제 포함), `player-technology` 1건 추가. elecpj 편집기·경계 시험 117건, webpj 번들·분리·외부 접속·기술 시험 24건 통과. 전체 회귀는 실행하지 않았다.

## 확인하지 못한 것

- 각 미션의 목표 달성·승리와 뒤쪽 대본 단계는 사용자가 직접 플레이해 확인한다.
- `Lightning`·`Meltdown`·`TurnToObelisk`·`SetAllBridge`는 연결만 하고 실제 미션 화면에서 보지 않았다.
