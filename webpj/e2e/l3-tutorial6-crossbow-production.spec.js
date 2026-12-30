// Tutorial6 C의 실제 워크샾 업그레이드·크로스보우 생산 등록을 독립 오라클과 대조한다.
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const { loadOracle, oracleFolder, runL3 } = require('./l3-common');

// C 안내부터 D 안내까지 공격 없이 진행한 원본 입력과 관측 자료다. (WB04-E1345)
const ORACLE = oracleFolder('tutorial6-crossbow-production-l3');
// 출처·화면·덤프를 빠짐없이 소비하도록 필요한 파일을 열거한다.
const FILES = ['steps.json', 'oracle.json', 'c4300.png', 'c4300.tsv', 'workshop4370.png', 'upgrade4390.png', 'upgraded5000.png', 'upgraded5000.tsv', 'knowledge5530.png', 'd5600.png', 'd5600.tsv'];
// 독립 CPP 덤프의 소유자1 금액이다. owner0의 환경 의존 입력과 구별한다.
const EXPECTED_SP = { 4300: 4700, 5000: 3900, 5600: 3900 };

// 실제 업그레이드 비용을 지불하고 생산 메뉴에 크로스보우를 등록하면 D 안내가 열려야 한다.
test('L3 Tutorial6: 워크샾 업그레이드와 크로스보우 생산 등록이 cpppj와 같다', async ({ browser }) => {
  test.setTimeout(1500000);
  const { plan } = loadOracle(ORACLE);
  // 누락된 비교 자료를 조용히 건너뛰지 않게 사전에 확인한다.
  for (const file of FILES) expect(fs.existsSync(path.join(ORACLE, file)), file).toBe(true);
  await runL3({ browser, plan, oracleDir: ORACLE,
    // 건설 프로필0으로 upgrade4390은 CPP와0픽셀 비교한다. 옛 네 입자 예외는 제거했다. (E1385)
    screenRegions: {
      // 마나 그림 보충으로 생산 슬롯 그림과 팝업 폭이 달라지는 범위다. (E1336)
      knowledge5530: [{ rect: [548, 347, 755, 451], pixels: 5632, reason: 'E1336 마나 그림 보충에 따른 생산 슬롯 그림·팝업 폭 변경' }],
      // 실제 가격550의 표시를 별도 본문/TYPE 조회와 함께 확인한다.
      d5600: [{ rect: [301, 242, 810, 526], pixels: 34518, reason: 'E1487 실제 크로스보우 가격 변수 치환에 따른 D 안내 줄 배치' }],
    },
    inspect: async (page, frame) => {
      // 조회만으로 실제 게임 관문의 C→D 전환을 확인한다.
      if (frame === 4300 || frame === 5600) expect(await page.evaluate(() => window.netstorm._clientGuide.current().runtime.gate.stage)).toBe(frame === 4300 ? 0x43 : 0x44);
      if (Object.hasOwn(EXPECTED_SP, frame)) expect(await page.evaluate(() => window.netstorm._campaignWorld.session().sp(1))).toBe(EXPECTED_SP[frame]);
      // 건설 인접 입력0이 실제 네 픽셀에 적용됐는지 확인한다. (E1385에서 도입)
      if (frame === 4390) expect(await page.evaluate(() => [[302, 386], [307, 421], [287, 443], [388, 444]].map(([x, y]) => window.netstorm._surface.pixels[y * 1024 + x]))).toEqual([0, 0, 0, 0]);
      if (frame === 5600) {
        // 실제 표시 창 본문과 같은 현재 TYPE 비용을 읽으며 대본을 다시 치환해 결과를 합성하지 않는다.
        const shown = await page.evaluate(() => {
          // 현재 앱의 D 창과 TYPE140 비용만 빌린다.
          const app = window.netstorm;
          return { body: app._mainMenu.dialog.content.styleText, cost: app._surfaceStorage.types[140].cost };
        });
        expect(shown.cost).toBe(550); expect(shown.body).toContain('550 Storm Power'); expect(shown.body).not.toMatch(/crossbowcost/iu);
        // 허용 구간 끝에서 승리 진행 저장이 없는지 확인한다.
        const completed = await page.evaluate(() => {
          // 현재 진행 키/값을 읽기 전용으로 가져온 사본이다.
          const values = JSON.parse(localStorage.getItem('netstorm.progress') ?? '{}').values ?? {};
          return String(values.DoneTutorial6 ?? values.donetutorial6 ?? '') === '1';
        });
        expect(completed).toBe(false);
      }
    },
  });
});
