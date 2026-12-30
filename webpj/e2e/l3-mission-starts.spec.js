// L3 시작 상태 대조(전 미션): 31개 미션을 각각 시작해 5·30·120프레임의 Session 덤프를 cpppj 오라클의 정규화 해시(`tests/fixtures/cpppj/candidate-225553df/mission-starts/hashes.json`)와 비교한다.
// 해시 정의는 `tools/l3-mission-starts-collect.mjs` 의 `dumpHash` 와 같다(LF 정규화·`sp`·`player` 행 제외). 시작 시점의 슬롯 순서·객체 수·난수 같은 차이를 한 번에 잡는다.
// 미션마다 브라우저를 새로 열어 약 45초가 걸리므로 전체 실행은 약 25분이다: 옵트인으로, 환경 변수 `NETSTORM_L3_ALL=1` 일 때만 돈다(일부만 보려면 `NETSTORM_L3_ONLY=Tutorial2,bc7sun_bars76`).
// bc7sun_bars76의 로그인 중 보충 기한 예약을 고쳐 모든 미션에 같은 일치 조건을 적용한다. (2026-11-24 WB04-E1313)
const { test, expect } = require('@playwright/test');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { oracleFolder } = require('./l3-common');
const { passTitleScreens } = require('./start-screens');

// 오라클 해시 모음이다.
const HASHES = JSON.parse(fs.readFileSync(path.join(oracleFolder('mission-starts'), 'hashes.json'), 'utf8'));

// 덤프 문자열의 정규화 해시이다(`dumpHash` 와 같은 정의).
function dumpHash(text) {
  const kept = text.split(/\r?\n/).filter((line) => !(line.startsWith('sp\t') || line.startsWith('player\t')));
  return crypto.createHash('sha256').update(kept.join('\n'), 'utf8').digest('hex');
}

// 환경 변수로 지정한 검사 대상 미션 이름 목록이며 비면 전체다.
const only = (process.env.NETSTORM_L3_ONLY ?? '').split(',').map((value) => value.trim()).filter(Boolean);
// 기준 해시가 있는 미션 중 이번에 검사할 이름 목록이다.
const names = Object.keys(HASHES.missions).filter((name) => only.length === 0 || only.includes(name));

test.describe('전 미션 시작 상태', () => {
  test.skip(process.env.NETSTORM_L3_ALL !== '1' && only.length === 0, '옵트인(NETSTORM_L3_ALL=1 또는 NETSTORM_L3_ONLY=이름,...)');
  test('오라클이 모든 시작 프레임을 가진다', () => {
    expect(HASHES.cpppjCommit).toBe('225553df'); expect(HASHES.frames).toEqual([5, 30, 120]);
    expect(Object.keys(HASHES.missions).length).toBeGreaterThanOrEqual(31);
    // 모든 미션의 기준 해시가 같은 프레임 번호를 가졌는지 확인한다.
    for (const [name, frames] of Object.entries(HASHES.missions)) expect(Object.keys(frames).map(Number), name).toEqual(HASHES.frames);
  });
  // 대상 미션마다 시작 상태 덤프 검사를 만든다.
  for (const name of names) {
    test(`${name}: 시작 5·30·120프레임 덤프가 cpppj 와 같다`, async ({ browser }) => {
      test.setTimeout(240000);
      const context = await browser.newContext({ viewport: { width: 1024, height: 768 }, locale: 'en-US' }), page = await context.newPage();
      const errors = []; page.on('pageerror', (error) => errors.push(error.stack ?? error.message));
      await page.addInitScript(() => localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0 } })));
      await page.goto('/debug.html?fixed=25&aspect=4:3&title=1'); await passTitleScreens(page);
      await page.waitForFunction(() => window.netstorm?.state === 'clickToStart', null, { timeout: 60000 });
      await page.locator('canvas').click();
      await page.evaluate(() => window.netstorm._prepareCampaignAudio());
      // 시작 화면을 누른 뒤 메인 메뉴가 될 때까지 프레임을 하나씩 진행한다.
      while ((await page.evaluate(() => window.netstorm.state)) !== 'mainMenu') await page.evaluate(() => window.netstorm.stepFixedFrames(1));
      await page.evaluate(() => window.netstorm.stepFixedFrames(1));
      await page.evaluate((mission) => window.netstorm._beginCampaignFromDialog(mission), name);
      // 주 루프 프레임 번호 n(메뉴 1프레임 포함)을 1씩 올리며 지정 프레임마다 덤프를 해시한다.
      const actual = {};
      // 마지막 기준 프레임까지 진행하며 지정 프레임의 덤프 해시를 모은다.
      for (let n = 1; n <= HASHES.frames.at(-1); n += 1) {
        if (HASHES.frames.includes(n)) actual[n] = dumpHash(await page.evaluate(() => window.netstorm.sessionDump()));
        if (n < HASHES.frames.at(-1)) await page.evaluate(() => window.netstorm.stepFixedFrames(1));
      }
      await context.close();
      expect(errors).toEqual([]);
      // 기준 프레임마다 덤프 해시가 cpppj 값과 같은지 확인한다.
      for (const frame of HASHES.frames) expect(actual[frame], `${name} ${frame}프레임 덤프 해시`).toBe(HASHES.missions[name][frame]);
    });
  }
});
