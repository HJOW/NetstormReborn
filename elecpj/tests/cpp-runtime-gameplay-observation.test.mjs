// 실제 Gameplay owner와 합성 입력으로 재생 관측의 누락·불일치 검출을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {dumpCppGameplayGlobals} from '../tools/cpp-gameplay-globals.mjs';
import {dumpCppGameplayOwners} from '../tools/cpp-gameplay-owners.mjs';
import {compareCppGameplayObservations} from '../tools/cpp-runtime-gameplay-observation.mjs';

test('재생 Gameplay 관측은 같은 시점의 두 원문을 비교하며 옛 입력을 유지한다', () => {
    const gameplay = new ClientGameplayGlobals(); // 테스트 전용 실제 저장소다.
    const base = dumpCppGameplayGlobals(gameplay), owners = dumpCppGameplayOwners(gameplay);
    const client = {gameplayGlobals: {begin: {text: base}}, gameplayOwners: {begin: {text: owners}}};
    assert.deepEqual(compareCppGameplayObservations(gameplay, client, 'begin'), []);
    assert.deepEqual(compareCppGameplayObservations(gameplay, {gameplayGlobals: null, gameplayOwners: null}, 'settled'), []);
    client.gameplayGlobals.begin.text = base.replace(/(gameplayAuthority\t)([01])/u, (_, prefix, value) => prefix + (value === '0' ? '1' : '0'));
    assert.deepEqual(compareCppGameplayObservations(gameplay, client, 'begin').map(value => value.name), ['gameplayGlobals']);
    client.gameplayGlobals.begin.text = base;
    client.gameplayOwners.begin.text = owners.replace('gameplayPlayer\t0', 'gameplayPlayer\t1');
    assert.deepEqual(compareCppGameplayObservations(gameplay, client, 'begin').map(value => value.name), ['gameplayOwners']);
    assert.throws(() => compareCppGameplayObservations(gameplay, client, 'settled'), /원문 누락/u);
    assert.throws(() => compareCppGameplayObservations(gameplay, client, 'other'), /시점 오류/u);
});
