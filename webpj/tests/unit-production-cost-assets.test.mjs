// 공통 TYPE의 생산 단가가 공개 자산과 실제 Client 로더에 그대로 전달되는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { GameFiles } from '../www/assets/game-files.js';
import { TaffArchive } from '../www/assets/taff.js';
import { loadClientWorldAssets } from '../www/core/client-world-assets.js';
import { readData, readDataMap, REPO_ROOT } from './helpers.mjs';

// 메뉴 필수 묶음과 바이트/해시가 원천 자료를 보존해야 별도 배포에서도 같은 가격을 읽는다.
test('생산 비용: 공통 일반 TYPE 두 개를 메뉴 필수 자산으로 배포한다', () => {
    const manifest = JSON.parse(new TextDecoder().decode(readData('manifest.json')));
    // 두 파일 모두 공통 자료와 공개 자료를 비교하여 이중 가격표를 허용하지 않는다.
    for (const name of ['sunArcher', 'sunBlocker']) {
        const relative = `d/${name}.type`, bytes = readData(relative);
        const entry = manifest.files.find(item => item.path === relative);
        assert.ok(entry); assert.equal(entry.bundle, 'menu');
        assert.equal(entry.source, `assets/game-data/${relative}`);
        assert.deepEqual(bytes, new Uint8Array(fs.readFileSync(path.join(REPO_ROOT, entry.source))));
        assert.equal(entry.size, bytes.length);
        assert.equal(entry.sha256, createHash('sha256').update(bytes).digest('hex'));
    }
});

// 일반 파일 우선 VFS를 실제 Client GameAssets까지 통과시켜 가격 외 속성과 모든 다른 TYPE를 보존한다.
test('생산 비용: 실제 Client TYPE는200/300이고 아카이브와 다른 유닛은 보존된다', () => {
    const archive = new TaffArchive(readData('netstorm.tarc'));
    const original = loadClientWorldAssets(new GameFiles({ loose: readDataMap(['d/_shapes.shp', 'd/GIFCLOUD.COL']), archives: [archive] }));
    const current = loadClientWorldAssets(new GameFiles({ loose: readDataMap(['d/_shapes.shp', 'd/GIFCLOUD.COL', 'd/sunArcher.type', 'd/sunBlocker.type']), archives: [archive] }));
    assert.equal(original.loadedTypeRecords[71].cost, 300); assert.equal(original.loadedTypeRecords[78].cost, 400);
    assert.equal(current.loadedTypeRecords[71].cost, 200); assert.equal(current.loadedTypeRecords[78].cost, 300);
    // 공통 TYPE의 유일한 변경은 두 cost이며 프레임·능력치·다른 유닛 가격은 변하지 않는다.
    for (let index = 0; index < current.loadedTypeRecords.length; index += 1) {
        const expected = { ...original.loadedTypeRecords[index] };
        if (index === 71) expected.cost = 200;
        if (index === 78) expected.cost = 300;
        assert.deepEqual(current.loadedTypeRecords[index], expected, `TYPE ${index}`);
    }
});
