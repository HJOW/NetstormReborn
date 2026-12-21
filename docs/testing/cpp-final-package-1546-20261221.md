# CP1546 — 최종 재빌드 배포판과 허용 범위 마감

**최신 배포 ZIP2,139항목 전수·실제 게임8회가 모두 통과했다.** 현재 허용된 CPP 자동 작업은 마감했으며 사용자 보류/직접 확인 항목은 미완료로 유지한다. HJOW-Athlon(실행 확인 예외 호스트), 마지막 디컴파일 호스트 동일·원문 변경/재디컴파일 없음.

| 항목 | 결과 |
| --- | --- |
| ZIP | `extracted/cpp-final-package-1546/NetstormReborn-11.01-cpppj-1546.zip` |
| ZIP 크기/SHA-256 | 210,075,779바이트 / `3b744799191aea44b2253342a9f0adaf1c60c9bb305823edac704a050cdeb206` |
| 내용 전수 | 2,139항목: 원천2,129·생성7·런타임3, 미대응/누락/불일치/금지/EXE 글꼴 내장0 |
| 압축 해제 | 2,139파일·254,383,208바이트 일치, **실제 실행 뒤 전파일 바이트/추가 파일 불변** |
| Netstorm.exe | `5d5cdfd83c08c21d9365759410f6aa0d9b7b62c72b951240674cfcb41ebbf67f` |
| R.exe | `351afa8e050825df1ebef0eb26898beb61d400e70dc1035c8c10ba19fe20ec94` |
| CLI/QuickJS | --help 종료0·자체 검사6/6 PASS |
| 실제 게임 | 생산 자금 경계6회·Tutorial2 동봉 MOD 예제2개, **8/8 정상 종료0** |
| 회귀 | 직전1545 기본 CTest5,494/5,494·실패0 및 별도 분리 전체 같은 결과. 검사 exe 불변 |
| 보호 | 기존2,817파일·실제 사용자 폴더·보존한 대용량6ZIP·직전 근거 불변, FATAL0 |

명시 Release 게임/서버 빌드 성공 뒤 같은 실행 파일을 `package-cpppj.ps1 -NoBuild`로 묶었다. 제품 소스/CMake는1529 커밋 `e1a3c421c`와 동일하다. 재컴파일/링크한 두 EXE는 새 해시를 가지며 이번 배포의 식별자는1546이다. BUILD_INFO는 빌드 시 소스 커밋 `f4d0624e7`과 두 실제 EXE 해시를 기록한다. 문서만 기록한 마지막 커밋과 구별한다.

| 실제 생산 경계 | 부족 | 정확 | 1 SP 초과 |
| --- | --- | --- | --- |
| 스톤 타워300 | 299→299·부족 안내 | 300→0 | 301→1 |
| 썬 디스크 발사기200 | 199→199·부족 안내 | 200→0 | 201→1 |

[1525 비용 재검토](cpp-unit-cost-resources-1525-20261221.md)의 두 일반 TYPE를 같은 바이트로 동봉했다. 별도 ProductUnitCosts.h는 없으며 기존 TYPE cost가 관리 원천이다. AI 비용/자금 조사는 사용자 보류를 유지했다.

`session-observer`·`hello-observer`는 ZIP의 동봉 예제를 그대로 검증/설치하고 각각 실제 Tutorial2에서3.145게임초를 대기했다. guest 생성/등록/시작은 모두1회이며 hello의 세션/tick 로그도 확인했다. INFO는 경고 전 디스크 쓰기를 유예하는 정책이라 session-observer의 로그 없음은 정상이다. 모든 게임은 `extracted/` 아래 독립 NETSTORM_USER_DATA를 사용했고 자연 교전/승리·다른 PC/물리 환경은 시험하지 않았다.

[검증 JSON·실행 명령·해시](cpp-final-package-1546-20261221-results.json). 원시는 `extracted/evidence/cpppj/cpp-final-package-1546-20261221-evidence.zip`과 실행 폴더에만 보존한다. ZIP/이미지/원시는 Git 제외이며 문서/결과 JSON만 커밋한다. 다음 CPP 번호1547은 추가 지시용으로 예약하며 D1/D8/D11·정보 대기·AI 보류·0.3 직접 확인은 착수하지 않는다.
