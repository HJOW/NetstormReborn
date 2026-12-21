# 웹 Node26 전체 회귀의 fixture 장부 누락(E2860)

소스 `2f0f042e1`에서 Node v26.13.0 전체7,501개 중7,500개 통과·1실패, 취소/skip/todo0·196.276초·종료1이었다. 같은 깨끗한 HEAD/상태를 유지했고 다른 전체·빌드·실제 창·추적 파일 변경을 겹치지 않았다.

실패는 `fixture-manifest.test.mjs`의 소비 자료 전수 등록 검사다. E2859 새 `help-html-stream.test.mjs`가 실제 사용한 `quick-help-list-html-x86.tsv`를 웹 fixture manifest에 등록하지 않았다. 새 파서6검사는 통과했으나 집중 검사 목록에 fixture manifest를 포함하지 않아 누락을 놓쳤다. 검사의 단언을 약화하거나 실제 원본 fixture를 수정하지 않는다. 다음 단위에서 출처/소비자·정규화 해시를 등록하고 관련 검사와 전체를 다시 실행한다.

원시 시작 HEAD/상태·명령·전체 출력은 `extracted/reg-20261221-e2860/`, [집계](webpj-node26-regression-failure-2860-20261221.json)에 보존했다. 실패 회차를 정기 통과로 합산하지 않으며 최신 Node26 성공은 E2853의7,491/7,491을 유지한다. 회귀만 한 단위이므로 누계 Electron1/3·Node26 4/4·Node22 2/8도 유지한다.
