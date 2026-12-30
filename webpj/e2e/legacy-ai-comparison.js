// CPP1370의 구 AI 정책으로 현행 월드/Renderer를 대조하는 검사 전용 입력이다. 제품의 기본 AI는 바꾸지 않는다.
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');

// 이전 원문(E1436 전)의 다섯 AI 모듈만 보관하며 나머지 엔진/기존 CPP 오라클은 현행 그대로 사용한다.
const FILES = ['raw-ai-collectors.js', 'raw-ai-preparation.js', 'raw-campaign-session-ai-production.js', 'raw-campaign-session-ai-world.js', 'raw-ai-drop-actions.js'];
// 구 AI 모듈 원문을 보관한 fixture 폴더 경로이다.
const FOLDER = path.join(__dirname, '..', 'tests', 'fixtures', 'legacy-ai-cpp1370');
// 보관한 AI 원문을 가져온 git 커밋 해시이다.
const SOURCE_COMMIT = '67eb097bded6a27fc4d3d00e061835442d15d339';
// CPP1370 뒤에 사용자가 정한 단가(썬 디스크 발사기200·스톤 타워300)를 넣은 두 TYPE 덮어쓰기다(E2827). 비교할 때만 목록에서 빼 원본 아카이브의 단가300·400을 읽게 한다.
// 빼지 않으면 배치 비용 합계(totals)가 달라지고 AI의 배치 선택과 난수도 함께 갈린다. (2026-12-26 E3027)
const LATER_TYPES = ['d/sunArcher.type', 'd/sunBlocker.type'];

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
        assertLoaded: () => { assert.deepEqual([...loaded].sort(), [...FILES].sort()); },
    };
}

// 비용 변경 전 자료를 대조하는 전용 문맥에서만 당시 단가를 선택한다. AI 정책은 각 검사에서 따로 정한다.
async function useOracleCosts(context) {
    let loaded = false;
    await context.route('**/data/manifest.json', async route => {
        const response = await route.fetch(), manifest = await response.json();
        const files = manifest.files.filter(file => !LATER_TYPES.includes(file.path));
        assert.equal(manifest.files.length - files.length, LATER_TYPES.length);
        await route.fulfill({ response, json: { ...manifest, files } });
        loaded = true;
    });
    // 자료가 캐시에 남아 현재 가격과 기준선 가격을 섞은 실행은 거부한다.
    return () => assert.ok(loaded, '기준선 단가가 적용된 자료 목록을 읽어야 한다.');
}

module.exports = { legacyAiComparison, useOracleCosts };
