// Native CoreData 저장을 현재 Client의 같은 Player/Core·난수·seed와 고정 stream에 연결한다.
import {writeFortCoreData,FORT_CORE_WRITE_ASSERTION} from '../../../webpj/www/core/raw-fort-core-write.js';
import {writeFortSp} from '../../../webpj/www/core/raw-fort-sp-write.js';
import {GameRandomSeed} from '../../../webpj/www/core/random.js';
import {NativeFortSnapshotStreams} from './native-fort-snapshot-streams.js';

// 현재 표시 장치에 원문의 Template.cpp 진단을 전달하고 정상 복귀를 허용한다.
function report(storage,reason) {
    if(reason===FORT_CORE_WRITE_ASSERTION.missingTemplate)storage.assertDisplay('tm','\\Ns\\O\\Template.cpp',reason);
    else if(reason===FORT_CORE_WRITE_ASSERTION.inMetamap)storage.assertDisplay('!inMetamapMode','\\Ns\\O\\Template.cpp',reason);
    else if(reason===FORT_CORE_WRITE_ASSERTION.wrongPlayer)storage.assertDisplay('getPlayerId() == myPlayerId()','\\Ns\\O\\Template.cpp',reason);
    else throw new Error('Native Fort CoreData의 미등록 진단');
}
// refresh는 같은 NativeFortCoreRefresh이며 unixSeconds는 실제 Client 시계다.자연 반환 때는 읽지 않는다.
export function writeNativeFortCoreData(client,templates,slot,refresh,unixSeconds,{streams=new NativeFortSnapshotStreams(templates)}={}) {
    slot>>>=0;const storage=client.surfaceStorage(),game=client.gameplayGlobals();
    const globals={metamap:()=>Number(Boolean(storage.ownerMode.challenge)),missionPost:()=>game.world.missionPost,editor:()=>game.world.editor,players:()=>client.coreDataGlobals().players,playerOwner:()=>game.player.battleOwner,
        seed:()=>{const random=client.randomGlobals();return{get value(){return random.fortCoreSeed;},set value(value){random.fortCoreSeed=value>>>0;}};}};
    writeFortCoreData(slot,globals,{manager:(selected)=>streams.manager(selected),assertion:(reason)=>report(storage,reason),create:(manager,name)=>streams.create(slot,manager,name),refresh:()=>refresh.refresh(),write:(token,bytes)=>streams.write(token,bytes),
        prepareRandom:()=>new GameRandomSeed(client.randomGlobals(),unixSeconds).reseed(),nextRandom:(limit)=>client.randomGlobals().game.next(limit),sp:(token,value)=>streams.access(token,(fields,memory)=>writeFortSp(fields,value,{nextRandom:(limit)=>client.randomGlobals().game.next(limit),stream:memory}))});
}
