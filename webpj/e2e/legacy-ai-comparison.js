// CPP1370의 구 AI 정책으로 현행 월드/Renderer를 대조하는 검사 전용 입력이다. 제품의 기본 AI는 바꾸지 않는다.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

// E1436 이전 원문의 다섯 AI 모듈만 보관하며 나머지 엔진/기존 CPP 오라클은 현행 그대로 사용한다.
const FILES = ['raw-ai-collectors.js', 'raw-ai-preparation.js', 'raw-campaign-session-ai-production.js', 'raw-campaign-session-ai-world.js', 'raw-ai-drop-actions.js'];
const FOLDER = path.join(__dirname, '..', 'tests', 'fixtures', 'legacy-ai-cpp1370');
const SOURCE_COMMIT = '67eb097bded6a27fc4d3d00e061835442d15d339';

// 원문 출처/정규화 해시를 먼저 검증한 다음 새 context의 정확히 다섯 요청에만 제공한다.
// 반환 browser는 runL3의 newContext 경계, assertLoaded는 검사 종료 뒤 실제 다섯 모듈 소비 확인이다.
function legacyAiComparison(browser) {
    const provenance = JSON.parse(fs.readFileSync(path.join(FOLDER, 'provenance.json'), 'utf8'));
    assert.equal(provenance.format, 'netstorm-cpp1370-legacy-ai-policy'); assert.equal(provenance.version, 1);
    assert.equal(provenance.sourceCommit, SOURCE_COMMIT); assert.equal(provenance.cpppjProduct, 1370);
    assert.deepEqual(provenance.files.map(file => file.name), FILES);
    const sources = new Map(), loaded = new Set();
    // Windows checkout의 CRLF만 정규화하고 의미 있는 원문 변경은 거부한다.
    for (const file of provenance.files) {
        const body = fs.readFileSync(path.join(FOLDER, file.name), 'utf8').replace(/\r\n/g, '\n');
        assert.equal(crypto.createHash('sha256').update(body).digest('hex'), file.sha256, file.name);
        sources.set('/core/' + file.name, body);
    }
    return {
        browser: { newContext: async options => {
            const context = await browser.newContext(options);
            await context.route('**/core/*.js', async route => {
                const name = new URL(route.request().url()).pathname, body = sources.get(name);
                if (body === undefined) { await route.continue(); return; }
                loaded.add(path.posix.basename(name));
                await route.fulfill({ status: 200, contentType: 'text/javascript; charset=utf-8', body });
            });
            return context;
        } },
        // 독립 CPP 기대값을 검사하면서 구 AI 입력이 실제로 사용되지 않은 혼합 실행도 거부한다.
        assertLoaded: () => assert.deepEqual([...loaded].sort(), [...FILES].sort()),
    };
}
module.exports = { legacyAiComparison };
