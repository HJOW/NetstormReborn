// 같은 시점의 합성 TYPE 입력으로 재생 비교의 차이와 누락 처리를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {realCaptureAssets} from '../../webpj/tests/capture-assets-support.mjs';
import {dumpCppSurfaceTypes} from '../tools/cpp-surface-types.mjs';
import {compareCppSurfaceTypeObservations} from '../tools/cpp-runtime-surface-observation.mjs';

test('TYPE 재생 관측은 같은 시점의 모든 필드·표 크기를 비교한다', () => {
    const types = realCaptureAssets().types; // 제공 자산으로 작성한 TYPE을 합성 입력으로만 사용한다.
    const text = dumpCppSurfaceTypes(types), client = {surfaceTypes: {begin: {text}}};
    assert.deepEqual(compareCppSurfaceTypeObservations(types,client,'begin'),[]);
    assert.deepEqual(compareCppSurfaceTypeObservations(undefined,{surfaceTypes:null},'begin'),[]);
    const modified = types.slice(); modified[70] = {...modified[70],flags1:(modified[70].flags1 ^ 1) >>> 0}; // 단일 실제 필드 차이만 만든다.
    const differences = compareCppSurfaceTypeObservations(modified,client,'begin');
    assert.equal(differences.length,1); assert.equal(differences[0].row,70); assert.equal(differences[0].column,28);
    assert.equal(compareCppSurfaceTypeObservations(types.slice(0,187),client,'begin').length,1);
    assert.throws(() => compareCppSurfaceTypeObservations(types,client,'settled'),/원문 누락/u);
    assert.throws(() => compareCppSurfaceTypeObservations(types,client,'other'),/시점/u);
});
