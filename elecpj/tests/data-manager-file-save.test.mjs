// 실제 원본144입력의 manager/MarkStream/현재 전역·저장 장치 순서와 실패 반납을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { saveDataManagerFile } from '../../webpj/www/editor/raw-data-manager-file-save.js';

// 전체 물리와 지정 DWORD의 관측 장치다. 기대 결과를 제품 로직으로 만들지 않는다.
const hex = (bytes) => Buffer.from(bytes).toString('hex');
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 12바이트 위치부터 NUL 앞까지의 이름을 읽는 함수이다.
const nameOf = (bytes) => Buffer.from(bytes.subarray(12, bytes.indexOf(0, 12))).toString('latin1');
// 12바이트 위치에 NUL로 끝나는 이름을 쓰는 함수이다.
const setName = (bytes, name) => bytes.set(Buffer.from(name + '\0'), 12);

test('원본144행의 현재 저장/숨김 관문·두 이름·포인터/길이 캡처·전체 물리·효과 순서가 같다', () => {
    const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/datamanager-file-save-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')); assert.equal(rows.length, 144);
    for (const line of rows) { // 입력 네 값만 장치에 공급하고 원본의 출력 열과 전체를 비교한다.
        const row = line.split('\t'), [readOnly, owner, hidden, variant] = row[0].split(',').map(Number), manager = new Uint8Array(64).fill(0xa7), state = { readOnlyForts: readOnly, localOwner: owner, hiddenPlayers: new Uint8Array(9) }, snapshot = new Uint8Array(20), trace = []; let active, names = 0;
        state.hiddenPlayers[owner] = hidden; put(manager, 0, 0x1100100); setName(manager, 'unit.fort');
        const capture = () => snapshot.set(active);
        const hooks = {
            image: (source, stream) => { assert.equal(source, manager); active = stream; trace.push('S:' + hex(stream)); put(stream, 0, variant === 1 ? 0 : 0x1101000); put(stream, 4, 0); put(stream, 8, variant === 7 ? 0xffffffff : 17); put(stream, 12, 0x8000); put(stream, 16, 0x12345678); if (variant === 2) state.readOnlyForts = Number(!state.readOnlyForts); if (variant === 3) { state.localOwner = (state.localOwner + 1) % 9; state.hiddenPlayers[state.localOwner] = Number(!hidden); } capture(); },
            fileName: (source) => { names++; trace.push('N:' + nameOf(source)); if (variant === 6 && names === 2) { put(active, 0, 0x1102000); put(active, 8, 55); } capture(); return nameOf(source); },
            permissions: (name, mode) => { trace.push(`C:${name}:${mode}`); if (variant === 4) { setName(manager, 'changed.fort'); state.readOnlyForts = 1; state.localOwner = 4; state.hiddenPlayers.fill(0xff); } if (variant === 5) { put(active, 0, 0x1102000); put(active, 8, 33); } capture(); },
            write: (name, pointer, length) => { trace.push(`W:${name}:${pointer}:${length}`); capture(); }, release: (pointer) => { trace.push('F:' + pointer); capture(); },
        };
        saveDataManagerFile(manager, state, hooks); assert.equal(hex(manager), row[1]); assert.equal(hex(snapshot), row[2]); assert.equal(state.readOnlyForts, Number(row[3])); assert.equal(state.localOwner, Number(row[4])); assert.equal(hex(state.hiddenPlayers), row[5]); assert.equal(trace.join(';'), row[6]);
    }
});

test('억제 경로도 이미지/반납을 수행하고 이미지/쓰기/반납 실패에서 중복 반납하지 않는다', () => {
    const manager = new Uint8Array(64), state = { readOnlyForts: 1, localOwner: 999, hiddenPlayers: new Uint8Array(9) }; let releases = 0;
    const hooks = {}; assert.throws(() => saveDataManagerFile(manager, state, hooks), /image/u);
    hooks.image = (_manager, stream) => put(stream, 0, 0x1101000); hooks.release = (pointer) => { assert.equal(pointer, 0x1101000); releases++; }; saveDataManagerFile(manager, state, hooks); assert.equal(releases, 1);
    state.readOnlyForts = 0; assert.throws(() => saveDataManagerFile(manager, state, hooks), /인덱스/u); assert.equal(releases, 2); state.localOwner = 1;
    hooks.fileName = () => 'working.fort'; hooks.permissions = (_name, mode) => assert.equal(mode, 0x180); hooks.write = () => { throw new Error('write-stop'); }; assert.throws(() => saveDataManagerFile(manager, state, hooks), /write-stop/u); assert.equal(releases, 3);
    hooks.image = (_manager, stream) => { put(stream, 0, 0x1101000); throw new Error('image-stop'); }; assert.throws(() => saveDataManagerFile(manager, state, hooks), /image-stop/u); assert.equal(releases, 4);
    hooks.release = () => { releases++; throw new Error('release-stop'); }; assert.throws(() => saveDataManagerFile(manager, state, hooks), /release-stop/u); assert.equal(releases, 5);
});
