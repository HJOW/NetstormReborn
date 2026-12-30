// L3 대조(Tutorial3): cpppj 오라클과 같은 입력 단계표(`tests/fixtures/cpppj/candidate-225553df/tutorial3-l3/steps.json`)를 고정 시각 웹에 적용해 체크포인트의 논리 화면과 Session 덤프를 비교한다.
// 적용·비교 본문은 `e2e/l3-common.js` 이다(Tutorial1·2 와 같은 입력 프레임 규칙). Tutorial3은 원본 전 구간 자료를 보존하되 실제 재생은 A~E3000의 건설·생산까지만 대조한다. 적 섬 발사기 배치·공격·포획·승리 suffix는 사용자 직접 확인 범위다. (2026-11-24 WB04-E1309~E1333 확장)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { oracleFolder, loadOracle, runL3 } = require('./l3-common');

// 오라클 폴더이다.
const ORACLE = oracleFolder('tutorial3-l3');

// 마나 그림 보충/별칭 교정으로 바뀌는 안내·생산 메뉴만 사각형과 정확한 픽셀 수로 구별한다. (E1336)
const SCREEN_REGIONS = {
  a160: [{ rect: [334, 262, 777, 507], pixels: 13359, reason: 'E1336 자원 안내의 마나 그림 별칭 교정·줄 배치' }],
  c2224: [{ rect: [678, 302, 902, 406], pixels: 7402, reason: 'E1336 발사기 생산 슬롯 그림 보충·팝업 폭' }],
  d2384: [{ rect: [678, 302, 885, 406], pixels: 5631, reason: 'E1336 제네레이터 생산 슬롯 그림 보충·팝업 폭' }],
};

// 덤프와 화면 체크포인트 목록이다(a100~f3460 + f3620 두 번째 발사기·g4160 단계 G 안내 창·g4185 Drop Storm Crystal 메뉴·g5120 골렘 다리 이동·g5140 골렘 선택·h6200 미션 완료). (2026-11-24 WB04-E1333)
const EXPECTED_FILES = [
  'a100.tsv', 'a100.png', 'a160.png', 'a240.tsv', 'a240.png',
  'b340.tsv', 'b340.png', 'b900.tsv', 'b900.png', 'b1200.tsv', 'b1200.png',
  'b1600.tsv', 'b1600.png', 'b1640.png', 'b1700.tsv', 'b1700.png',
  'b1950.tsv', 'b1950.png', 'c2160.tsv', 'c2160.png', 'c2200.tsv', 'c2200.png',
  'c2214.png', 'c2224.png', 'd2280.tsv', 'd2280.png', 'd2320.png', 'd2360.tsv', 'd2360.png',
  'd2384.png', 'e2435.tsv', 'e2435.png', 'e2460.png', 'e2510.tsv', 'e2510.png',
  'e3000.tsv', 'e3000.png', 'e3240.png', 'f3420.tsv', 'f3420.png', 'f3460.tsv', 'f3460.png',
  'f3620.png', 'g4160.tsv', 'g4160.png', 'g4185.png', 'g5120.tsv', 'g5120.png', 'g5140.png', 'h6200.tsv', 'h6200.png',
];
// cpppj 오라클과 대조할 Session 덤프 체크포인트 이름 목록이다.
const EXPECTED_DUMPS = [
  'a100', 'a240', 'b340', 'b900', 'b1200', 'b1600', 'b1700', 'b1950', 'c2160', 'c2200',
  'd2280', 'd2360', 'e2435', 'e2510', 'e3000', 'f3420', 'f3460',
  'g4160', 'g5120', 'h6200',
];
// 화면을 대조할 체크포인트 이름 목록이다.
const EXPECTED_SNAPSHOTS = [
  'a100', 'a160', 'a240', 'b340', 'b900', 'b1200', 'b1600', 'b1640', 'b1700', 'b1950', 'c2160', 'c2200',
  'c2214', 'c2224', 'd2280', 'd2320', 'd2360', 'd2384', 'e2435', 'e2460', 'e2510', 'e3000', 'e3240', 'f3420', 'f3460',
  'f3620', 'g4160', 'g4185', 'g5120', 'g5140', 'h6200',
];

// 적 섬 무기 배치3150 이후의 공격/포획·승리는 실행하지 않고 원본 자료는 읽기 전용으로 확인한다.
test('L3 Tutorial3: 단계 A~E3000 건설·생산 허용 구간의 화면과 덤프가 cpppj와 같다', async ({ browser }) => {
  test.setTimeout(900000);
  const { plan } = loadOracle(ORACLE);
  expect(plan.mission).toBe('Tutorial3');
  // 원래 전체 자료의 누락을 검사하되 후반 입력을 게임으로 보내지 않는다.
  for (const file of EXPECTED_FILES) expect(fs.existsSync(path.join(ORACLE, file)), file).toBe(true);
  expect(plan.steps.filter(([, op]) => op === 'session-dump').map(([, , label]) => label)).toEqual(EXPECTED_DUMPS);
  expect(plan.steps.filter(([, op]) => op === 'snapshot').map(([, , label]) => label)).toEqual(EXPECTED_SNAPSHOTS);
  // 에너지 연결까지의 입력만 전달한다. 사제 포획/승리나 다음 튜토리얼 해제 판정은 조회하지 않는다.
  const allowedPlan = { ...plan, steps: plan.steps.filter(([frame]) => frame <= 3000) };
  await runL3({ browser, plan: allowedPlan, oracleDir: ORACLE, batchIdleFrames: true, screenRegions: SCREEN_REGIONS,
    // 허용 구간이 포획/승리 진행 저장으로 넘어가지 않았는지만 읽는다.
    inspect: async (page, frame) => {
      if (frame !== 3000) return;
      // 현재 튜토리얼의 완료 키가 승리 값1인지 나타내는 조회 결과다.
      const completed = await page.evaluate(() => {
        // 이 브라우저 문서의 진행 저장에서 현재 키/값 사본만 읽는다.
        const values = JSON.parse(localStorage.getItem('netstorm.progress') ?? '{}').values ?? {};
        return String(values.DoneTutorial3 ?? values.donetutorial3 ?? '') === '1';
      });
      expect(completed).toBe(false);
    },
  });
});
