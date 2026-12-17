// 실제 Client 전역 변경을 NSInfo 주소 조회가 소비 시점에 반영하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {ClientLanNsInfoGlobals} from '../src/network/client-lan-ns-info-globals.js';
import {readClientNsInfo} from '../src/editor/client-ns-info-read.js';

// 실제 Client 자산·화면·게임 전역과 현재 입력 상태를 같은 조회에 전달한다.
test('NSInfo 주소 조회는 같은 Client의 현재 필드와 팔레트를 읽는다', t => {
    const {app} = netstormEditorClientScene(t), ns = new ClientLanNsInfoGlobals();
    const button = {clickEvent: 0x0200002c}, title = {leftTagEvent: 0x02000025, rightTagEvent: 0x02000026};
    const read = address => readClientNsInfo(app, button, title, address);
    assert.throws(() => read(0x540421), /현재 Client 전역 누락/u); app._clientNsInfo = ns;
    ns.zone = 9; ns.serverSelection = -1; app._clientProductionGlobals.backgroundFrame = 3;
    assert.equal(read(0x5467b8), 9); assert.equal(read(0x54db4c), 0xffffffff); assert.equal(read(0x5ca924), 3);
    assert.equal(read(0x5411c8), app._gameAssets.find('fortGump').block + 70);
    assert.equal(read(0x5bec3c), app._clientPaletteScreen.colors().basic[8]);
    assert.equal(read(0x5accfc), app._clientPaletteScreen.colors().named[42].index);
    assert.equal(read(0x5c78cc), app._clientPaletteScreen.colors().named[57].index);
    assert.equal(read(0x54278c), title.leftTagEvent); assert.equal(read(0x542790), title.rightTagEvent); assert.equal(read(0x5427a8), button.clickEvent); // 원본 PE의 두 태그 전역
    app._clientLocal.metadataMode().value = 7; assert.equal(read(0x5c85c8), 7);
    ns.zone = 13; title.leftTagEvent = 44; app._clientProductionGlobals.backgroundFrame = 2;
    assert.equal(read(0x5467b8), 13); assert.equal(read(0x54278c), 44); assert.equal(read(0x5ca924), 2);
    assert.throws(() => read(0x5accfd), /미연결/u);
});
