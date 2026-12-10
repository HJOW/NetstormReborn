# E1881 — AI L3의 E1436 정책 경계와 CPP1370 비교 조건

2026-12-10 HJOW-Athlon. **WB-L3-1a AI 하위 단위 완료.** WB-L3-1의 나머지8건은 미완료다. 제품 코드/기존 CPP 오라클을 수정하지 않는다.

## 첫 깨짐

`webpj/tools/l3-ai-history.mjs`는 Git cat-file --batch로 지정 커밋의 모든 웹 JS를 읽고 Playwright 요청에 그 blob만 제공한다. 현재 data와 debug.html을 양쪽의 공통 입력으로 사용하며 JS가 빠지면 명시 실패한다. 소스별 SHA-256을 sources.json에 보존한다. 미션은 사용자 허용 범위의 TheWarBegins, 기존 ally-ai-test-control과 같은 아군/적 AI 조건이다.

| 소스 | 프레임 | CPP1370 화면 | Player 외 덤프 | 결과 |
| --- | --- | --- | --- | --- |
| E1436 직전 `67eb097bded6a27fc4d3d00e061835442d15d339` | 1000 | 0픽셀 | 0키 | 일치 |
| E1436 `3330028db247592ce2c85883939d335f73764278` | 1000 | 14,247픽셀 | 188키(random부터) | 첫 불일치 |
| 현행 `b2ef5b02f` 엔진 + 직전 AI5모듈 | 1000 | 0픽셀 | 0키 | 원인 격리 일치 |

자료는 `extracted/webpj-l3-history-1881/{before,after,current-legacy-ai}/report.json`·sources.json·ai1000.web.tsv/png이다. 역사 실행은 각각1,070개 JS 중 실제1,011개, 현행 혼합 실행은1,099개 중1,038개 모듈을 제공했고 누락/페이지 오류0이다. 현재 기본 정책의 ai1000 차이221키(E1878)와 구분한다.

E1436은 [간헐천 집계와 완성/건설 중 수집자 생산 상한](webpj-skirmish-collector-half-20261127.md)을 의도적으로 바꾼11.01 정책이다. 원문 +324 목록을 잘못된 +338 개수로 세던 경로를 실제 +32c로 고치고 건설 중도 합산했다. CPP1370 자료는 그 이전 동작이다. 이후 E1876(CP1460 저장 후보 최종 공급 재검사)·E1878(CP1461/D12 수송 유닛 공급 검사)도 CPP1370에 없는 승인 정책이다. E1436 이후 AI 관련 변경 이력은 이 세 커밋이다.

## 비교 조건

구 AI5모듈 입력(`tests/fixtures/legacy-ai-cpp1370`)으로 **현행 월드/Kernel/Renderer**를 기존 독립 CPP1370의7화면/7덤프와 대조한다. 이것은 현행 제품 기본 AI가 CPP1370과 같은 동작이라는 판정이 아니다. `legacy-ai-comparison.js`는 출처/정규화 해시를 검증하고 정확히 다섯 /core/ 요청만 바꾼다. 나머지 엔진은 현행이며 다섯 모듈이 모두 실제 소비됐는지도 검사한다. 자료는 Git 기록에서 복사한 비교 입력이고 독립 기대값/원본 관측값으로 부르지 않는다. 배포 www에는 추가하지 않는다.

제품의 기본 AI 정책은 유지하며 E1436의 실제 생산 수 검증, E1876 저장 후보 검사, [E1878](webpj-ai-collector-energy-1878-20261210.md)·[E1879](elecpj-ai-collector-energy-1879-20261210.md)의 실제 웹/EL 공급 검사로 따로 검증한다. 현대 AI를 과거 오라클에 맞추려고 되돌리거나 난수/객체 차이를 통째로 무시하지 않는다.

## 최종 검증

- 현재 엔진+구 AI5모듈의12,000프레임 전체7시점에서 독립 CPP1370 대비7화면0픽셀·7덤프 허용 밖0키를 확인했다(`extracted/webpj-l3-history-1881/current-legacy-ai-full/report.json`). random/Kernel/Pool/객체/AI/SP1~8 등을 제외하지 않았다. Player 주소 잔재와 SP owner0만 기존대로 제외한다.
- 수정한 정식 `l3-campaign1-1-ai.spec.js`도 Chromium1/1 통과(4.2분), 같은7화면0픽셀·7덤프0키다(`extracted/webpj-ai-legacy-spec-1881.log`). 실제 다섯 모듈 로딩과 원문 해시를 검사했다. 기존 CPP PNG/TSV는 수정하지 않았다.
- fixture manifest 집중3/3. 종류 `web-policy-snapshot`으로 비교 입력6항목(원문5+provenance)을 추가했다(총1,346). 기존3항목의 남아 있던 worktree 계산 칸도 도구가 실제 커밋 값으로 갱신했으나 기존 자료 해시는 바뀌지 않았다.
- 새 도구/비교 helper/spec lint 통과. 제품 www 소스·번들은 변경하지 않았으며 현대 AI의 기본값도 유지했다. 다음 정기 웹 전체는 E1882, Electron/Node22는 E1883이다.

나머지8개 L3 실패는 대기4건·Tutorial2/3·Tutorial6 건설/생산의 세 후속 단위로 분리한다. 후반 공격/포획·희생/승리를 요구하는 재생은 사용자 허용 범위에 따라 건너뛰고 단순 진입/대기/건설/생산 prefix만 검사한다.
