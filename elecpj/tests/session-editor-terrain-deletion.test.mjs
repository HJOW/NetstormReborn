// 실제 보호 TEST01 checkpoint에서 지형 강제 선택/가상 삭제와 같은 표면 장부를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { editorCheckpointScene } from './editor-session-support.mjs';

test('실제 편집 지형의 삭제는 같은 World에서 슬롯을 제거하고 원본 파일을 보존한다', (t) => {
    const s = editorCheckpointScene(t, 'existing');
    try {
        s.checkpoint.install(s.effects, { value: 0 }, s.files);
        const owner = s.owner, core = owner.core, before = s.files.read(s.file).slice(), candidates = owner.world.objects().filter(({ object }) => object.type === 97);
        assert.ok(candidates.length > 0);
        const target = candidates[0], raw = core.pool.slot(target.sid), table = new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true);
        assert.equal(table, 0x501dd0); // 실제 일반 지형은 공통 자산 VT다. 섬 받침 TYPE94와 구별한다.
        assert.equal(owner.world.destroy(target.sid, 0), true);
        assert.ok(core.pool.physical(target.sid)[11] & 1);
        assert.equal(owner.world.objects().some(({ sid }) => sid === target.sid), false);
        assert.equal(owner.world.objects().filter(({ object }) => object.type === 97).length, candidates.length - 1);
        assert.deepEqual(s.files.read(s.file), before);
    } finally { s.session.dispose(); }
});
