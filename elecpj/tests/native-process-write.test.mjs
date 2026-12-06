// 현재 Native dispatcher를 실제 CPP 공개1152사례의 전체 버퍼/필드·로그와 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { createHash } from 'node:crypto';
import { nativeProcessWriteScene, nativeProcessWriteState, prepareNativeProcessWrite, customizeNativeProcessHeaders } from './native-process-write-support.mjs';
// 초안 관측 경로는 명시했을 때만 사용하며 기본값은 고정 Git 자료다.
const file = process.env.NETSTORM_NATIVE_PROCESS_WRITE_FIXTURE ?? new URL('./fixtures/native-process-write-cpp-20261206.tsv.gz', import.meta.url), packed = fs.readFileSync(file), raw = String(file).endsWith('.gz') ? gunzipSync(packed) : packed, rows = raw.toString('utf8').trimEnd().split('\n').map(line => line.split('\t'));
// 고정 자료는 압축본과 원문 둘 다 출처 JSON의 SHA/행 수로 검증한다.
test('CPP 파생 writer 관측 자료의 압축/원문 SHA와 행 수가 고정 출처와 같다', () => { const metadata = JSON.parse(fs.readFileSync(typeof file === 'string' ? file + '.json' : new URL(file.href + '.json'), 'utf8')); assert.equal(createHash('sha256').update(packed).digest('hex'), metadata.sha256); assert.equal(createHash('sha256').update(raw).digest('hex'), metadata.rawSha256); assert.equal(raw.length, metadata.rawBytes); assert.equal(rows.length, metadata.rows); });
// 전체 독립 입력은 CPP와 같은 두 현재 머리 구간으로 진행한다.
test('Native ProcessForm 실제 파생은 CPP의 현재 헤더/force DWORD·전체 출력/부분 실패/필드/로그와 같다', () => {
    const scene = nativeProcessWriteScene(); let customized = false;
    try {
        // 새 실제 파생과 현재 같은 장기 owner를 사용하며 다른 본문/성공값으로 바꾸지 않는다.
        for (const [, name, custom, changed, force, length, expectedSize, expectedError, expectedTrace, expectedState, expectedBuffer] of rows) { if (Number(custom) && !customized) { customizeNativeProcessHeaders(scene.storage.gameAux); customized = true; } const process = scene.make(name), buffer = new Uint8Array(Number(length)).fill(0xa5); prepareNativeProcessWrite(process); scene.clearTrace(); let size = -99, error = ''; try { size = scene.storage.serializeProcessForm(process, buffer, Boolean(Number(changed)), Number(force)); } catch (cause) { error = expectedError === 'range' && cause instanceof RangeError ? 'range' : cause.message; } const label = [name, custom, changed, force, length].join('/'); assert.deepEqual([size, error || '-', scene.trace(), nativeProcessWriteState(process), Buffer.from(buffer).toString('hex') || '-'], [Number(expectedSize), expectedError, expectedTrace, expectedState, expectedBuffer], label); }
    } finally { scene.dispose(); }
});
