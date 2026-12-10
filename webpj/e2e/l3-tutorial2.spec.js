// L3 대조(Tutorial2): cpppj 오라클과 같은 입력 단계표(`tests/fixtures/cpppj/candidate-225553df/tutorial2-l3/steps.json`)를 고정 시각 웹에 적용해 체크포인트의 논리 화면과 Session 덤프를 비교한다.
// 적용·비교 본문은 Tutorial1 과 같은 `e2e/l3-common.js` 이다(입력 프레임 규칙도 같다). Tutorial2 는 건설·생산(신전·워크샾·발사기)을 다룬다. (2026-11-24 WB04-E1305)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { oracleFolder, loadOracle, runL3 } = require('./l3-common');

// 오라클 폴더이다.
const ORACLE = oracleFolder('tutorial2-l3');

// E1336의 마나 그림 보충/별칭 교정으로 바뀌는 안내·생산 메뉴 영역과 정확한 차이 수다. 영역 밖은0픽셀을 요구한다.
const SCREEN_REGIONS = {
  c2600: [{ rect: [311, 241, 800, 528], pixels: 14351, reason: 'E1336 Production 안내의 마나 그림 보충·줄 배치' }],
  k2730: [{ rect: [768, 297, 992, 401], pixels: 7402, reason: 'E1336 발사기 생산 슬롯 그림 보충·팝업 폭' }],
  c3700: [{ rect: [283, 238, 828, 531], pixels: 36309, reason: 'E1336 Energy Part1 안내의 마나 그림 별칭 교정·줄 배치' }],
  c4200: [{ rect: [294, 220, 817, 549], pixels: 75419, reason: 'E1336 Energy Part3 안내의 마나 그림 별칭 교정·줄 배치' }],
};

// 건설·생산4900프레임까지만 실행하며 회수/승리 suffix는 사용자 직접 확인으로 남긴다.
test('L3 Tutorial2: 건설·생산 허용 구간4900프레임의 화면과 덤프가 cpppj와 같다', async ({ browser }) => {
  test.setTimeout(900000);
  const { plan } = loadOracle(ORACLE);
  expect(plan.mission).toBe('Tutorial2');
  // 단계표의 체크포인트 이름마다 오라클의 덤프·화면 파일이 있어야 한다(덤프 c400·c1200·c1520·c2600·c2800·c3400·c3700·c4200·c4800·c4900·c5100·c5400, 화면 m190·m210·m230·g270·c400·c1200·w1360·w1460·c1520·c2600·k2710·k2730·c2800·t3000·c3400·e3500·p3580·c3700·e3960·c4200·p4340·p4400·c4800·c4900·s5000·c5100·c5400).
  for (const file of ['m190.png', 'm210.png', 'm230.png', 'g270.png', 'c400.tsv', 'c400.png', 'c1200.tsv', 'c1200.png', 'w1360.png', 'w1460.png', 'c1520.tsv', 'c1520.png', 'c2600.tsv', 'c2600.png', 'k2710.png', 'k2730.png', 'c2800.tsv', 'c2800.png', 't3000.png', 'c3400.tsv', 'c3400.png', 'e3500.png', 'p3580.png', 'c3700.tsv', 'c3700.png', 'e3960.png', 'c4200.tsv', 'c4200.png', 'p4340.png', 'p4400.png', 'c4800.tsv', 'c4800.png', 'c4900.tsv', 'c4900.png', 's5000.png', 'c5100.tsv', 'c5100.png', 'c5400.tsv', 'c5400.png']) expect(fs.existsSync(path.join(ORACLE, file)), file).toBe(true);
  expect(plan.steps.filter(([, op]) => op === 'session-dump').map(([, , label]) => label)).toEqual(['c400', 'c1200', 'c1520', 'c2600', 'c2800', 'c3400', 'c3700', 'c4200', 'c4800', 'c4900', 'c5100', 'c5400']);
  expect(plan.steps.filter(([, op]) => op === 'snapshot').map(([, , label]) => label)).toEqual(['m190', 'm210', 'm230', 'g270', 'c400', 'c1200', 'w1360', 'w1460', 'c1520', 'c2600', 'k2710', 'k2730', 'c2800', 't3000', 'c3400', 'e3500', 'p3580', 'c3700', 'e3960', 'c4200', 'p4340', 'p4400', 'c4800', 'c4900', 's5000', 'c5100', 'c5400']);
  // 원본 단계표/기대 자료는 보존하고 승리를 재현할 수 있는5010 이후 입력을 전달하지 않는다.
  const allowedPlan = { ...plan, steps: plan.steps.filter(([frame]) => frame <= 4900) };
  await runL3({ browser, plan: allowedPlan, oracleDir: ORACLE, batchIdleFrames: true, screenRegions: SCREEN_REGIONS,
    // 허용 구간 끝에서 승리 진행 저장이 생기지 않았는지도 읽기 전용으로 확인한다.
    inspect: async (page, frame) => {
      if (frame !== 4900) return;
      // 현재 튜토리얼의 완료 키가 승리 값1인지 나타내는 조회 결과다.
      const completed = await page.evaluate(() => {
        // 이 브라우저 문서의 진행 저장에서 현재 키/값 사본만 읽는다.
        const values = JSON.parse(localStorage.getItem('netstorm.progress') ?? '{}').values ?? {};
        return String(values.DoneTutorial2 ?? values.donetutorial2 ?? '') === '1';
      });
      expect(completed).toBe(false);
    },
  });
});
