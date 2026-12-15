// 실제 Client State·활동·시각 표본을 같은 C++ 관측 원문으로 읽는다.
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientConnectionActivityGlobals} from '../../webpj/www/core/client-connection-activity-globals.js';
import {ClientRandomGlobals} from '../../webpj/www/core/random.js';
// 실제 DWORD 접근자의 고정 관측 순서이며 연결 token은 별도로 판정한다.
const FIELDS=Object.freeze([
    'debugBurst', // 같은 장기 소유자의 현재 저장소다.
    'joinTestBattleCommand', // 같은 장기 소유자의 현재 저장소다.
    'viewMetaCommand', // 같은 장기 소유자의 현재 저장소다.
    'invalidTerritory', // 같은 장기 소유자의 현재 저장소다.
    'firstMenuPending', // 같은 장기 소유자의 현재 저장소다.
    'userUpdated', // 같은 장기 소유자의 현재 저장소다.
    'tellTips', // 같은 장기 소유자의 현재 저장소다.
    'tipNumber', // 같은 장기 소유자의 현재 저장소다.
    'introAvailable', // 같은 장기 소유자의 현재 저장소다.
    'autoDemo', // 같은 장기 소유자의 현재 저장소다.
    'zonePending', // 같은 장기 소유자의 현재 저장소다.
    'sourceType', // 같은 장기 소유자의 현재 저장소다.
    'begin', // 같은 장기 소유자의 현재 저장소다.
    'centralCreated', // 같은 장기 소유자의 현재 저장소다.
    'loginProgressSerial', // 같은 장기 소유자의 현재 저장소다.
    'restoreOwner', // 같은 장기 소유자의 현재 저장소다.
    'restoreSubscriber', // 같은 장기 소유자의 현재 저장소다.
    'noRestartSerial', // 같은 장기 소유자의 현재 저장소다.
    'scriptBreak', // 같은 장기 소유자의 현재 저장소다.
    'abortPending', // 같은 장기 소유자의 현재 저장소다.
    'stateAuxCC', // 같은 장기 소유자의 현재 저장소다.
    'metadataMode', // 같은 장기 소유자의 현재 저장소다.
    'metaConnected', // 같은 장기 소유자의 현재 저장소다.
    'connectionNotified', // 같은 장기 소유자의 현재 저장소다.
    'cachedPeerIndex', // 같은 장기 소유자의 현재 저장소다.
    'cachedPeerValue', // 같은 장기 소유자의 현재 저장소다.
    'cachedPeerFieldA4', // 같은 장기 소유자의 현재 저장소다.
    'cachedPeerFieldA8', // 같은 장기 소유자의 현재 저장소다.
    'hudModeCommand', // 같은 장기 소유자의 현재 저장소다.
    'addIslandCommand', // 같은 장기 소유자의 현재 저장소다.
    'synchronizationConnection', // 같은 장기 소유자의 현재 저장소다.
    'synchronizationReplyMode', // 같은 장기 소유자의 현재 저장소다.
    'gameTicks', // 같은 장기 소유자의 현재 저장소다.
    'cdPresent', // 같은 장기 소유자의 현재 저장소다.
    'metaRefresh', // 같은 장기 소유자의 현재 저장소다.
    'metaRebuild', // 같은 장기 소유자의 현재 저장소다.
    'metaCdPresent', // 같은 장기 소유자의 현재 저장소다.
    'metaPending', // 같은 장기 소유자의 현재 저장소다.
    'localServerToken', // 같은 장기 소유자의 현재 저장소다.
    'battleTerritory', // 같은 장기 소유자의 현재 저장소다.
    'metaFirstReset', // 같은 장기 소유자의 현재 저장소다.
    ]);
// 값의 현재 비트가 손실되지 않도록 DWORD 범위를 확인한다.
function word(value) {
    if(!Number.isInteger(value)||value < -2147483648||value>4294967295) throw new RangeError('상태 DWORD 범위 오류');
    return value>>>0;
}
// 임의 BYTE의 크기와 소문자 hex를 함께 보존한다.
function bytesFields(value) {
    if(!(value instanceof Uint8Array)||value.length>1048576) throw new TypeError('상태 BYTE 물리 오류');
    return [value.length,Buffer.from(value.buffer,value.byteOffset,value.byteLength).toString('hex')];
}
// Number의 현재 double 비트를 읽되 새로운 시간 조회를 하지 않는다.
function doubleBits(value) {
    if(typeof value!=='number') throw new TypeError('상태 double 오류');
    const view=new DataView(new ArrayBuffer(8));view.setFloat64(0,value,true);return view.getBigUint64(0,true).toString();
}
// 동일한 Client 장기 owner 세 개에서 현재 자료만 읽는다.
export function dumpCppLocalState(local,activity,random) {
    if(!(local instanceof ClientLocalStateGlobals)||!(activity instanceof ClientConnectionActivityGlobals)||!(random instanceof ClientRandomGlobals)) throw new TypeError('실제 Client 상태 owner 필요');
    const blocks=local.blocks(), rows=[['netstorm_local_state',1]]; // 기존 다섯 블록의 참조다.
    if(!Array.isArray(blocks)||blocks.length!==5||blocks.some(block=>!(block instanceof Uint32Array)||block.length!==36)) throw new TypeError('상태 블록 물리 오류');
    for(const [index,block] of blocks.entries()) rows.push(['block',index,...block]); // 원래36DWORD를 모두 관측한다.
    for(const [index,block] of blocks.entries()) { // 각 Zone token의 null/미등록/소유 원문을 구별한다.
        const token=block[32];
        if(!token) {rows.push(['zonePacket',index,0,0,0,'']);continue;}
        try {const packet=local.zonePackets().acquire(token);rows.push(['zonePacket',index,token,2,...bytesFields(packet)]);}
        catch(error) {if(!(error instanceof RangeError)) throw error;rows.push(['zonePacket',index,token,1,0,'']);}
    }
    rows.push(['localFields',...FIELDS.map(name=>word(local[name]().value))]);
    rows.push(['localFlags',Number(local.savedGame().value),Number(local.simulconnect().value)]);
    const monitor=local.monitorTime(),ambient=local.ambientSound(),clock=local.clockSamples();
    rows.push(['deadlines',...['activityEnd','captureEnd','connectEnd','loginEnd','reconnectSaveEnd','localServerSearchEnd','localServerRetryEnd'].map(name=>local[name]().bits.toString()),doubleBits(monitor.deadline),doubleBits(clock.next),activity.heartbeatEnd().bits.toString()]);
    rows.push(['monitorAmbient',...[monitor.initialized,monitor.monitor,monitor.alert,ambient.kind,ambient.forced].map(word)]);
    rows.push(['clockCounters',...[clock.latencyMilliseconds,clock.sent,clock.received].map(word)]);
    if(!Array.isArray(clock.samples)||clock.samples.length!==70||clock.samples.some(sample=>!(sample instanceof Uint8Array)||sample.length!==32)) throw new TypeError('시각 표본 물리 오류');
    rows.push(['clockSamples',70,...clock.samples.flatMap(bytesFields)]); // 각 표본의 32BYTE 전체다.
    rows.push(['zoneWords',...local.zoneWords()],['warnings',...local.playerNoMakeWarnings()]);
    rows.push(['previousHandle',...bytesFields(local.previousHandle())],['testBattleAddress',...bytesFields(local.testBattleAddress())],['metaZones',...bytesFields(local.metaZoneRecords())]);
    rows.push(['activityFrames',...activity.frames()],['activityWall',...activity.wallSeconds()],['activityFields',...[activity.activeStamp().value,activity.activeZoneWord().value,activity.autoRestart().value].map(word)]);
    rows.push(['randomFields',...[random.gameMode,random.fortCoreSeed,random.subscriberIdInitialized].map(word)]);
    const text=rows.map(row=>row.join('\t')).join('\n')+'\n';parseCppLocalState(text);return text; // 원래 폭과 소유 관계도 같은 관측에서 검증한다.
}

// canonical 정수 문자열과 원래 비트 폭만 허용한다.
function bounded(text,max) {
    return /^(?:0|[1-9][0-9]*)$/u.test(text) && text.length<=String(max).length && BigInt(text)<=BigInt(max);
}

// 상태 관측의 모든 행·원소·소유 토큰과 BYTE 길이를 검사한다.
export function parseCppLocalState(text) {
    if(typeof text!=='string'||!text.endsWith('\n')||text.includes('\r')) throw new Error('상태 관측 개행 오류');
    const rows=text.slice(0,-1).split('\n').map(line=>line.split('\t'));
    if(rows.length!==26||rows[0].join('\t')!=='netstorm_local_state\t1') throw new Error('상태 관측 판번호/행 수 오류');
    const words=(row,name,count,max=0xffffffffn)=>{ // 실제 이름과 모든 원소의 비트 폭을 확인한다.
        if(row.length!==count+1||row[0]!==name||row.slice(1).some(value=>!bounded(value,max))) throw new Error('상태 관측 DWORD 오류: '+name);
    };
    const bytes=(length,hex,max)=>{ // 길이와 소문자 hex를 동시에 확인한다.
        if(!bounded(length,max)||/[^0-9a-f]/u.test(hex)||hex.length!==Number(length)*2) throw new Error('상태 관측 BYTE 오류');
    };
    for(let index=0;index<5;index+=1) { // 상태36DWORD와 대응하는 Zone token을 함께 확인한다.
        const block=rows[1+index],packet=rows[6+index];
        if(block.length!==38||block[0]!=='block'||block[1]!==String(index)||block.slice(2).some(value=>!bounded(value,0xffffffffn))) throw new Error('상태 블록 오류');
        if(packet.length!==6||packet[0]!=='zonePacket'||packet[1]!==String(index)||packet[2]!==block[34]||!bounded(packet[3],2)) throw new Error('상태 Zone 토큰 오류');
        bytes(packet[4],packet[5],1048576);
        if((packet[2]==='0')!==(packet[3]==='0')||(packet[3]!=='2'&&(packet[4]!=='0'||packet[5]!==''))) throw new Error('상태 Zone 소유 관계 오류');
        for(let previous=0;previous<index;previous+=1) { // 같은 토큰은 같은 실제 소유 상태와 원문을 가리켜야 한다.
            const other=rows[6+previous];
            if(packet[2]===other[2]&&(packet[3]!==other[3]||packet[4]!==other[4]||packet[5]!==other[5])) throw new Error('상태 Zone 토큰 관계 오류');
        }
    }
    words(rows[11],'localFields',41);words(rows[12],'localFlags',2,1n);words(rows[13],'deadlines',10,0xffffffffffffffffn);
    words(rows[14],'monitorAmbient',5);words(rows[15],'clockCounters',3);
    const samples=rows[16];
    if(samples.length!==142||samples[0]!=='clockSamples'||samples[1]!=='70') throw new Error('상태 시각 표본 오류');
    for(let index=0;index<70;index+=1) { // 70개 표본의 미작성 BYTE까지 검사한다.
        const length=samples[2+index*2],hex=samples[3+index*2];bytes(length,hex,32);if(length!=='32') throw new Error('상태 표본 폭 오류');
    }
    words(rows[17],'zoneWords',2);words(rows[18],'warnings',255);
    for(const [row,name,size] of [[19,'previousHandle',64],[20,'testBattleAddress',64],[21,'metaZones',7344]]) { // 각 서로 다른 고정 BYTE 표를 확인한다.
        if(rows[row].length!==3||rows[row][0]!==name) throw new Error('상태 BYTE 행 오류');bytes(rows[row][1],rows[row][2],size);if(rows[row][1]!==String(size)) throw new Error('상태 BYTE 폭 오류');
    }
    words(rows[22],'activityFrames',22);words(rows[23],'activityWall',22);words(rows[24],'activityFields',3);words(rows[25],'randomFields',3);
    return rows;
}
