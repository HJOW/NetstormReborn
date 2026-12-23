# E2989 도움말·팁의 NetstormHQ 안내 삭제와 기술 지원 주소(WB-HQ-1·EL-HQ-1)

2026-12-23~24, 작업 PC HJOW-Athlon. AGENTS 공통 요구(`be500b44d`·`5d55114df`): 도움말과 게임 내 팁에서 NetstormHQ 내용을 지우고, 기술 지원 도움말에는 `https://github.com/HJOW/NetstormReborn`을 안내한다.

## 방식

dotnetpj 2.401(`RetiredSiteText.cs`, DN-HQ-1)과 같은 규칙을 **읽을 때** 적용한다. 원본 `originals`, 공통 번역 `assets/lang`, 웹 공개 사본 `webpj/www/data`는 바꾸지 않아 `prepare-assets`/`check-assets` 계약이 그대로다.

- 새 `webpj/www/assets/retired-site-text.js`(`applyRetiredSiteText`): 대상 `d/help.*`·`d/tell.*`·`d/guide*.*`. 바이트를 Latin-1 1:1로 펼쳐(원문 Windows-1252·번역 UTF-8 공통)
  ① 옛 사이트 팁은 번호를 유지한 채 언어별 지원 문장으로, 마지막 팁은 첫 느낌표까지와 `<$Config,tipNumber=0>`만 남김
  ② `te.netstormhq.com` 패치 제작자 항목 삭제 ③ 목차의 옛 사이트 항목은 `* NetstormReborn (https://github.com/HJOW/NetstormReborn)`
  ④ 문장 속 옛 링크는 보이는 글만(사이트 이름이면 새 주소) ⑤ `[TechSupport]` 절은 언어별 지원 문장.
- `GameFiles`에 `retiredSiteText` 선택을 두고(기본 거짓), `read`가 대상 파일이면 바꾼 사본을 원본 배열별로 한 번만 만든다. 원래 조회는 `_readRaw`로 분리했다.
- `GameData.build`의 `retiredSiteText`(기본 `product`)와 `netstorm.js` 제품 조립(`retiredSiteText: !originalComparison`): 11.01 제품은 바꾸고, **원본 화면 비교 모드(CPP 오라클·스크린샷 대조)는 원본 그대로**다.
  CPP 쪽은 아직 이 요구가 등록되지 않아(LEFT_JOBS.md) CPP 1313 기준 오라클은 원본 도움말을 보여 주므로 대조를 유지한다.
- 웹 대응표 `WEB_ONLY`에 새 모듈 등록, 외부 접속 감사에 이 파일의 정확한 지원 주소 선언 두 줄·옛 주소 정규식 세 줄만 예외로 추가(네트워크 호출 아님).
- 원본 도움말 바이트로 창 동작을 대조하는 `help`·`link`·`cursor` 시험은 `retiredSiteText: false`로 원본 기준을 명시했다.

## 함께 고친 것

- `webpj/tests/korean-tell.test.mjs`: CP1554(`05420d429`)가 `offical6.korean`에 번역 줄바꿈 `<br>`을 더해 "본문 토큰" 구조 비교가 깨졌다. 유럽 언어 검사와 같이 `<br>`을 빼고 비교하게 맞췄다(제 변경과 무관한 다른 세션 변경의 시험 영향).

## 확인

| 확인 | 결과 |
| --- | --- |
| `webpj/tests/retired-site-text.test.mjs` | 3/3: 번역 5언어 도움말·팁 NetstormHQ 0·새 주소·팁 번호 그대로·원본 바이트 불변, 원본 아카이브 영어 두 파일, 기본 `GameFiles`는 바꾸지 않음·제품 모드는 사본 1회 |
| 전체 6언어 규칙 적용(임시 점검) | 도움말 6→0·팁 3~5→0, 새 주소 도움말 6·팁 2 |
| 원본 비교 무브라우저 앱(영어) | 도움말 6·팁 5 유지(오라클 대조 불변) |
| 실제 Electron 창 6언어(`elecpj/tools/smoke-retired-site-text.mjs`, `extracted/el-hq-1`) | 제품 모드 `_gameData` 도움말·팁 NetstormHQ 0, 새 주소 6·2, 페이지 오류 0. F1 도움말 목차에 `* NetstormReborn (https://github.com/HJOW/NetstormReborn)` 표시(`lang-2-help.png` 한국어) |
| 웹 전체(Node26) | 7,537/7,537(새 시험 3 포함), `port-map` 오류0, `check-assets`·`bundle-fresh` 통과, 번들 6,185,338바이트 |

새 주소 링크는 기존 도움말 바깥 주소와 같은 `external-link.js` → `openExternal` 경로로 기본 브라우저에 넘긴다(E2178에서 관찰한 경로). 이번에는 실제 브라우저를 열지 않았다.

## 정기 웹 Node22 전체 회귀 (E2990)

E2978~E2989 사이 비회귀 8단위로 도래했다(E2982·E2985·E2988 회귀는 세지 않음). 소스 `4ed4fc743`(20261224-03)에서 `npm --prefix webpj test`와 같은 `node --test --test-force-exit "tests/*.test.mjs"`(Node v22.23.5, `extracted/webpj-node22`): 7,537/7,537, 실패·취소·skip·todo 0, 330초. 로그는 Git 제외 `webpj/extracted/e2990-node22-full.log`다. 다른 세션의 cpppj 빌드와 시간이 겹쳤다.
