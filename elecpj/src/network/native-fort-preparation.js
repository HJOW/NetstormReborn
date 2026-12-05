// CPP NativeFortPreparation의 현재 Client/Template/지도 준비-only 경로를 이식한다.
import {findFortTerritoryIsland} from '../../../webpj/www/core/raw-fort-territory-save.js';
import {writeFortTerritoryRecords} from '../../../webpj/www/core/raw-fort-territory-write.js';
import {writeMemStream} from '../../../webpj/www/core/raw-mem-stream.js';

// 원문 세 진단 파일 이름이며 새로운 표시 창이나 파일을 만들지 않는다.
const STATE_FILE='.\\State.cpp',TEMPLATE_FILE='\\Ns\\O\\Template.cpp',CHUNK_FILE='\\Ns\\O\\Chunkmap.cpp';
// 선택된 비정렬 DWORD의 실제 물리 범위만 확인한다.
function read(bytes,at) { if(!(bytes instanceof Uint8Array)||at>bytes.length||bytes.length-at<4)throw new RangeError('Native Fort 현재 DWORD의 물리 범위 부족');return new DataView(bytes.buffer,bytes.byteOffset+at,4).getUint32(0,true); }
// 고정 this 슬롯을 유지하되 현재 헤더는 각 원문 소비 위치에서 다시 읽는다.
function field(templates,slot,offset) { slot>>>=0;if(slot>=9)throw new RangeError('Native Fort 현재 Template9의 선택 물리 범위 부족');return read(templates.headers(),slot*20+offset); }
// 현재 Client 표시 진단을 선택한 위치에서만 호출하며 정상 복귀를 허용한다.
function assertion(client,expression,file,line) { client.surfaceStorage().assertDisplay(expression,file,line); }
// 진단 뒤 같은 고정 슬롯의 현재 manager/lookup이 선택한 stream에서120BYTE를 읽는다.
function readTerritory(client,templates,slot,output) {
    if(!field(templates,slot,0))assertion(client,'tm',TEMPLATE_FILE,0x22e);
    const stream=templates.selectTerritory(slot),position=stream.position>>>0;
    if(position>stream.bytes.length||stream.bytes.length-position<120)throw new RangeError('Native Fort Territory 선택120BYTE의 물리 범위 부족');
    output.set(stream.bytes.subarray(position,position+120));stream.position=(position+120)>>>0;
    if((stream.end|0)<(stream.position|0))assertion(client,'pos<=end','c:\\ns\\o\\memstream.h',0x2e);
}
// 같은 고정 슬롯의 Create/현재 stream/일반 Write를 기존 공유 몸체에 연결한다.
function writeTerritory(client,templates,slot,records) {
    const streams=[],hooks={manager:(selected)=>field(templates,selected,0),assertion:(line)=>assertion(client,line===521?'tm':'terrList',TEMPLATE_FILE,line),
        create:(manager,name)=>{currentManager(manager);templates.createSection(slot,name);},
        current:(manager)=>{currentManager(manager);streams.push(templates.currentWriteStream(slot));return streams.length;},
        write:(token,source,length)=>{if(!token||token>streams.length)throw new RangeError('Native Fort Territory의 선택 stream 물리 범위 부족');templates.accessSection(streams[token-1],(fields,memory)=>writeMemStream(fields,source??new Uint8Array(),length,memory));}};
    // manager0의 실제 물리 거부는 TemplateStorage에 남기고 현재 고정 슬롯의 별칭만 검사한다.
    function currentManager(manager) { if(manager!==hooks.manager(slot))throw new Error('Native Fort 고정 슬롯의 현재 manager 불일치'); }
    writeFortTerritoryRecords(slot,records,hooks);
}
// 현재 signed count 관문 뒤 선택 섬의 존재 DWORD만 읽는다.
function islandExists(storage,island) { const records=storage.islands.records;if(island<0||island>=(read(records,0)|0))return false;if(island>=100)throw new RangeError('Native Fort 현재 섬100기록의 물리 범위 부족');return read(records,4+island*32+4)!==0; }
// 두 진단이 정상 복귀하면 현재 길이로 clamp하는 기존 같은 Chunk selector를 사용한다.
function selectChunk(client,storage,x,y) {
    if(!storage.chunks.mode)assertion(client,'isValid()',CHUNK_FILE,0xb7);
    if(x<0||y<0||x>=storage.chunks.xLength||y>=storage.chunks.yLength)assertion(client,'cc.x>=0 && cc.y>=0 && cc.x<xLen && cc.y<yLen',CHUNK_FILE,0xb8);
    return storage.chunks.at(x,y);
}
// 첫 진단 전6BYTE 값 인자를 고정하고 같은 현재 지도 전체의 선택 섬 기록과 생산 dirty를 갱신한다.
function updateIsland(client,controls,island,record) {
    const value=record.slice(),storage=client.surfaceStorage();if(!islandExists(storage,island))assertion(client,'islandList.exists(islandId)',CHUNK_FILE,0x139);
    let x=0,y=0,chunk=selectChunk(client,storage,0,0);
    if(storage.chunks.yLength>0) {
        do { // 행 우선 진행과 각 선택 뒤 현재 폭/높이 재조회를 보존한다.
            if((chunk.island<<24>>24)===island)chunk.record.set(value);
            x=(x+1)|0;if(storage.chunks.xLength<=x){x=0;y=(y+1)|0;}
            chunk=y<storage.chunks.yLength?selectChunk(client,storage,x,y):null;
        }while(y<storage.chunks.yLength);
    }
    controls.refreshProduction();
}

// loaded/World/Meta 관문 없이 현재 자료를 준비하고 마지막 실제 snapshot만 caller에 남긴다.
export function prepareNativeFortDescend(client,templates,controls,territory,snapshot) {
    territory|=0;if(field(templates,client.gameplayGlobals().player.templateOwner,8))client.writeDiagnosticLog(29,'WARNING: You cannot descend with a read-only fort.\n');
    if(!client.surfaceStorage().ownerMode.fort)assertion(client,'inFortMode',STATE_FILE,0x91b);
    if(territory===client.localStateGlobals().invalidTerritory().value)assertion(client,'terrId != invalidTerrId',STATE_FILE,0x91c);
    client.localStateGlobals().battleTerritory().value=territory>>>0;
    const records=new Uint8Array(120);readTerritory(client,templates,client.gameplayGlobals().player.templateOwner,records);
    if(territory<0||territory>=20)throw new RangeError('Native Fort 현재 지역20기록의 선택 물리 범위 부족');const at=territory*6;records[at+1]|=4;
    const record=records.slice(at,at+6),storage=client.surfaceStorage(),island=findFortTerritoryIsland(storage.islands.records,storage.ownerMode.fort,client.gameplayGlobals().player.battleOwner|0,territory);
    updateIsland(client,controls,island,record);writeTerritory(client,templates,client.gameplayGlobals().player.templateOwner,records);
    if(typeof snapshot!=='function')throw new Error('Native Fort 전체 snapshot의 실제 장기 저장 owner 미연결');snapshot(client.gameplayGlobals().player.templateOwner);
    return records.slice(at,at+6);
}

// Native 입력 부모의 준비→전체 Fort 저장을 같은 현재 Client에 연결한다. 저장 장치는 준비의 지도/쓰기 효과 뒤에서만 선택한다.
export function prepareNativeFortDescendSnapshot(client,templates,controls,territory) {
    return prepareNativeFortDescend(client,templates,controls,territory,(slot)=>{
        if(typeof client.saveFortSnapshot!=='function')throw new Error('Native FortDescend의 실제 전체 snapshot 저장 장치 미연결');
        client.saveFortSnapshot(slot,false);
    });
}
