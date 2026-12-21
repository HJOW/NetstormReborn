# 웹 Node26 전체 회귀의 기본 설정 기대 누락(E2822)

소스 `8e0cbd9b7`, HJOW-Athlon, Node v26.13.0에서 전체를 실행했다. `node --test --test-force-exit tests/*.test.mjs`, 격리 사용자 루트는 `extracted/reg-20261221-e2822/user`다.

7,435개 중7,434통과·1실패, 취소/skip/todo0, 종료1,210.355초다. 실패는 `popup.test.mjs`의 ‘설정: 기본값·값 검증·토글·통지’다. 전체 snapshot 기대에 새 `difficultyVeryEasyUnlocked:0`·`difficultyVeryHardUnlocked:0`이 없었다. 같은 검사의 뒤쪽 키 개수34도 실제36으로 바꿔야 한다. 기존 값/정규화/통지 단언은 유지하고 새 기본값을 명시한다.

실행 중 추적 파일 변경·빌드·다른 전체 회귀·실제 창을 겹치지 않았으며 시작/완료 커밋과 깨끗한 작업 트리를 확인했다. 전체 검사를 끝까지 진행했고 다른 실패는 없었다. 제품 규칙의 실패가 아닌 종전 설정 스키마 기대 누락으로 판정한다. E2818 집중 검사에 이 전체 snapshot 검사를 포함하지 못한 누락이다.

원시 로그와 argv/출처는 `extracted/reg-20261221-e2822/`, 집계는 [JSON](webpj-node26-regression-failure-2822-20261221.json)이다. 성공한 정기 회귀로 합산하지 않고 최신 성공 E2816과 차수 Electron2/3·Node26 4/4·Node22 5/8을 유지한다. 다음은 WB-DIFF-03 기본값 기대 교정과 집중 검사, 그 뒤 전체 재실행이다.
