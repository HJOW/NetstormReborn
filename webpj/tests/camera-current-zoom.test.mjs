// 카메라 배율은 같은 현재 64BYTE의 Q16 DWORD를 빌린다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {CameraView} from '../www/render/camera-view.js';
// 초기화·직접 변경·독립 snapshot에서 현재 물리를 각각 읽는다.
test('카메라 배율은 현재 Q16 DWORD를 읽는다',()=>{const view=new CameraView();assert.equal(view.zoom,0);view.initialize();assert.equal(view.zoom,65536);const copy=view.copy();view.data.setUint32(24,0x18000,true);assert.equal(view.zoom,0x18000);assert.equal(copy.zoom,65536);view.data.setUint32(24,0xffffffff,true);assert.equal(view.zoom,0xffffffff);});
