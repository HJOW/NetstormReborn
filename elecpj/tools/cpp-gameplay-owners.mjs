// 실제 Gameplay 하위 owner를 읽는 읽기 전용 검사 관측기이다.
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
// 포인터 숫자 대신 실제 상태·관계의 이름/순서/폭을 고정한다.
const ROWS=Object.freeze([["gameplayPlayer",6,4294967295],["gameplayPlayerFlags",1,1],["gameplayCursorDrop",17,4294967295],["gameplayCursorTokens",3,1],["gameplayCursorLife",17,4294967295],["gameplayCursorLifeFlags",3,1],["gameplayCursorPreviews",30,4294967295],["gameplayWarningContext",8,4294967295],["gameplayCostContext",8,4294967295],["gameplayWarningWidths",5,4294967295],["gameplayWarningHeights",5,4294967295],["gameplayCursorPlacement",16,4294967295],["gameplayCursorBounds",4,4294967295],["gameplayCursorCameraBinding",2,1],["gameplaySelection",10,4294967295],["gameplayFinder",2,4294967295],["gameplayFinderAuthority",4,1],["gameplayWorld",3,4294967295],["gameplayWorldFlags",2,1],["gameplayEnergy",7,4294967295],["gameplayCameraTarget",5,4294967295],["gameplayCameraDenominator",2,4294967295],["gameplayCameraHistory",11,4294967295],["gameplaySavedCamera",20,4294967295],["gameplaySidDiagnostics",2,4294967295],["gameplayAiDebug",8,4294967295],["gameplayCameraSnapshot",16,4294967295],["gameplayCameraRenderer",16,4294967295]]);
// 실제 목록/문자열을 잘라 같게 만들지 않는 손상 입력 상한이다.
const MAXIMUM_MULTIPLE=4096,MAXIMUM_TEXT_BYTES=1048576;
// canonical 십진 원시 DWORD와 지정 BOOL 폭만 허용한다.
function bounded(value,maximum) { return /^(?:0|[1-9][0-9]*)$/u.test(value) && BigInt(value)<=BigInt(maximum); }
// 같은 판번호·행 순서·목록 전체 꼬리·문자열 길이를 검증하며 손상을 정규화하지 않는다.
export function parseCppGameplayOwners(text) {
    if(typeof text!=='string'||!text.endsWith('\n')||text.includes('\r')) throw new Error('Gameplay 하위 관측 개행 형식 오류');
    const rows=text.slice(0,-1).split('\n').map(line=>line.split('\t')); // 마지막 정상 개행만 소비한다.
    if(rows.shift()?.join('\t')!=='netstorm_gameplay_owners\t1'||rows.length!==ROWS.length+4) throw new Error('Gameplay 하위 관측 판번호/행 수 오류');
    const result={}; // 검증한 원시 십진/hex 문자열만 보관한다.
    for(const [index,[name,count,maximum]] of ROWS.entries()) { // 모든 고정 행의 실제 폭을 검사한다.
        const [key,...values]=rows[index];if(key!==name||values.length!==count||values.some(value=>!bounded(value,maximum))) throw new Error('Gameplay 하위 관측 필드/폭 오류: '+name);
        result[name]=values;
    }
    const [multiple,length,...values]=rows[ROWS.length]; // 실제 count와 별도로 물리 배열 길이를 보존한다.
    if(multiple!=='gameplayMultiple'||!bounded(length,MAXIMUM_MULTIPLE)||values.length!==Number(length)||values.some(value=>!bounded(value,0xffffffff))) throw new Error('Gameplay 하위 관측 목록 오류');
    result[multiple]=[length,...values];
    for(const [index,name] of ['gameplayCostText','gameplayDescription','gameplayAssertionDetail'].entries()) { // null과 빈 문자열을 다른 관측으로 남긴다.
        const row=rows[ROWS.length+1+index], [key,present,size,hex]=row;
        if(row.length!==4||key!==name||!bounded(present,1)||!bounded(size,MAXIMUM_TEXT_BYTES)||!/^(?:[0-9a-f]{2})*$/u.test(hex)||hex.length!==Number(size)*2||present==='0'&&(size!=='0'||hex!==''||name!=='gameplayAssertionDetail')) throw new Error('Gameplay 하위 관측 문자열 오류: '+name);
        result[name]=[present,size,hex];
    }
    return result;
}
// JS의 실제 UTF-8 문구를 바이트로 관측하며 깨진 UTF-16이나 누락을 자동 대체하지 않는다.
function textRow(name,value) {
    if(value===null&&name==='gameplayAssertionDetail') return [name,0,0,''];
    if(typeof value!=='string'||!value.isWellFormed()) throw new TypeError('Gameplay 하위 실제 문자열 오류');
    const bytes=Buffer.from(value,'utf8');if(bytes.length>MAXIMUM_TEXT_BYTES) throw new RangeError('Gameplay 하위 실제 문자열 상한');
    return [name,1,bytes.length,bytes.toString('hex')];
}

// 단정도 JS 필드를 원래 폭으로 읽고 표현 가능한 NaN payload/신호 비트를 quiet 변환 전에 보존한다.
function f32(value) {
    if(typeof value!=='number') throw new TypeError('Gameplay 하위 실제 float 오류');
    const data=new DataView(new ArrayBuffer(8));data.setFloat64(0,value,true);const bits=data.getBigUint64(0,true), fraction=bits&0xfffffffffffffn; // NaN 산술/float32 변환 전에 실제 Number 비트를 읽는다.
    if((bits&0x7ff0000000000000n)===0x7ff0000000000000n&&fraction!==0n) {
        const payload=fraction>>29n; // binary32에서 확장된 NaN의 payload/quiet 비트다.
        if(payload===0n||(fraction&0x1fffffffn)!==0n) throw new RangeError('Gameplay 하위 float32로 표현할 수 없는 NaN 비트');
        return Number((bits>>32n&0x80000000n)|0x7f800000n|payload);
    }
    data.setFloat32(0,value,true);return data.getUint32(0,true);
}
// signed/unsigned DWORD를 원래 비트로 쓰되 소수/범위 밖/누락은 거부한다.
function word(value) { if(!Number.isInteger(value)||value < -2147483648||value>4294967295) throw new RangeError('Gameplay 하위 실제 DWORD 오류');return String(value>>>0); }
export function dumpCppGameplayOwners(g) { // 실제 소유자의 주소/배열을 바꾸지 않는다.
    if (!(g instanceof ClientGameplayGlobals)) throw new TypeError('Gameplay 하위 실제 owner 필요');
    const d=g.cursor,l=g.cursorGlobals().lifecycle(),p=g.cursorGlobals().placement(),camera=g.camera(); // 현재 장기 owner다.
    const rows=[['netstorm_gameplay_owners',1]]; // 게임 장면과 구별하는 관측 판번호다.
    rows.push(['gameplayPlayer',...[g.player.playerKnown,g.player.battleOwner,g.player.templateOwner,g.player.playerType,g.player.special,g.specialAuxiliary].map(word)]); // 현재 gameplayPlayer 순서다.
    rows.push(['gameplayPlayerFlags',...[Number(g.player.fortMode)].map(word)]); // 현재 gameplayPlayerFlags 순서다.
    rows.push(['gameplayCursorDrop',...[d.lockDepth,d.legal,d.type,d.argument,d.direction,d.inputFlags,d.costFlags,d.preview,f32(d.x),f32(d.y),d.recording,d.battle,typeof d.blocked==='boolean'?Number(d.blocked):d.blocked,d.localPlayer,d.screenX,d.screenY,d.cursorWidth].map(word)]); // 현재 gameplayCursorDrop 순서다.
    rows.push(['gameplayCursorTokens',...[Number(d.legalGump!==0),Number(d.cursorGump!==0),Number(d.recorder!==0)].map(word)]); // 현재 gameplayCursorTokens 순서다.
    rows.push(['gameplayCursorLife',...[l.abstractType,l.directionArgument,l.previewCount,l.warningFont,l.costFont,l.costType,l.teleportBlocked,l.warningWidth,l.warningHeight,l.costTextWidth,l.costHeight,l.costHotspotX,l.costHotspotY,l.imageHeight,l.checkingValue(),g.cursorGlobals().snapToGrid().value,g.cursorGlobals().rotationMode().value].map(word)]); // 현재 gameplayCursorLife 순서다.
    rows.push(['gameplayCursorLifeFlags',...[Number(l.currentGump!==0),Number(l.costImage!==0),Number(l.checking!==null)].map(word)]); // 현재 gameplayCursorLifeFlags 순서다.
    rows.push(['gameplayCursorPreviews',...[l.previews[0],l.previews[1],l.previews[2],l.previews[3],l.previews[4],l.previews[5],l.previews[6],l.previews[7],l.previews[8],l.previews[9],l.previews[10],l.previews[11],l.previews[12],l.previews[13],l.previews[14],l.previews[15],l.previews[16],l.previews[17],l.previews[18],l.previews[19],l.previews[20],l.previews[21],l.previews[22],l.previews[23],l.previews[24],l.previews[25],l.previews[26],l.previews[27],l.previews[28],l.previews[29]].map(word)]); // 현재 gameplayCursorPreviews 순서다.
    rows.push(['gameplayWarningContext',...[l.warningContext[0],l.warningContext[1],l.warningContext[2],l.warningContext[3],l.warningContext[4],l.warningContext[5],l.warningContext[6],l.warningContext[7]].map(word)]); // 현재 gameplayWarningContext 순서다.
    rows.push(['gameplayCostContext',...[l.costContext[0],l.costContext[1],l.costContext[2],l.costContext[3],l.costContext[4],l.costContext[5],l.costContext[6],l.costContext[7]].map(word)]); // 현재 gameplayCostContext 순서다.
    rows.push(['gameplayWarningWidths',...[l.warningWidths[0],l.warningWidths[1],l.warningWidths[2],l.warningWidths[3],l.warningWidths[4]].map(word)]); // 현재 gameplayWarningWidths 순서다.
    rows.push(['gameplayWarningHeights',...[l.warningHeights[0],l.warningHeights[1],l.warningHeights[2],l.warningHeights[3],l.warningHeights[4]].map(word)]); // 현재 gameplayWarningHeights 순서다.
    rows.push(['gameplayCursorPlacement',...[p.placementFlags,p.placementAllowed,p.descriptionAllowed,p.spaceAllowed,p.sourceAllowed,p.obstruction,p.acceptEvent,p.labelSpacing,p.hotspotX,p.hotspotY,p.imageWidth,p.imageHeight,p.screenOrigin.x,p.screenOrigin.y,p.screenOriginX(),p.screenOriginY()].map(word)]); // 현재 gameplayCursorPlacement 순서다.
    rows.push(['gameplayCursorBounds',...[p.bounds[0],p.bounds[1],p.bounds[2],p.bounds[3]].map(word)]); // 현재 gameplayCursorBounds 순서다.
    rows.push(['gameplayCursorCameraBinding',...[Number(p.sharedScreenOrigin!==null),Number(p.sharedScreenOrigin instanceof Int32Array && p.sharedScreenOrigin.buffer===camera.snapshot().bytes.buffer && p.sharedScreenOrigin.byteOffset===camera.snapshot().bytes.byteOffset+28 && p.sharedScreenOrigin.length===2)].map(word)]); // 현재 gameplayCursorCameraBinding 순서다.
    rows.push(['gameplaySelection',...[g.selection.readDword('Enabled'),g.selection.readDword('Mode'),g.selection.readDword('Selected'),g.selection.readDword('MouseType'),g.selection.readDword('MouseX'),g.selection.readDword('MouseY'),g.selection.readDword('RememberedX'),g.selection.readDword('RememberedY'),g.selection.readDword('MultipleCount'),g.selection.readDword('PriestSelections')].map(word)]); // 현재 gameplaySelection 순서다.
    rows.push(['gameplayFinder',...[g.finder.containedType,g.finder.currentChecking].map(word)]); // 현재 gameplayFinder 순서다.
    rows.push(['gameplayFinderAuthority',...[Number(g.finder.boss),Number(g.finder.currentBoss),Number(g.finder.bossOwner!==null),Number(g.finder.bossOwner===g.boss())].map(word)]); // 현재 gameplayFinderAuthority 순서다.
    rows.push(['gameplayWorld',...[g.world.mySubscriber,g.world.loginSubscriber,g.world.editor].map(word)]); // 현재 gameplayWorld 순서다.
    rows.push(['gameplayWorldFlags',...[Number(g.world.missionPost),Number(g.borrowed())].map(word)]); // 현재 gameplayWorldFlags 순서다.
    rows.push(['gameplayEnergy',...[f32(g.energy.radiusSquared),g.energy.editor,g.energy.special,g.energy.mission,g.energy.userCheat,g.energy.ignore,g.energy.allied].map(word)]); // 현재 gameplayEnergy 순서다.
    rows.push(['gameplayCameraTarget',...[camera.target().limits[0],camera.target().limits[1],camera.target().pixels[0],camera.target().pixels[1],camera.target().zoom].map(word)]); // 현재 gameplayCameraTarget 순서다.
    rows.push(['gameplayCameraDenominator',...[camera.denominator().defaultValue,camera.denominator().current].map(word)]); // 현재 gameplayCameraDenominator 순서다.
    rows.push(['gameplayCameraHistory',...[camera.constructionHistory().index,f32(camera.constructionHistory().points[0].x),f32(camera.constructionHistory().points[0].y),f32(camera.constructionHistory().points[1].x),f32(camera.constructionHistory().points[1].y),f32(camera.constructionHistory().points[2].x),f32(camera.constructionHistory().points[2].y),f32(camera.constructionHistory().points[3].x),f32(camera.constructionHistory().points[3].y),f32(camera.constructionHistory().points[4].x),f32(camera.constructionHistory().points[4].y)].map(word)]); // 현재 gameplayCameraHistory 순서다.
    rows.push(['gameplaySavedCamera',...[camera.savedPositions().bits[0],camera.savedPositions().bits[1],camera.savedPositions().bits[2],camera.savedPositions().bits[3],camera.savedPositions().bits[4],camera.savedPositions().bits[5],camera.savedPositions().bits[6],camera.savedPositions().bits[7],camera.savedPositions().bits[8],camera.savedPositions().bits[9],camera.savedPositions().bits[10],camera.savedPositions().bits[11],camera.savedPositions().bits[12],camera.savedPositions().bits[13],camera.savedPositions().bits[14],camera.savedPositions().bits[15],camera.savedPositions().bits[16],camera.savedPositions().bits[17],camera.savedPositions().bits[18],camera.savedPositions().bits[19]].map(word)]); // 현재 gameplaySavedCamera 순서다.
    rows.push(['gameplaySidDiagnostics',...[g.sidRobustDiagnostics().lastRobust,g.sidRobustDiagnostics().type].map(word)]); // 현재 gameplaySidDiagnostics 순서다.
    rows.push(['gameplayAiDebug',...[g.aiDebug().checking().value,g.aiDebug().read(0x52f3cc),g.aiDebug().read(0x52f3d0),g.aiDebug().read(0x52f3d4),g.aiDebug().read(0x52f3d8),g.aiDebug().read(0x52f3dc),g.aiDebug().read(0x52f3e0),g.aiDebug().read(0x52f3e4)].map(word)]); // 현재 gameplayAiDebug 순서다.
    rows.push(['gameplayCameraSnapshot',...Array.from({length:16},(_,index)=>camera.snapshot().data.getUint32(index*4,true)).map(word)]); // 원래64BYTE다.
    rows.push(['gameplayCameraRenderer',...Array.from({length:16},(_,index)=>camera.rendererView().data.getUint32(index*4,true)).map(word)]); // 별도 현재 논리 Renderer다.
    rows.push(['gameplayMultiple',g.selection.multiple.length,...Array.from(g.selection.multiple,word)]); // 실제 꼬리까지 보존한다.
    if(g.selection.multiple.length>MAXIMUM_MULTIPLE) throw new RangeError('Gameplay 하위 실제 목록 상한');
    rows.push(textRow('gameplayCostText',l.costText),textRow('gameplayDescription',p.description),textRow('gameplayAssertionDetail',g.aiDebug().assertionDetail().value)); // UTF-8/NUL/탭을 원래 바이트로 보존한다.
    const text=rows.map(row=>row.join('\t')).join('\n')+'\n';parseCppGameplayOwners(text);return text;

}
