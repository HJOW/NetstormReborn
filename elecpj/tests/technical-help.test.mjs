// Electron 기술 도움말의 언어와 입력 우선순위를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { technicalHelpBody, technicalHelpInput, openTechnicalHelp } from '../src/platform/technical-help.js';

test('기술 도움말은 지원 언어와 기본 언어에 로그 위치를 제공한다', () => {
    for (const language of ['english', 'korean', 'japanese', 'german', 'french', 'spanish']) { // 각 언어의 고정 본문과 닫기 단추를 확인한다.
        const body = technicalHelpBody(language); assert.match(body, /NetStorm 11\.01/u); assert.match(body, /\.netstorm\/logs/u); assert.match(body, /\$Button=.*Tell,Blank/u);
    }
    assert.equal(technicalHelpBody('unknown'), technicalHelpBody('english')); assert.equal(openTechnicalHelp(null), false);
});

test('기술 도움말 명령은 Guide와 Gump를 먼저 거치고 뗌에는 창을 열지 않는다', () => {
    let guide = false, gump = false, routes = 0; const app = { _clientGuide: { current: () => ({ runtime: { tutorial: { event: () => guide } } }) }, _clientGump: { input: () => ({ route: () => { routes += 1; return gump; } }) } };
    assert.equal(technicalHelpInput(app, { code: 0x02000048 }), null);
    guide = true; technicalHelpInput(app, { code: 0x02000049 })(); assert.equal(routes, 0);
    guide = false; gump = true; technicalHelpInput(app, { code: 0x02000049 })(); assert.equal(routes, 1);
    gump = false; technicalHelpInput(app, { code: 0x82000049 })(); assert.equal(routes, 2);
});
