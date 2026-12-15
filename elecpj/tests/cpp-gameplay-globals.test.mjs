import '../../webpj/tests/nan-exact.mjs';
// 관측기가 장기 소유자를 변경하지 않고 C++와 같은 순서/폭의 실제 비트를 읽는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { CLIENT_GAMEPLAY_FIELDS, ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { dumpCppGameplayGlobals, parseCppGameplayGlobals } from '../tools/cpp-gameplay-globals.mjs';

// 독립 C++ 초기값/명시 입력 두 관측과 수집 출처다.
const bytes = fs.readFileSync(new URL('./fixtures/gameplay-globals-cpp-20261215.tsv', import.meta.url)), metadata = JSON.parse(fs.readFileSync(new URL('./fixtures/gameplay-globals-cpp-20261215.tsv.json', import.meta.url), 'utf8'));
// 각 관측은 같은 별도 판번호를 가진 완전한 TSV다.
const snapshots = bytes.toString('utf8').split('netstorm_gameplay_globals\t1\n').slice(1).map(part => 'netstorm_gameplay_globals\t1\n' + part);

test('C++ 관측 getter 순서는 JS 공개22필드와 같고 프레임/상태 출력 안에 덧붙는다', () => {
    const source = fs.readFileSync(new URL('../tools/lan-scene-oracle/observed-gameplay.cpp', import.meta.url), 'utf8'), fields = source.split('fields{{')[1].split('}};')[0]; // C++ 실제 관측의 명시 getter만 선택한다.
    assert.deepEqual([...fields.matchAll(/gameplay\.(\w+)\(\)/gu)].map(match => match[1][0].toLowerCase() + match[1].slice(1)), CLIENT_GAMEPLAY_FIELDS.map(field => field.name));
    const cmake = fs.readFileSync(new URL('../tools/lan-scene-oracle/CMakeLists.txt', import.meta.url), 'utf8'); // 기존 Session 사건 관측 분기와 새 sidecar 조립을 함께 확인한다.
    assert.ok(cmake.includes('option(LAN_SCENE_RECORD_GAMEPLAY')); assert.ok(cmake.includes('DumpClientGlobals(client)+event+netstorm::observation::DumpObservedGameplay(*client.GameplayGlobals())'));
});

test('실제 C++ 초기/명시 입력 관측은 JS 현재 저장소와 원래 비트가 같다', () => {
    assert.equal(createHash('sha256').update(bytes).digest('hex'), metadata.sha256); assert.equal(metadata.observations, 2);
    const gameplay = new ClientGameplayGlobals(); // C++와 같은 실제 장기 데이터 소유자다.
    assert.equal(dumpCppGameplayGlobals(gameplay), snapshots[0]);
    for (const [index, field] of CLIENT_GAMEPLAY_FIELDS.entries()) { // 기대 출력 대신 C++ 프로브와 같은 구별 가능한 입력을 쓴다.
        const value = field.kind === 'i32' ? (0x81230000 + index) | 0 : 0x45670000 + index;
        if (field.kind === 'f32') gameplay[field.name]().bits = 0x3f800001;
        else gameplay[field.name]().value = value;
    }
    gameplay.authority().server = true; gameplay.authority().boss = false;
    const mana = gameplay.manaRanges(), deadlines = gameplay.priestTakenDeadlines(), options = gameplay.battleOptionsOwner(); // 같은 배열에 입력을 쓰고 관측 후 정체성도 확인한다.
    for (let index = 0; index < 4; index += 1) new DataView(mana.buffer).setUint32(index * 4, 0x3f800101 + index, true); // 반올림되지 않은 float 인접 비트다.
    for (let index = 0; index < 87; index += 1) options[index] = index * 7; // BYTE 경계를 넘는 명시 입력도 원래 폭으로 저장한다.
    for (let index = 0; index < 9; index += 1) new DataView(deadlines.buffer).setBigUint64(index * 8, 0x3ff0000000000001n + BigInt(index), true); // double 인접 비트다.
    const before = dumpCppGameplayGlobals(gameplay); // 반복 관측은 값/소유자를 바꾸지 않는다.
    assert.equal(before, snapshots[1]); assert.equal(dumpCppGameplayGlobals(gameplay), before);
    assert.equal(gameplay.manaRanges(), mana); assert.equal(gameplay.priestTakenDeadlines(), deadlines); assert.equal(gameplay.battleOptionsOwner(), options);
    assert.equal(gameplay.borrowed(), false); assert.equal(gameplay.terrainStamp().variants, null);
});

test('신호 NaN·음수0·64비트 기한을 손실 문자열이나 0으로 대체하지 않는다', () => {
    const gameplay = new ClientGameplayGlobals(), mana = new DataView(gameplay.manaRanges().buffer), deadlines = new DataView(gameplay.priestTakenDeadlines().buffer); // 실제 원시 물리에 직접 입력한다.
    gameplay.manaRadius().bits = 0x7f800001; mana.setUint32(0, 0x80000000, true); deadlines.setBigUint64(0, 0x7ff0000000000001n, true);
    const parsed = parseCppGameplayGlobals(dumpCppGameplayGlobals(gameplay)); // DataView 원시 읽기 결과다.
    assert.equal(parsed.gameplayFields[0], String(0x7f800001)); assert.equal(parsed.gameplayManaRanges[0], String(0x80000000)); assert.equal(parsed.gameplayPriestTaken[0], String(0x7ff0000000000001n));
    assert.equal(gameplay.manaRadius().bits, 0x7f800001); assert.equal(deadlines.getBigUint64(0, true), 0x7ff0000000000001n);
});

test('손상된 판번호·순서·열·개행·비트 폭을 조용히 정규화하지 않는다', () => {
    const text = snapshots[0]; // C++ 독립 관측을 변형해 거부 조건을 검사한다.
    for (const invalid of [text.replace('\t1\n', '\t2\n'), text.trimEnd(), text.replaceAll('\n', '\r\n'), text.replace('gameplayFields', 'wrong'), text.replace(/gameplayAuthority\t[01]/u, 'gameplayAuthority\t2'), text.replace('gameplayPriestTaken\t0', 'gameplayPriestTaken\t18446744073709551616'), text.replace('gameplayBattleOptions\t0', 'gameplayBattleOptions\t256'), text.replace('gameplayFields\t', 'gameplayFields\t4294967296\t'), text.replace('gameplayManaRanges\t', 'gameplayManaRanges\t-1\t')]) assert.throws(() => parseCppGameplayGlobals(invalid), /Gameplay 관측/u); // 잘못된 각 입력은 예외다.
    assert.throws(() => dumpCppGameplayGlobals({}), /실제 Client/u);
});
