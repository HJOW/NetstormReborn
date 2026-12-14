// 관측 실행본의 Client 장기 지형/SP TSV와 같은 항목을 실제 JS 저장소에서 읽는다.
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ScrambledSpStore } from '../../webpj/www/core/sp-store.js';
import { GAME_AUX_FIELDS } from '../../webpj/www/core/game-aux-state.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';

// 기존 관측의 GameAux 행은 고정 폭이다. 세 별도 소유자와 별도 ownerValues로 수집한 재생 TYPE은 이 행에서 제외한다.
export const CPP_GAME_AUX_FIELDS = Object.freeze(GAME_AUX_FIELDS.filter(field => !['gumpFormType', 'contentFormType', 'contentUnpopEvent', 'buildReplayProcessType'].includes(field.name)));

// 행별 값 수와 원문 정수 범위다. NULL 캐시는 terrainVariants의 별도 길이 규칙으로 검사한다.
const SCHEMA = Object.freeze([
    ['terrainStamp', 5, [-2147483648, 4294967295]],
    ['terrainVariants', null, [-2147483648, 2147483647]],
    ['terrainBitmap', 2, [0, 4294967295]],
    ['terrainClassified', 255, [0, 255]],
    ['spPhysical', 4, [-2147483648, 4294967295]],
    ['spPermutation', 32, [-32768, 32767]],
    ['spPools', 288, [0, 4294967295]],
]);
// 장기 배열의 실제 순서·폭이다. 중앙 좌표는 f32를 정수 비트로 보존한다.
const AUX_ARRAY_SCHEMA = Object.freeze([
    ['missionSettings', 7, [0, 4294967295]], ['worldDecorationTypes', 4, [0, 4294967295]],
    ['manoSpellTypes', 3, [0, 4294967295]], ['centralPosition', 2, [0, 4294967295]], ['typeUse', 256, [0, 255]],
]);
// 생성자 헤더와 송신 물리의 행·폭이며 각 필드의 작은 폭은 추가 검사한다.
const AUX_WIRE_SCHEMA = Object.freeze([
    ['wireHeaderBytes', 24, [0, 255]], ['wireHeaderValues', 9, [0, 4294967295]],
    ['transmissionHeaders', 18, [0, 4294967295]], ['transmissionState', 9, [0, 4294967295]], ['transmissionBuffer', 2048, [0, 255]],
]);
// 표면·finder·진단·수입 헤더의 서로 다른 실제 소유자를 정해진 순서로 읽는다.
const AUX_OWNER_SCHEMA = Object.freeze([['ownerValues', 9, [0, 4294967295]]]);

// 판번호·순서·폭·정수 범위를 검사한다. 손상 자료를 정상 배열이나 빈 캐시로 바꾸지 않는다.
export function parseCppClientGlobals(text) {
    if (typeof text !== 'string' || !text.endsWith('\n') || text.includes('\r')) throw new Error('Client 전역 TSV 줄 형식 오류');
    const rows = text.slice(0, -1).split('\n').map(line => line.split('\t')); // 마지막 LF만 제거해 빈 중간 행도 검증한다.
    const version = rows[0].join('\t'), number = Number(rows[0][1]);
    if (!['netstorm_client_globals\t1', 'netstorm_client_globals\t2', 'netstorm_client_globals\t3', 'netstorm_client_globals\t4', 'netstorm_client_globals\t5', 'netstorm_client_globals\t6'].includes(version) || rows.length !== SCHEMA.length + 1 + Number(number >= 2) + (number >= 3 ? AUX_ARRAY_SCHEMA.length : 0) + (number >= 4 ? AUX_WIRE_SCHEMA.length : 0) + (number >= 5 ? AUX_OWNER_SCHEMA.length : 0) + Number(number === 6)) throw new Error('Client 전역 TSV 판번호/행 수 오류');
    const result = {}; // 검증된 독립 숫자 배열만 반환한다.
    // 고정 스키마 순서를 따라 중복·누락·미지 행과 잘못된 폭을 모두 거부한다.
    for (const [index, [name, width, [minimum, maximum]]] of [...SCHEMA, ...(number >= 3 ? AUX_ARRAY_SCHEMA : []), ...(number >= 4 ? AUX_WIRE_SCHEMA : []), ...(number >= 5 ? AUX_OWNER_SCHEMA : [])].entries()) {
        const [key, ...values] = rows[index + 1 + Number(number >= 2 && index >= SCHEMA.length)]; // 보조 필드 행 다음에 배열이 온다.
        if (key !== name || (width !== null && values.length !== width)) throw new Error('Client 전역 TSV 행/폭 오류: ' + name);
        if (values.some(value => !/^(?:0|-?[1-9][0-9]*)$/u.test(value) || !Number.isSafeInteger(Number(value)) || Number(value) < minimum || Number(value) > maximum)) throw new Error('Client 전역 TSV 정수 범위 오류: ' + name);
        result[name] = values.map(Number);
    }
    const variants = result.terrainVariants, physical = result.spPhysical; // NULL 여부와 원문 bool만 제한한다.
    if (!((variants[0] === 0 && variants.length === 1) || (variants[0] === 1 && variants.length === 100))) throw new Error('Client 전역 TSV 캐시 길이 오류');
    if (![physical[0], physical[3]].every(value => value === 0 || value === 1) || physical[1] < 0 || physical[2] > 2147483647
        || result.terrainStamp.slice(0, 3).some(value => value < 0) || result.terrainStamp[3] > 2147483647 || result.terrainStamp[4] < 0 || result.terrainStamp[4] > 255) throw new Error('Client 전역 TSV 필드 범위 오류');
    if (number >= 2) {
        const [name, ...values] = rows[SCHEMA.length + 1]; // 같은 요청의 각 필드를 원문 unsigned 비트 문자열로 보존한다.
        if (name !== 'gameAux' || values.length !== CPP_GAME_AUX_FIELDS.length) throw new Error('Client GameAux 행/폭 오류');
        for (const [index, field] of CPP_GAME_AUX_FIELDS.entries()) { // double을 안전하지 않은 JS 숫자로 변환하지 않는다.
            const value = values[index], limit = field.kind === 'f64' ? 0xffffffffffffffffn : field.kind === 'bool' ? 1n : field.kind === 'u8' ? 255n : 0xffffffffn;
            if (!/^(0|[1-9][0-9]*)$/u.test(value) || BigInt(value) > limit) throw new Error('Client GameAux 비트 범위 오류: ' + field.name);
        }
        result.gameAux = values;
    }
    if (number >= 4) { // 각 생성자와 Form의 BYTE·WORD·DWORD 길이를 원래 폭으로 검사한다.
        if ([1, 2, 8].some(index => result.wireHeaderValues[index] > 65535) || [3, 4, 6, 7].some(index => result.wireHeaderValues[index] > 255)) throw new Error('Client 송신 헤더 폭 오류');
        if (result.transmissionHeaders.some((value, index) => index % 3 !== 2 ? value > 255 : index !== 14 && value > 65535)) throw new Error('Client 전송 헤더 폭 오류');
    }
    if (number >= 5 && (result.ownerValues[6] > 255 || result.ownerValues[7] > 255 || result.ownerValues[8] > 65535)) throw new Error('Client 별도 소유자 헤더 폭 오류');
    if (number === 6) { // Session 부재와 실제 DWORD 0도 구별한다.
        const row = rows.at(-1), present = row[1];
        if (row[0] !== 'sessionEvent' || !((present === '0' && row.length === 2) || (present === '1' && row.length === 3 && /^(?:0|[1-9][0-9]*)$/u.test(row[2]) && Number(row[2]) <= 0xffffffff))) throw new Error('Client Session 사건 형식/폭 오류');
        result.sessionEvent = present === '1' ? Number(row[2]) : null;
    }
    return result;
}

// 원문 필드 폭의 현재 비트를 읽는다. double과 손실 좌표는 같은 저장소에서 직접 읽는다.
function gameAuxBits(aux, field) {
    if (field.kind === 'f64') return aux.readWideBits(field.name).toString();
    if (field.kind === 'f32') { if (field.name !== 'lostX' && field.name !== 'lostY') throw new Error('Client GameAux의 미연결 float 물리'); const bytes = aux.lostPosition(); return String(new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(field.name === 'lostX' ? 0 : 4, true)); }
    const value = aux[field.name]; // 누락된 실제 속성을 비트 연산으로 0으로 바꾸지 않는다.
    if (field.kind === 'bool') { if (typeof value !== 'boolean') throw new TypeError('Client GameAux bool 누락: ' + field.name); return String(Number(value)); }
    if (!Number.isInteger(value) || value < (field.kind === 'i32' ? -0x80000000 : 0) || value > (field.kind === 'i32' ? 0x7fffffff : field.kind === 'u8' ? 0xff : 0xffffffff)) throw new RangeError('Client GameAux 정수 범위 오류: ' + field.name);
    return String(value >>> 0);
}

// 실제 표면·finder·진단·수입 헤더의 여덟 대응 값을 읽는다. 건설 기록 TYPE은 별도 비교한다.
export function readCppComparableClientOwners(gameplay, storage) {
    if (!(gameplay instanceof ClientGameplayGlobals) || !(storage instanceof RawSurfaceStorage) || gameplay.gameAux() !== storage.gameAux) throw new TypeError('Client 별도 소유자의 같은 실제 전역 필요');
    const income=gameplay.gameAux().contentIncomeHeader;
    const values=[storage.containedGumpType,storage.containedUiEvent,storage.contentType,gameplay.finder.containedType,storage.residenceMaximumScan,income.message,income.protocol,income.length];
    // 잘못되거나 누락된 값이 비트 연산으로 0이 되지 않도록 원래 폭을 먼저 검사한다.
    const limits=[[0,0xffffffff],[0,0xffffffff],[0,0xffffffff],[0,0xffffffff],[-0x80000000,0x7fffffff],[0,255],[0,255],[0,65535]];
    for (const [index,value] of values.entries()) if (!Number.isInteger(value) || value < limits[index][0] || value > limits[index][1]) throw new RangeError('Client 별도 소유자의 원래 폭 오류: '+index); // 각 값의 해당 범위를 개별 판정한다.
    return values.map(value=>value>>>0);
}

// 같은 실제 Client 전역을 조회한다. SP Get·난수·시각·캐시 생성기는 호출하지 않는다.
export function dumpCppComparableClientGlobals(gameplay, sp, { gameAux = false, gameAuxArrays = false, gameAuxWire = false } = {}) {
    if (!(gameplay instanceof ClientGameplayGlobals) || !(sp instanceof ScrambledSpStore)) throw new TypeError('실제 Client 지형/SP 소유자 누락');
    if (gameAuxArrays && !gameAux) throw new TypeError('배열 관측에는 같은 GameAux 필드가 필요하다');
    if (gameAuxWire && !gameAuxArrays) throw new TypeError('송신 관측에는 같은 GameAux 배열이 필요하다');
    const stamp = gameplay.terrainStamp(), bitmap = gameplay.terrainBitmaps(); // 생성자에서 확보한 같은 장기 객체다.
    const rows = [
        ['netstorm_client_globals', gameAuxWire ? 4 : gameAuxArrays ? 3 : gameAux ? 2 : 1],
        ['terrainStamp', stamp.islandType, stamp.edgeType, stamp.fringeType, stamp.noRegion, stamp.fringePrefixFlags],
        ['terrainVariants', stamp.variants === null ? 0 : 1, ...(stamp.variants ?? [])],
        ['terrainBitmap', bitmap.initialized, bitmap.fringeType],
        ['terrainClassified', ...bitmap.classified],
        ['spPhysical', Number(sp.initialized), sp.offset, sp.trackingOffset, Number(sp.firstPoolReady)],
        ['spPermutation', ...sp.permutation()],
        ['spPools', ...sp.pools()],
    ]; // 모든 실제 물리 원소를 생략·해시화 없이 보존한다.
    if (gameAux) rows.push(['gameAux', ...CPP_GAME_AUX_FIELDS.map(field => gameAuxBits(gameplay.gameAux(), field))]); // 명시 관측한 실행에서만 같은 현재 보조 전역을 읽는다.
    if (gameAuxArrays) { // 같은 장기 객체의 실제 배열을 전체 읽고 부동소수는 저장 비트 그대로 출력한다.
        const aux = gameplay.gameAux(), central = aux.centralPosition(), bits = new DataView(central.buffer, central.byteOffset, central.byteLength);
        rows.push(['missionSettings', ...aux.missionSettings()], ['worldDecorationTypes', ...aux.worldDecorationTypes], ['manoSpellTypes', ...aux.manoSpellTypes], ['centralPosition', bits.getUint32(0, true), bits.getUint32(4, true)], ['typeUse', ...aux.typeUse()]);
    }
    if (gameAuxWire) { // 같은 장기 헤더·압축·삭제 상태와 반환 크기 뒤까지 전송 버퍼를 읽는다.
        const aux=gameplay.gameAux(), tx=aux.squidTransmission, path=aux.pathPacketHeader, battle=aux.battleStartPeerHeader();
        if (!Number.isInteger(tx.compress) || tx.compress < -0x80000000 || tx.compress > 0x7fffffff) throw new RangeError('Client 전송 압축 signed DWORD 오류');
        const headers=[aux.gunProcessHeader,aux.flyerProcessHeader,aux.sunAviaryHeader,aux.windAviaryHeader,aux.rainAviaryHeader,aux.bombTimerHeader,aux.daisProcessHeader,aux.constructionHeader,aux.rotateAnimationHeader,aux.fireAnimationHeader,aux.constructionRequestHeader,aux.packet0cHeader()];
        const triples=[tx.forms.dependency,tx.forms.content,tx.forms.deletion,tx.update,tx.compressed,tx.sharedRegular];
        rows.push(['wireHeaderBytes',...headers.flatMap(header=>[...header])], ['wireHeaderValues',aux.bombTimerInitialLength,aux.constructionRequestLength,aux.packet0cInitialLength,path.packetId,path.packetFlags,path.packetLength,battle.message,battle.protocol,battle.length],
            ['transmissionHeaders',...triples.flatMap(header=>[header.message,header.protocol,header.length])], ['transmissionState',tx.deletion.sid,tx.deletion.token,tx.compress>>>0,tx.clientSidAllowed,tx.sameOwnerEnabled,tx.lastOwner,tx.compressedCount,tx.compressedBytes,tx.syncTarget], ['transmissionBuffer',...tx.buffer]);
    }
    const text = rows.map(row => row.join('\t')).join('\n') + '\n'; // C++ 관측기와 같은 십진 TSV다.
    parseCppClientGlobals(text); // 잘못된 JS 상태를 비교 가능한 정상 덤프로 발행하지 않는다.
    return text;
}
