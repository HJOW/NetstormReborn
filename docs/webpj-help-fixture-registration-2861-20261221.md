# Help HTML 원본 fixture 출처 등록(E2861)

E2860 전체의 유일한 실패를 보완했다. `tests/fixtures/manifest.json`에 `quick-help-list-html-x86.tsv` 한 항목을 추가하고 실제 소비 검사·웹 모듈·CPP 근거·원본 생성 도구·단위 문서를 연결했다. 기존 도구의 `--write --only quick-help-list-html-x86`로 정규화 SHA-256/크기/줄 수와 출처 커밋을 계산했다.

기존1,351항목의 값은 전부 동일하며 총1,352항목이다. 원본 fixture와 전수 등록 검사의 단언은 수정하지 않았다. 신규 항목의 fixtureCommit은 `c42b1c5a9`, 웹 반영 커밋은 `2f0f042e1`, 정규화 해시는 `df18ee340593ff0fa6aa9fcf8bbd66f0400ac2b94c0d7350a6579a77fd3014fa`다.

manifest3검사를 포함한 Node26 관련29/29·Node22 관련9/9가 통과했다. 원시 출력은 `extracted/helplist-2861-*`, [집계](webpj-help-fixture-registration-2861-20261221.json)에 있다. 제품/번들은 변경하지 않아 재빌드하지 않았다. 전체 회귀는 이 집중 결과로 대신하지 않고 바로 다시 실행한다.

실질 장부 보완1단위로 Electron2/3·Node26 5/4(실패 뒤 미초기화)·Node22 3/8이다. 다음은 Node26 전체 재회귀다.
