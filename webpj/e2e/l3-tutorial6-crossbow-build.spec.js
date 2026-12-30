// Tutorial6 D의 크로스보우 건설을 E 안내까지 실제 입력으로 대조한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { loadOracle, oracleFolder, runL3 } = require('./l3-common');

// 특정 적 공격 목표를 시작하기 전까지의 독립 C++ 자료다. (WB04-E1346)
const ORACLE = oracleFolder('tutorial6-crossbow-build-l3');
// 비교 자료와 출처를 모두 소비하기 위한 파일 목록이다.
const FILES = ['steps.json', 'oracle.json', 'd5600.png', 'd5600.tsv', 'sidebar5640.png', 'crossbowcursor5690.png', 'e6100.png', 'e6100.tsv'];

// 생산 격자 선택·우클릭 회전·실제 배치·대기만으로 E 안내와 완공 객체를 확인한다.
test('L3 Tutorial6: 실제 크로스보우 건설과 E 바리케이드 안내가 cpppj와 같다', async ({ browser }) => {
  test.setTimeout(1500000);
  const { plan } = loadOracle(ORACLE);
  // 파일 부재로 검증 구간이 줄지 않도록 먼저 확인한다.
  for (const file of FILES) expect(fs.existsSync(path.join(ORACLE, file)), file).toBe(true);
  const { results } = await runL3({ browser, plan, oracleDir: ORACLE,
    // 실제 가격550을 치환해 D 안내의 줄/높이가 바뀐다. 영역 밖은0픽셀을 유지한다. (E1487)
    screenRegions: { d5600: [{ rect: [301, 242, 810, 526], pixels: 34518, reason: 'E1487 실제 크로스보우 가격 변수 치환에 따른 D 안내 줄 배치' }] },
    inspect: async (page, frame) => {
      if (frame === 5600) {
        // 마스킹한 UI의 실제 본문/TYPE 가격/지갑은 독립적으로 읽어 표시 내용도 검증한다.
        const shown = await page.evaluate(() => {
          // 같은 현재 앱의 실제 D 창과 TYPE140/소유자1만 읽는다.
          const app = window.netstorm;
          return { body: app._mainMenu.dialog.content.styleText, cost: app._surfaceStorage.types[140].cost, sp: app._campaignWorld.session().sp(1) };
        });
        expect(shown.cost).toBe(550); expect(shown.body).toContain('550 Storm Power'); expect(shown.body).not.toMatch(/crossbowcost/iu); expect(shown.sp).toBe(3900);
      }
      if (frame === 6100) {
        expect(await page.evaluate(() => window.netstorm._clientGuide.current().runtime.gate.stage)).toBe(0x45);
        // 독립 CPP e6100 지갑은 건설550 지출과 에어 쉽의 자연 납품 뒤3550이다.
        expect(await page.evaluate(() => window.netstorm._campaignWorld.session().sp(1))).toBe(3550);
        // 적 파괴/승리 단계로 넘어가지 않았는지 실제 진행 저장을 읽는다.
        const completed = await page.evaluate(() => {
          // 이 문서의 현재 진행 키/값 사본이다.
          const values = JSON.parse(localStorage.getItem('netstorm.progress') ?? '{}').values ?? {};
          return String(values.DoneTutorial6 ?? values.donetutorial6 ?? '') === '1';
        });
        expect(completed).toBe(false);
      }
    },
  });
  // 생산 미리보기와 구별해 실제 소유자1의 크로스보우(TYPE140)가 살아 있어야 한다.
  const rows = results['session-dump:e6100'].split(/\r?\n/).map((line) => line.split('\t'));
  expect(rows.filter((row) => row[0] === 'object' && row[2] === '140' && row[4] === '1' && Number(row[8]) > 0)).toHaveLength(1);
});
