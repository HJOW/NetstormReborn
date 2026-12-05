// NoWorld Native Basics의 TypeNames를 같은 현재 Template/State와 고정 반환 stream에 연결한다.
import {snapshotFortTypeNames,FORT_SNAPSHOT_ASSERTION} from '../../../webpj/www/core/raw-fort-snapshot-basics.js';
import {NativeFortSnapshotStreams,makeNativeFortTemplateState} from './native-fort-snapshot-streams.js';

// TypeNames의 원문 진단을 현재 Client 표시 장치에 전달하며 정상 복귀 뒤 다음 단계를 유지한다.
function report(storage,reason) {
    if(reason===FORT_SNAPSHOT_ASSERTION.missingNamesTemplate)storage.assertDisplay('tm','\\Ns\\O\\Template.cpp',0x24a);
    else if(reason===FORT_SNAPSHOT_ASSERTION.namesNotMine)storage.assertDisplay('isMine()','\\Ns\\O\\Template.cpp',0x24b);
    else if(reason===FORT_SNAPSHOT_ASSERTION.writeCapacity)storage.assertDisplay('pos+length <= alloc','c:\\ns\\o\\memstream.h',0x24);
    else throw new Error('Native Fort TypeNames의 미등록 진단');
}
// streams/state는 전체 Native snapshot이 이미 만든 같은 동기 호출 문맥도 빌릴 수 있다.
export function snapshotNativeFortTypeNames(client,templates,slot,{streams=new NativeFortSnapshotStreams(templates),state=makeNativeFortTemplateState(client,templates)}={}) {
    slot>>>=0;const storage=client.surfaceStorage(),game=client.gameplayGlobals(),count=storage.types.length|0;
    const hooks={manager:(selected)=>streams.manager(selected),assertion:(reason)=>report(storage,reason),create:(manager,name)=>streams.create(slot,manager,name),write:(token,bytes)=>streams.write(token,bytes),access:(token,operation)=>streams.access(token,operation),state:(selected)=>state.get(selected>>>0),
        typeName:(type)=>{if(type<0||type>=storage.types.length)throw new RangeError('Native Fort TypeNames의 현재 TYPE 물리 범위');return storage.types[type].name;}};
    // CPP 지역 count는 호출 초기에 고정하고 templateOwner는 원문의 const 참조처럼 현재 값을 읽는다.
    snapshotFortTypeNames(slot,{get templateOwner(){return game.player.templateOwner;},typeCount:count},hooks);
}
