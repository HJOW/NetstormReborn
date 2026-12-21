# 공통 TYPE 생산 비용 적용(E2827)

Sun Disc Thrower는200 SP, Stone Tower는300 SP로 적용했다. `prepare-assets.js`의 메뉴 필수 묶음에 공통 `assets/game-data/d/sunArcher.type`·`sunBlocker.type`를 추가하고 공개 자료와 manifest를 생성했다. 공개 자산은513파일이다. 새 가격표나 런타임 덮어쓰기는 없으며 기존 일반 파일 우선 VFS → `loadClientWorldAssets` → Session TYPE가 같은 단가를 읽는다. AI 배치/공장 조립도 이 같은 `core.types`를 참조한다. 별도로 보류된 AI 부족 자금 생산 조사는 진행하지 않았다.

실제 공개 자료와 공통 원천의 바이트·크기·SHA-256/메뉴 묶음, Client 로더의200/300, 보존한 아카이브300/400, 전체188 TYPE에서 두 cost 이외 레코드 불변을 검사했다. 관련 웹25/25·Electron46/46, 양쪽 lint/build·웹 번들 신선도/대응표/분리12/12·Electron 대응표/공유 경계를 통과했다. 제품 JS는 바뀌지 않아 웹 번들은 기존6,170,567바이트와 동일하다.

운영 번들 `/?fixed=25&aspect=4:3&lang=english`의 Tutorial5를 여섯 개 독립 페이지에서 실행했다. 초기 미션 선택과 시작 SP만 검사 입력으로 지정하고, 실제 공장 우클릭 → Put Knowledge into Production → 해당 지식 등록 → 생산 재고 클릭 → 제품 커서가 허용한 지도 위치 클릭을 수행했다. 정보창에는 각각 `Cost in Storm Power: 200`·`300`이 표시됐다. 성공은 내 소유의 실제 유닛과 건설 중 비트 해제까지 기다렸다. 공격·승리·포획·희생은 재현하지 않았다.

| TYPE | 시작 SP | 종료 SP | 실제 완성 유닛 |
| --- | ---: | ---: | ---: |
| sunArcher | 199 | 199 | 0 |
| sunArcher | 200 | 0 | 1 |
| sunArcher | 201 | 1 | 1 |
| sunBlocker | 299 | 299 | 0 |
| sunBlocker | 300 | 0 | 1 |
| sunBlocker | 301 | 1 | 1 |

브라우저 검사6/6·pageerror0. 재현 도구는 `tools/testing/unit-cost-ui.mjs`, Playwright 검사는 `webpj/e2e/unit-production-cost.spec.js`다. 결과/정보창 텍스트/PNG는 `extracted/webpj-cost-2827-r4/`, 로그는 같은 이름의 `.log`와 웹/Electron `*-focus.log`·웹 `*-gates.log`에 있다. 최초 자동 검사의 정보창 문구 기대(`Cost:` 대신 실제 `Cost in Storm Power:`)·버튼 접근(`buttons` 대신 실제 OK)을 고쳤고 실패 자료는 webpj/test-results와 r2 경로에 보존했다. r3은 배치까지6/6, r4는 완공까지6/6이다. 처음 CLI를 저장소 루트에서 실행한 것은 다른 Playwright를 선택해 검사 수집에 실패했고, 이후 webpj의 설치된 CLI로 실행했다.

WB-COST-1은 완료했다. 새 Electron ZIP 실제 실행(EL-COST-1)은 별도 단위로 남긴다. 이번 비회귀1단위 뒤 차수는 Electron2/3·Node26 2/4·Node22 8/8이며 다음은 Node22 전체 회귀다.
