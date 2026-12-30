// CPP 프로브와 같은 외곽 입력만 구성한다. 기대 결과/바이트는 실제 CPP fixture가 제공한다.
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';

// 현재 입력의 x86 폭만 덮는다.
function put(bytes,at,value,width=4) { for(let byte=0;byte<width;byte++)bytes[at+byte]=value>>>(byte*8); } // 하위 BYTE부터 쓴다.
// 미선택 바이트는 A5, 검색용 subscriber/active와 전투 슬롯만 별도로0이다.
function seed(owner) { owner.bytes().fill(0xa5);for(let index=0;index<40;index++){const record=owner.participant(index);put(record,4,0);record[0x64]=0;}const battle=owner.battle(0);battle[0]=1;for(let slot=0;slot<8;slot++)put(battle,0x38+slot*4,0); } // 실제 기록별 입력을 만든다.
// 집계 전 버전 WORD와 전투8슬롯의 선언 입력이다.
function versions(owner) { const ids=[1,2,3,1,0,2,0,39],battle=owner.battle(0);for(let slot=0;slot<8;slot++)put(battle,0x38+slot*4,ids[slot]);for(const [index,lower,upper] of [[1,50,100],[2,500,65535],[3,0,7],[39,256,300]]){const record=owner.participant(index);put(record,0xb2,lower,2);put(record,0xb4,upper,2);} } // 실제 집계 결과는 계산하지 않는다.
// len 필드를 사용하지 않는 원문 수신기에 실제 패킷 물리만 제공한다.
function packetFor(participant,subscriber,body) { const bytes=new Uint8Array(10+body.length);bytes[0]=1;bytes[1]=0x7b;bytes[4]=participant;put(bytes,5,subscriber);bytes.set(body,10);return bytes; }
// 실제 반환 뷰의 버퍼/상대 오프셋만 관측한다.
export function viewPosition(view,first,other) { if(!view?.length)return '-';for(const [bytes,token] of [[first,1],[other,2]])if(bytes&&view.buffer===bytes.buffer&&view.byteOffset>=bytes.byteOffset&&view.byteOffset<bytes.byteOffset+bytes.length)return token+':'+(view.byteOffset-bytes.byteOffset);return 'static'; } // 정적 NUL은 CS 토큰으로 바꾸지 않는다.

// 한 독립 입력의 실제 JS owner/물리와 선택 효과를 돌려준다.
export function clientChallengeQueryCase(name) {
    const owner=new ClientChallengeGlobals();let first=null,other=null,view=null,packet=null,trace='',result='-',failed=false;
    const noCurrent=['scalars-default','find-no-current','name-no-current','name-invalid-no-current','peer-current-zero','free-no-current','free-invalid','bounds-invalid-no-current','bounds-external'].includes(name);
    if(!noCurrent){owner.prepare(()=>{});seed(owner);first=owner.bytes();}
    if(name==='bounds-external'){first=new Uint8Array(21328).fill(0xa5);first[8]=1;for(let slot=0;slot<8;slot++)put(first,8+0x38+slot*4,0);} // 현재 포인터가 없어도 명시 캡처 입력은 원문 오버로드로 사용한다.
    if(name==='name-switch'||name==='bounds-switch'){owner.current=0;owner.prepare(()=>{});seed(owner);other=owner.bytes();owner.participant(0)[0x64]=1;owner.participant(0).set(new TextEncoder().encode('NEW NAME\0'),0x26);owner.current=1;}
    let assertion=(expression,line)=>{trace+=expression+':'+line+';';if(name==='name-failure'||name==='bounds-failure')throw new Error('선택된 진단 실패');if(name==='name-switch'||name==='bounds-switch')owner.current=2;if(name==='bounds-mutate'){put(owner.battle(0),0x38,39);const peer=owner.participant(39);put(peer,0xb2,19,2);put(peer,0xb4,123,2);}}; // 진단 뒤 실제 본문이 현재 필드를 다시 읽어야 한다.
    if(name==='bounds-no-assert')assertion=null;
    try {
        if(name==='scalars-default'||name==='scalars-preserve'){
            if(name==='scalars-preserve'){owner.geometryMode=0xffffffff;owner.zoneGlyphType=0x12345678;owner.participantType=65537;owner.battleType=9;const p=owner.projection();p.camera.sine=.2;p.camera.cosine=-.3;p.camera.height=-0;p.camera.animating=0xffffffff;p.calibrated=17;p.referenceHeight=1.1;p.referenceScale=-3.75;owner.prepare(()=>{});owner.prepare(()=>{});}result='scalar';
        }else if(name.startsWith('find-')){
            let subscriber=0xfeedbeef;if(name==='find-zero')subscriber=0;if(name==='find-inactive'){subscriber=123;put(owner.participant(1),4,123);put(owner.participant(3),4,123);}if(name==='find-last'){subscriber=123;put(owner.participant(39),4,123);}if(name==='find-invalid-current')owner.current=99;const found=owner.findParticipantBySubscriber(subscriber);result=found===null?'null':String(found);
        }else if(name.startsWith('name-')){
            let index=1;if(name==='name-active')owner.participant(1)[0x64]=1;if(['name-zero','name-failure','name-switch'].includes(name))index=0;if(name==='name-negative'||name==='name-invalid-no-current')index=-1;if(name==='name-40')index=40;view=owner.participantNameBytes(index,assertion);result='view';
        }else if(name.startsWith('peer-')){
            if(name==='peer-current-zero')packet=new Uint8Array();
            else if(name==='peer-short')packet=new Uint8Array(4);
            else{put(owner.participant(2),4,0x11223344);let body=new TextEncoder().encode('tcp,127.0.0.1:7000\0TAIL');if(name==='peer-empty')body=Uint8Array.of(0);if(name==='peer-no-nul')body=new TextEncoder().encode('ABCDEFG');if(name==='peer-overflow')body=Uint8Array.from([...Array(60).fill(65),0]);packet=packetFor(2,name==='peer-mismatch'?99:0x11223344,body);if(name==='peer-mismatch')packet=packet.slice(0,9);if(name==='peer-index-40'){packet=packet.slice(0,5);packet[4]=40;}if(name==='peer-overlap'){const alias=owner.bytes().subarray(0xb70+2*460+0x1a0-11,0xb70+2*460+0x1a0-11+64);alias.set(packet.subarray(0,10));alias.set([65,66,67,0],10);packet=alias;}}
            owner.receivePeerAddress(packet);result='void';
        }else if(name.startsWith('free-')){
            // free- 사례의 참가 번호를 전투 기록에 써 넣고 빈 좌석 수를 구한다.
            if(name==='free-empty')owner.battle(0)[0]=0;if(name==='free-mixed'){const ids=[0,1,0,0xffffffff,2,0,39,0];for(let slot=0;slot<8;slot++)put(owner.battle(0),0x38+slot*4,ids[slot]);}result=String(owner.freeBattleSlots(name==='free-invalid'?10:0));
        }else{
            if(name==='bounds-mixed'||name==='bounds-switch')versions(owner);if(['bounds-inactive','bounds-switch','bounds-mutate','bounds-failure','bounds-no-assert'].includes(name))owner.battle(0)[0]=0;if(name==='bounds-peer-40')put(owner.battle(0),0x38,40);if(name==='bounds-peer-large')put(owner.battle(0),0x38,0xffffffff);
            const index=['bounds-negative','bounds-invalid-no-current','bounds-captured-invalid'].includes(name)?-1:name==='bounds-10'?10:0;
            if(name==='bounds-short'||name==='bounds-captured-invalid')owner.updateBattleVersionBoundsIn(first.subarray(0,21327),index,assertion);else if(name==='bounds-external')owner.updateBattleVersionBoundsIn(first,index,assertion);else owner.updateBattleVersionBounds(index,assertion);result='void';
        }
    }catch{failed=true;}
    return{owner,first,other,view,packet,trace,result,failed};
}
