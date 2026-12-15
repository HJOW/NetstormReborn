// 실제 앱 주변음 프레임이 같은 장기 Client 상태를 사용하는지 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {Netstorm} from '../www/netstorm.js';

// 강제된 종류와 기한은 별도 임시 상태가 아닌 실제 LocalState에서 읽고 쓴다.
test('주변음 프레임은 장기 Client의 강제 종류와 기한을 사용한다',()=>{
    const app=new Netstorm();app._initializeClientRuntime(false);const ambient=app._clientLocal.ambientSound();
    ambient.kind=2;ambient.forced=1;ambient.deadline=0;app._gameClock={wallSeconds:()=>100};
    app._clientRandom={game:{next:()=>0}};app._surfaceStorage={updateAmbientWind:()=>{}};const sounds=[];
    app._clientSoundPlayer={playByName:(name)=>sounds.push(name)};app._runAmbientFrame();
    assert.deepEqual(sounds,['whale.wav']);assert.equal(ambient.kind,2);assert.equal(ambient.forced,1);
    assert.equal(ambient.deadline,220);assert.equal(app._clientLocal.activityEnd().value,220);
});
