# 회전 버튼 실제 창과 새 배포본 경계 확인 (WB04-E2944, EL-LPRC-3 · WB/EL-CP1546-3)

2026-12-23, 예외 호스트 HJOW-Athlon 에서 소스 `674892278`(제품 소스는 E2943 정기 전체 회귀 `fde2f8fc7` 과 같음)로 만든 새 배포본 두 개를 확인했다.
제품 소스는 바꾸지 않았고 검사 도구만 추가·보강했다.

## 배포본

| 배포본 | 크기(바이트) | SHA-256 |
| --- | ---: | --- |
| `extracted/elecpj-2944/Netstorm-11.01-win-x64-2944.zip` | 315,152,238 | `a2774b01bc2d2fa6703b3935dc98bc64a328d38f58bee5a0427885858232d692` |
| `extracted/elecpj-2944/Netstorm-web-full-2944.zip` | 133,701,417 | `1fe35f34d0a3c35960ff15f3b0ba33eff2bdbf82c14dbfb3083b927f08ee2fc0` |

## 회전 버튼 실제 창 (EL-LPRC-3)

도구: `node elecpj/tools/smoke-rotate-button-packaged.mjs <ZIP을 푼 폴더> <새 결과 폴더>`. 격리한 사용자 폴더를 사례마다 새로 쓴다. 최종 결과는 `extracted/elecpj-2944/rotate9/report.json`(정상 종료4·오류0·외부 HTTP0)이다.

| 사례 | 관측 |
| --- | --- |
| 다리(한국어 `Tutorial1`) | 집기 전 숨김 → 집으면 `회전` 버튼 표시, 오른쪽 16·아래 40 CSS 픽셀. 누를 때마다 방향 0→2→4 |
| 해상도 1280×720 | 버튼 간격 16·40 유지 |
| 전체화면(Alt+Enter, 1920×1080) | 버튼 간격 16·40 유지 |
| 취소(ESC)·배치 | 두 경우 모두 버튼 숨김 |
| 회전하지 않는 유닛(`Tutorial5`, 타입 71·78) | 재고를 집어도 버튼이 보이지 않음 |
| 회전하는 유닛(데모 1번 `The Storm Rages!`, 썬더 캐논 타입 131) | 버튼 표시, 네 번 눌러 방향 0→2→4→6→0, 커서의 캐논 그림이 방향마다 바뀜, ESC 뒤 숨김 |

회전 가능한 유닛 사례의 미션은 사용자가 지정했다(데모 1번, 썬더 캐논). 처음 지정된 `Rain vs. Rain!` 은 시작 구성에 레인 워크샾이 없어 데모 1번으로 확인했다.
편집기의 유닛·다리 배치는 사용자 제한(UV-2)이라 하지 않았다.

앞선 실행(`rotate8`)의 썬더 캐논 캡처 몇 장은 미리보기가 마우스를 둔 곳과 다른 위치에 그려졌다. 같은 순서에서 커서 좌표를 함께 기록한 실행과 `rotate9` 에서는 좌표와 그림 위치가 고정돼 재현되지 않았다. 원인은 확정하지 않았다(실제 창 위의 실제 마우스 입력일 수 있다).

## 새 배포본의 생산 경계와 진입 (WB/EL-CP1546-3)

- **Electron ZIP:** `node elecpj/tools/smoke-unit-cost-packaged.mjs extracted/elecpj-2944/app extracted/elecpj-2944/cost` — Sun Disc Thrower 199/200/201 SP, Stone Tower 299/300/301 SP 의 부족·일치·초과가 모두 맞았다(잔액 199·0·1, 299·0·1). 한국어 진입은 위 회전 버튼의 `Tutorial1` 사례에서 확인했다.
- **웹 전체 ZIP:** `node webpj/tools/smoke-distribution.cjs <ZIP을 푼 폴더> <새 결과 폴더>` — `data/manifest.json` 의 511개 파일 크기·SHA-256 일치, 같은 생산 경계 6건 통과, 한국어 메뉴·`Tutorial5` 진입(첫 안내 버튼 `다음`), pageerror·4xx 응답·외부 HTTP 0. 결과는 `extracted/elecpj-2944/web-check/report.json` 이다.
- **최종 소스의 정기 전체 회귀:** E2943(`fde2f8fc7`) 성공. 그 뒤 webpj·elecpj 제품 소스 변경은 없다. [기록](webpj-elecpj-regression-2943-20261223.md)

## 검사 도구 변경

- `tools/testing/unit-cost-ui.mjs`: 대기·입력 도우미를 내보내고, 재고를 쥔 순간을 관측하는 선택 인자 `onHeld` 를 추가했다. 생략하면 동작은 같다.
- `elecpj/tools/smoke-rotate-button-packaged.mjs`, `webpj/tools/smoke-distribution.cjs`: 새 파일.
