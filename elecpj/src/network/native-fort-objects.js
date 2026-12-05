// 현재 Pool/Hash·섬/청크와 같은 직렬화 전역으로 NoWorld 객체/지형 저장을 연결한다.
import {saveFortObject,saveFortChunk,fortSaveCoordinate,FORT_OBJECT_SAVE_ASSERTION} from '../../../webpj/www/core/raw-fort-object-save.js';
import {saveFortObjects,FORT_OBJECTS_SAVE_ASSERTION} from '../../../webpj/www/core/raw-fort-objects-save.js';
import {saveFortTerritoryChunks,saveFortChaffChunks} from '../../../webpj/www/core/raw-fort-region-save.js';
import {snapshotFortTerritory,findFortTerritoryIsland,findAnyFortTerritoryIsland,seedFortTerritoryRecord,FORT_TERRITORY_SAVE_ASSERTION} from '../../../webpj/www/core/raw-fort-territory-save.js';
import {NativeFortSaveVirtual} from './native-fort-save-virtual.js';
import {NativeFortContents} from './native-fort-contents.js';
import {NativeFortSnapshotStreams} from './native-fort-snapshot-streams.js';
import {makeNativeFortChunkCursor} from './native-fort-save-cursors.js';

// 현재 물리의 지정 폭만 little endian으로 읽고 다른 필드를 섞지 않는다.
function read(bytes,at,width=4) { if(at>bytes.length||width>bytes.length-at)throw new RangeError('Native Fort 객체/지형의 선택 필드 물리 범위');let value=0;for(let byte=0;byte<width;byte++)value|=bytes[at+byte]<<(8*byte);return value>>>0; } // 지정 BYTE/WORD/DWORD만 읽는다.
// 원문 MSVC signed char의 DWORD 확장이다.
function signed(value) { return value<<24>>24; }
// 원문 float32 필드 비트를 숫자로 넓힌다.
function number(bits) { const bytes=new ArrayBuffer(4),view=new DataView(bytes);view.setUint32(0,bits,true);return view.getFloat32(0,true); }

// 전체 Native 호출도 같은 가상/내용물/stream 표를 제공해 동일 수명을 공유할 수 있다.
export class NativeFortObjects {
    #client;#templates;#storage;#game;#serial;#streams;#virtual;#contents; // 실제 장기 소유자와 이 동기 호출의 반환 stream 수명이다.
    // 새 World/Pool/게임 전역을 생성하지 않고 현재 장기 참조만 보유한다.
    constructor(client,templates,storage,game,{streams=new NativeFortSnapshotStreams(templates),virtual=new NativeFortSaveVirtual(storage,game.gameAux()),contents=new NativeFortContents(storage,game,client.playerRecords(),templates,{streams,virtual})}={}) { this.#client=client;this.#templates=templates;this.#storage=storage;this.#game=game;this.#serial=templates.serializationGlobals;this.#streams=streams;this.#virtual=virtual;this.#contents=contents;if(!this.#serial)throw new Error('Native Fort 객체 저장의 실제 직렬화 owner 없음'); }
    // 현재 중앙 진단의 정상 복귀를 그대로 허용한다.
    #assert(expression,line,file='\\Ns\\O\\Template.cpp') { this.#storage.assertDisplay(expression,file,line); }
    // DWORD SID를 실제 범위에서 검사하고 현재 슬롯을 읽는다.
    #raw(sid) { sid>>>=0;if(sid>=this.#storage.pool.capacity||sid>65535)throw new RangeError('Native Fort 객체 저장의 DWORD SID 물리 범위');return this.#storage.pool.slot(sid); }
    // 같은 현재 슬롯의 TYPE를 다시 조회하며 값이 잘못된 선택 위치에서 거부한다.
    #type(sid) { const type=this.#raw(sid)[10];if(type>=this.#storage.types.length)throw new RangeError('Native Fort 객체 저장의 현재 TYPE 물리 범위');return this.#storage.types[type]; }
    // 원문 표면 WORD와 현재 Terrain TYPE만 사용하며 Runtime/건설 모듈을 요구하지 않는다.
    #hasIsland(x,y) { const cx=fortSaveCoordinate(number(x)),cy=fortSaveCoordinate(number(y));if(cx<0||cy<0||cx>=256||cy>=256)return 0;const sid=this.#storage.hash.cell(0,cx,cy);return Number(Boolean(sid)&&this.#raw(sid)[10]===this.#game.gameAux().terrainType); }
    // 현재 signed count 뒤 존재 DWORD만 읽는다. 큰 count는 실제 선택 위치에서 물리 검사한다.
    #islandExists(island) { const records=this.#storage.islands;return island>=0&&island<(read(records,0)|0)&&read(records,island*32+8)!==0; }
    // 현재 editor/post에 따라 원문의 원래 owner/현재 owner 관문을 구별한다.
    #allowed(island,owner,region) { if(!this.#islandExists(island))return false;const records=this.#storage.islands,at=island*32;if(!this.#game.world.editor&&!this.#game.world.missionPost){if(signed(records[at+0x11])!==(owner|0))return false;}else if(!read(records,at+0xc))return false;return signed(records[at+0x10])===region; }
    // 지도 접근 직전 두 진단 뒤 현재 크기를 사용하는 실제 selector에 위임한다.
    #chunk(x,y) { if(!this.#storage.chunks.mode)this.#assert('isValid()',0xb7,'\\Ns\\O\\Chunkmap.cpp');if(x<0||y<0||x>=this.#storage.chunks.xLength||y>=this.#storage.chunks.yLength)this.#assert('cc.x>=0 && cc.y>=0 && cc.x<xLen && cc.y<yLen',0xb8,'\\Ns\\O\\Chunkmap.cpp');return this.#storage.chunks.at(x,y); }
    // 최초(0,0) 조회와 selector 뒤 현재 높이 재조회를 유지하고 첫 record만 값으로 반환한다.
    #record(island) { let x=0,y=0,entry=this.#chunk(0,0),height=this.#storage.chunks.yLength;if(height>0)do{if(signed(entry.island)===island)return entry.record.slice();x=(x+1)|0;if(this.#storage.chunks.xLength<=x){x=0;y=(y+1)|0;}entry=y<height?this.#chunk(x,y):null;height=this.#storage.chunks.yLength;if(y<height&&!entry)throw new Error('Native Fort record의 NULL selector 뒤 현재 지도 확장');}while(y<height);return new Uint8Array(6); } // 현재 폭과 높이를 별도로 다시 읽는다.
    // 현재 raw/TYPE/전역과 같은 가상 조회를 기존 단일 객체 저장 부모에 빌린다.
    #objectHooks() {
        const s=this.#storage,g=this.#game,serial=this.#serial;
        return{global:(key)=>{if(key==='battle')return Number(s.ownerMode.battle);if(key==='mission')return Number(s.links.mission);if(key==='editor')return g.world.editor;if(key==='scope')return serial.scope;if(key==='version')return serial.version;if(key==='localOwner')return g.player.battleOwner;if(key==='bridgeType')return s.links.bridgeType;if(key==='daisType')return g.gameAux().daisType;if(key==='battleMask')return serial.battleSavedMask;if(key==='ownerMask')return serial.ownerSavedMask;throw new Error('Native Fort 객체 저장의 미등록 전역');},
            form:(sid)=>this.#raw(sid),flags1:(sid)=>this.#type(sid).flags1,flags2:(sid)=>this.#type(sid).flags2,robust:(sid)=>{this.#raw(sid);return this.#virtual.objectRobust(sid);},hasLevel:(sid)=>{this.#raw(sid);return this.#virtual.hasLevel(sid);},level:(sid)=>{this.#raw(sid);return this.#virtual.level(sid);},island:(x,y)=>this.#hasIsland(x,y),write:(token,bytes)=>this.#streams.write(token,bytes),contents:(sid,token)=>this.#contents.contents(sid,token),
            assertion:(reason)=>{if(reason===FORT_OBJECT_SAVE_ASSERTION.xOffset)this.#assert('cx>=0 && cx<16',0x29b);else if(reason===FORT_OBJECT_SAVE_ASSERTION.yOffset)this.#assert('cy>=0 && cy<16',0x29c);else if(reason===FORT_OBJECT_SAVE_ASSERTION.owner)this.#assert('playerId>=INVALID_PLAYER_ID && playerId < MAX_PLAYERS',0x2c3);else throw new Error('Native Fort 객체 저장의 미등록 진단');}};
    }
    // 실제 청크 경계의 독립 Hash cursor로 같은 단일 객체 writer를 호출한다.
    chunk(stream,x,y) { const objects=this.#objectHooks();saveFortChunk(stream,x,y,{begin:(area)=>makeNativeFortChunkCursor(this.#storage,area),poolLimit:()=>this.#storage.pool.capacity,object:(token,sid,ox,oy)=>saveFortObject(token,sid,ox,oy,objects),access:(token,operation)=>this.#streams.access(token,operation)}); }
    // 현재 전체 Terr00~19와 조건부 Chaff를 같은 공유 version/scope와 manager에 저장한다.
    objects(slot) {
        slot>>>=0;const streams=this.#streams,templates=this.#templates,serial=this.#serial,game=this.#game,scope={get value(){return serial.scope;},set value(value){serial.scope=value;}};
        const regions={chunksX:()=>this.#storage.chunks.xLength,chunksY:()=>this.#storage.chunks.yLength,chunkRegion:(x,y)=>this.#chunk(x,y).island,allowed:(island,owner,region)=>Number(this.#allowed(island,owner,region)),chunk:(token,x,y)=>this.chunk(token,x,y)};
        saveFortObjects(slot,{get templateOwner(){return game.player.templateOwner;},get version(){return serial.version;},set version(value){serial.version=value;},fort:()=>Number(this.#storage.ownerMode.fort)},
            {manager:(selected)=>streams.manager(selected),assertion:(reason)=>{if(reason===FORT_OBJECTS_SAVE_ASSERTION.missingTemplate)this.#assert('tm',0x3bd);else if(reason===FORT_OBJECTS_SAVE_ASSERTION.notMine)this.#assert('isMine()',0x3be);else if(reason===FORT_OBJECTS_SAVE_ASSERTION.writeCapacity)this.#assert('pos+length <= alloc',0x24,'c:\\ns\\o\\memstream.h');else throw new Error('Native Fort Objects의 미등록 진단');},
                find:(manager,name)=>{streams.checkManager(slot,manager);const found=templates.findSection(slot,name);return found?streams.remember(found):0;},create:(manager,name)=>streams.create(slot,manager,name),select:(manager,name,writable)=>{streams.checkManager(slot,manager);return streams.remember(templates.selectSection(slot,name,writable));},rename:(manager,destination,source)=>{streams.checkManager(slot,manager);templates.renameSection(slot,destination,source);},access:(token,operation)=>streams.access(token,operation),territory:(token,owner,region)=>saveFortTerritoryChunks(token,owner,region,scope,regions),chaff:(token)=>saveFortChaffChunks(token,scope,regions)});
    }
    // 현재 Territory의120BYTE 읽기와 pos/end 진단을 원문 순서로 수행한다.
    #readTerritory(slot,output) { if(!this.#streams.manager(slot))this.#assert('tm',0x22e);const stream=this.#templates.selectTerritory(slot),position=stream.position;if(position>stream.bytes.length||stream.bytes.length-position<120)throw new RangeError('Native Fort Territory 읽기의 현재120BYTE 물리 범위');output.set(stream.bytes.subarray(position,position+120));stream.position=(position+120)>>>0;if((stream.end|0)<(stream.position|0))this.#assert('pos<=end',0x2e,'c:\\ns\\o\\memstream.h'); }
    // 기존 기록/현재 섬·지도·누락 seed와 Create 뒤 현재 stream 재조회를 기존 부모에 빌린다.
    territory(slot) {
        slot>>>=0;const streams=this.#streams,templates=this.#templates;
        snapshotFortTerritory(slot,{load:(selected,output)=>this.#readTerritory(selected>>>0,output),special:()=>this.#game.world.editor,island:(owner,region)=>findFortTerritoryIsland(this.#storage.islands,this.#storage.ownerMode.fort,owner,region),anyIsland:(region)=>findAnyFortTerritoryIsland(this.#storage.islands,region),noRegion:()=>127,record:(island)=>this.#record(island),seed:(record,index)=>seedFortTerritoryRecord(record,index,(limit)=>this.#client.randomGlobals().game.next(limit)),manager:(selected)=>streams.manager(selected),
            create:(manager)=>{streams.create(slot,manager,'Territory');},current:(manager)=>{streams.checkManager(slot,manager);return streams.remember(templates.currentWriteStream(slot));},access:(token,operation)=>streams.access(token,operation),assertion:(reason)=>{if(reason===FORT_TERRITORY_SAVE_ASSERTION.missingManager)this.#assert('tm',0x209);else if(reason===FORT_TERRITORY_SAVE_ASSERTION.writeCapacity)this.#assert('pos+length <= alloc',0x24,'c:\\ns\\o\\memstream.h');else throw new Error('Native Fort Territory의 미등록 진단');}});
    }
}
