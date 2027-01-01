// 현재CPP를독립실행한297입력과실제Session writer/reader를대조한다. 게임/GUI는실행하지않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import { loadFortCoreData, loadSessionFortCoreData } from '../../webpj/www/editor/fort-core-data-load.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';
import { ClientCoreDataGlobals } from '../../webpj/www/core/client-core-data-globals.js';
import { PlayerWorldState } from '../../webpj/www/core/raw-player-world.js';
import { samePointer } from '../../webpj/www/core/raw-player-core-data.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { fortSection } from '../../webpj/www/assets/fort.js';

// 관측파일과입력의원문SHA-256이며체크아웃줄바꿈만정규화한다.
const hash = (bytes) => crypto.createHash('sha256').update(bytes).digest('hex');
// 줄바꿈을 LF로 맞춘 관측 기대값 글이다.
const fixtureText = fs.readFileSync(new URL('./fixtures/core-data-load-cpp-20261202.tsv', import.meta.url), 'utf8').replace(/\r\n/gu, '\n');
// 관측 파일의 출처 메타데이터이다.
const metadata = JSON.parse(fs.readFileSync(new URL('./fixtures/core-data-load-cpp-20261202.tsv.json', import.meta.url), 'utf8'));
// 주석과 빈 줄을 뺀 기대값을 탭 칸으로 나눈 행 목록이다.
const rows = fixtureText.split('\n').filter((line) => line && !line.startsWith('#')).map((line) => line.split('\t'));
// 전체물리관측과현재MemStream DWORD만읽는다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 지정 위치의 DWORD를 읽는 함수이다.
const get = (bytes, at) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(at, true);
// 같은35섹션의논리Fort이며필요한stream만실제Template에쓴다.
const fort = () => ({ sections: Array.from({ length: 35 }, () => new Uint8Array(0)) });

// CPP관측기와같은원시입력·외부callback효과만구성한다. 기대출력은읽지않는다.
function devices(f) {
    const storage = new CampaignTemplateStorage(), slot = +f[5], installed = slot >= 1 && slot <= 8 ? slot : 1, minimum = +f[4] !== 0, mode = f[10], trace = [], payload = f[9] === '-' ? new Uint8Array(0) : Uint8Array.from(Buffer.from(f[9], 'hex'));
    storage.install(installed, fort(), 'core.fort'); const stream = storage.createSection(installed, 'CoreData'); storage.writeSection(stream, payload);
    const players = new Uint8Array(1620).fill(0xa5), shortCore = Uint8Array.of(21, 22, 23), player = new PlayerWorldState(), core = new ClientCoreDataGlobals(); core.players = players; core.select(player, 0, +f[6], 1); if (core.current === null) core.current = core.cached(); core.cached().set([10, 0, 244, 1, 8, 85, 102, 119, 136, 153]); core.active = 17;
    let seed = +f[7], depth = +f[8], meta = +f[3] !== 0, depthCalls = 0;
    const context = {
        missionPost: +f[1] !== 0, editor: +f[2], get metamap() { return meta; }, player, core, get loadingDepth() { return depth; }, set loadingDepth(value) { depth = value; },
        // 경계의현재값만바꾸며읽기·최소병합·무결성의기대값은계산하지않는다.
        depthChanged: (value) => { trace.push('L:' + value); depthCalls++; if (mode === 'depth-start-throw' && depthCalls === 1 || mode === 'depth-end-throw' && depthCalls === 2) throw new Error('depth'); },
        assertion: (expression, path, line) => { trace.push(`A:${path}:${line}:${expression}`); if (mode === 'assert-cache') core.current = core.cached(); if (mode === 'assert-throw') throw new Error('assert'); },
        refreshRank: () => { trace.push('rank'); if (mode === 'rank-cache') core.current = core.cached(); else if (mode === 'rank-short') core.current = shortCore; else if (mode === 'rank-meta0') meta = false; else if (mode === 'rank-seed') seed = 0x87650000; else if (mode === 'rank-throw') throw new Error('rank'); },
        seed: () => { trace.push('seed'); if (mode === 'seed-throw') throw new Error('seed'); return { get value() { return seed; }, set value(value) { seed = value; } }; },
        invalidData: () => { trace.push('invalid'); if (mode === 'invalid-cache') core.current = core.cached(); else if (mode === 'invalid-throw') throw new Error('invalid'); },
    };
    return { storage, slot, minimum, context, trace, run() { loadFortCoreData(storage, slot, minimum, context); }, state() { let position = 0, end = 0; storage.accessSection(stream, (fields) => { position = get(fields, 4); end = get(fields, 8); }); const pointer = samePointer(core.current, core.cached()) ? 2 : samePointer(core.current, shortCore) ? 3 : 1; return [seed, depth, core.active, player.battleOwner, player.templateOwner, player.playerKnown, pointer, position, end].join(','); }, raw() { return [hex(players), hex(core.cached()), hex(core.current)].join(':'); } };
}

test('현재CPP297관측의동일입력·Core/Player전체·현재9값·최소병합/실패trace가일치한다', () => {
    assert.equal(metadata.format, 'netstorm-elecpj-core-data-load-cpp-v1'); assert.equal(rows.length, 297); assert.equal(metadata.cases, rows.length); assert.equal(hash(fixtureText), metadata.fixtureSha256); assert.equal(hash(rows.map((row) => row.slice(0, 11).join('\t')).join('\n') + '\n'), metadata.inputsSha256);
    for (const row of rows) { // 첫11열로실행한뒤독립CPP의4출력열만대조한다.
        assert.equal(row.length, 15); const d = devices(row.slice(0, 11)); let status = 'N'; try { d.run(); } catch { status = 'E'; }
        assert.deepEqual([status, d.state(), d.raw(), d.trace.join(';') || '-'], row.slice(11), row[0]);
    }
});

test('편집/post 자연관문은slot/Template/Core/깊이장치를읽거나요구하지않는다', () => {
    const context = { missionPost: true, get editor() { throw new Error('post뒤editor조회'); }, get loadingDepth() { throw new Error('자연관문뒤깊이조회'); } };
    loadFortCoreData(null, 99, false, context); loadFortCoreData(null, 99, false, { missionPost: false, editor: 0xffffffff, get loadingDepth() { throw new Error('editor뒤깊이조회'); } });
});

test('실제Session writer의276BYTE를같은Core/seed에읽고변조시실제공유patch진단을갱신한다', () => {
    const random = new ClientRandomGlobals(); let ranks = 0; const o = campaignOwners({ randomGlobals: random, fortTechnologyUi: () => { ranks++; } });
    try {
        o.templateStorage.install(1, fort(), 'sample.fort'); o.coreDataGlobals.select(o.playerState, 0, 1, 1); o.globals.missionPost = false; const current = o.coreDataGlobals.current; current.set([0x34, 0x12, 0x78, 0x56, 42, 7, 255, 255, 255, 255]); random.fortCoreSeed = 0xabcd1234; o.writeFortCoreDataBody(1); const payload = Uint8Array.from(fortSection(o.templateStorage.template(1), 'CoreData')); assert.equal(payload.length, 276);
        current.fill(0); random.fortCoreSeed = 0xabcd0000; const game = random.game.state; o.priestState.regen.patch.writeSample(77); o.gameplayGlobals.patchDiagnostic().value = 0; loadSessionFortCoreData(o, 1);
        assert.deepEqual(current, payload.subarray(0, 10)); assert.equal(random.fortCoreSeed, 0xabcd1234); assert.equal(ranks, 1); assert.equal(o.gameplayGlobals.patchDiagnostic().value, 0); assert.equal(o.objectState.loadingDepth, 0); assert.equal(random.game.state, game); assert.equal(o.loaded, false);
        const corrupt = payload.slice(); corrupt[12] ^= 1; o.templateStorage.writeSection(o.templateStorage.createSection(1, 'CoreData'), corrupt); loadSessionFortCoreData(o, 1); assert.equal(current[4], 1); assert.equal(o.gameplayGlobals.patchDiagnostic().value, 77); assert.equal(ranks, 2); assert.equal(o.objectState.loadingDepth, 0);
        o.globals.editor = 1; delete o.services.randomGlobals; o.services.fortTechnologyUi = null; const seed = random.fortCoreSeed; loadSessionFortCoreData(o, 9); assert.equal(random.fortCoreSeed, seed); assert.equal(o.objectState.loadingDepth, 0);
    } finally { o.dispose(); }
});
