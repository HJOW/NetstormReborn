# elecpj 보안 재감사 (EL-12-01, E2791, 2026-12-18)

기준 소스: E2790 커밋(`33e164824`). 실제 창 검사 세 개를 새 결과 폴더에 다시 실행했고 모두 오류 0·`ok`다.

| 영역 | 확인 | 결과 |
| --- | --- | --- |
| CSP | `node elecpj/tools/smoke-csp-policy.mjs` — 허용 밖 `connect-src`(`http://127.0.0.1:9/...`)가 차단되고 위반이 보고됨 | 통과. `script-src`의 `unsafe-inline`·`unsafe-eval`은 모드 실행(SES) 때문이라는 기존 결정 유지([근거](elecpj-content-security-policy-2177-20261212.md)) |
| 탐색·새 창 | `smoke-navigation-policy.mjs` — 새 창·최상위 이동은 거부되고 허용된 외부 주소만 OS 기본 브라우저로 넘김 | 통과 |
| 권한 | `smoke-permission-policy.mjs` — 자식 프레임의 `pointerLock` 등 요청은 모두 거부 | 통과 |
| 창 설정 | `main.js`: `contextIsolation:true`, `nodeIntegration:false`(Worker·SubFrame 포함), `sandbox:true`, 권한 확인·요청 핸들러, `setWindowOpenHandler`, `will-navigate` 차단 | 유지 |
| preload | 노출은 `contextBridge.exposeInMainWorld('netstormHost', …)` 하나이며 Node 객체를 직접 넘기지 않음 | 유지 |
| 외부 접속 | `autoUpdater`·`crashReporter`·`electron-updater` 사용 없음(grep) | 유지 |

이후 소스가 바뀌면(특히 메타 전투 시작 인계 EL-9-29·30, 서버 거절 안내 EL-9-27) 해당 변경이 새 IPC·권한·외부 접속을 더했는지 다시 확인한다.
