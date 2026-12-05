// NoWorld Native Deck 저장 부모를 같은 현재 장기 블록과 고정 반환 stream에 연결한다.
import {snapshotFortDeck,FORT_SNAPSHOT_ASSERTION} from '../../../webpj/www/core/raw-fort-snapshot-basics.js';
import {NativeFortSnapshotStreams} from './native-fort-snapshot-streams.js';

// 현재 Client의 중앙 진단으로 원문 표현식/파일/줄을 전달하며 정상 복귀를 허용한다.
function report(storage,reason) {
    if(reason===FORT_SNAPSHOT_ASSERTION.missingDeckTemplate)storage.assertDisplay('tm','\\Ns\\O\\Template.cpp',0x4c4);
    else if(reason===FORT_SNAPSHOT_ASSERTION.writeCapacity)storage.assertDisplay('pos+length <= alloc','c:\\ns\\o\\memstream.h',0x24);
    else throw new Error('Native Fort Deck 저장의 미등록 진단');
}
// deck은 같은 Player/금지표를 빌린 NativeFortProductionDeck이며 전체 저장은 같은 streams도 제공한다.
export function snapshotNativeFortDeck(client,templates,slot,deck,{streams=new NativeFortSnapshotStreams(templates)}={}) {
    slot>>>=0;const storage=client.surfaceStorage();
    snapshotFortDeck(slot,{manager:(selected)=>streams.manager(selected),assertion:(reason)=>report(storage,reason),refreshDeck:(owner)=>deck.refresh(owner),getDeck:(owner)=>deck.get(owner),deck:(token)=>deck.bytes(token),
        create:(manager,name)=>streams.create(slot,manager,name),write:(token,bytes)=>streams.write(token,bytes),access:(token,operation)=>streams.access(token,operation)});
}
