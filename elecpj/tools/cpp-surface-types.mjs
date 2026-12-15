// 표면 TYPE 현재 물리를 C++ 관측 형식으로 읽고 손상된 원문을 거부한다.
const FLOATS = Object.freeze(['cost','range','airDamagePerSecond','damagePerSecond']); // 단정도 필드 순서다.
const SIGNED = Object.freeze(['maxHitPoints','zOrder','damageEffect','level','techBitIndex','theme','group','footX','footY','hotspotX','hotspotY','defaultFrame','useAirDamage','directions','frameCount']); // signed DWORD 순서다.
const UNSIGNED = Object.freeze(['constructorAddress','flags1','flags2','containerListFlags','contentListFlags']); // unsigned DWORD 순서다.
const TEXT = Object.freeze(['name','description','kind']); // 자산 이름 메타데이터와 구별하는 실제 세 문자열이다.

// unsigned 범위의 canonical 십진 문자열만 허용한다.
function validWord(value, max) {
    return /^(?:0|[1-9][0-9]*)$/u.test(value) && value.length <= String(max).length && Number(value) <= max;
}

// 판번호·연속 번호·30 DWORD·BOOL·문자열 원문의 폭을 검증한다.
export function parseCppSurfaceTypes(text) {
    if (typeof text !== 'string' || !text.endsWith('\n') || text.includes('\r')) throw new Error('TYPE 관측 개행 오류');
    const lines = text.slice(0,-1).split('\n').map(line => line.split('\t'));
    const header = lines.shift(); // 원래 표의 실제 크기를 별도로 유지한다.
    if (header?.length !== 3 || header[0] !== 'netstorm_surface_types' || header[1] !== '1' || !validWord(header[2],4096) || lines.length !== Number(header[2])) throw new Error('TYPE 관측 판번호/크기 오류');
    for (const [index,row] of lines.entries()) { // 마지막 원소와 모든 문자열 바이트를 검사한다.
        if (row.length !== 39 || row[0] !== 'type' || row[1] !== String(index) || row.slice(2,32).some(value => !validWord(value,0xffffffff)) || !validWord(row[32],1)) throw new Error('TYPE 관측 번호/숫자 오류');
        for (let column=33;column<39;column+=2) { // 각 문자열의 실제 길이와 소문자 hex를 독립 검증한다.
            if (!validWord(row[column],1048576) || !/^(?:[0-9a-f]{2})*$/u.test(row[column+1]) || row[column+1].length !== Number(row[column])*2) throw new Error('TYPE 관측 문자열 오류');
        }
    }
    return lines;
}

// 표현 가능한 binary32의 원시 비트를 읽으며 손실되는 NaN payload는 거부한다.
function floatBits(value) {
    if (typeof value !== 'number') throw new TypeError('TYPE 단정도 누락');
    const view = new DataView(new ArrayBuffer(8));
    view.setFloat64(0,value,true);
    const bits = view.getBigUint64(0,true), fraction = bits & 0xfffffffffffffn;
    if ((bits & 0x7ff0000000000000n) === 0x7ff0000000000000n && fraction !== 0n) {
        const payload = fraction >> 29n;
        if (payload === 0n || (fraction & 0x1fffffffn) !== 0n) throw new RangeError('TYPE NaN 비트 손실');
        return Number((bits >> 32n & 0x80000000n) | 0x7f800000n | payload);
    }
    view.setFloat32(0,value,true); return view.getUint32(0,true);
}

// 숫자 범위를 확인한 뒤 signed DWORD도 원래 비트로 반환한다.
function word(value, signed) {
    if (!Number.isInteger(value) || value < (signed ? -0x80000000 : 0) || value > (signed ? 0x7fffffff : 0xffffffff)) throw new RangeError('TYPE DWORD 범위 오류');
    return value >>> 0;
}

// 문자열의 UTF-8 바이트를 기록하며 손상된 UTF-16을 대체하지 않는다.
function textFields(value) {
    if (typeof value !== 'string' || !value.isWellFormed()) throw new TypeError('TYPE 문자열 오류');
    const bytes = Buffer.from(value,'utf8');
    if (bytes.length > 1048576) throw new RangeError('TYPE 문자열 상한 초과');
    return [bytes.length,bytes.toString('hex')];
}

// 실제 표 전체를 읽고 새 배열 외에는 상태를 만들거나 변경하지 않는다.
export function dumpCppSurfaceTypes(types) {
    if (!Array.isArray(types) || types.length > 4096) throw new TypeError('TYPE 실제 표 오류');
    const rows = [['netstorm_surface_types',1,types.length]];
    for (const [index,type] of types.entries()) { // 현재 가변 TYPE 각각의 모든 필드를 읽는다.
        if (!type || !Array.isArray(type.minUsage) || type.minUsage.length !== 3 || !Array.isArray(type.maxUsage) || type.maxUsage.length !== 3 || typeof type.fromAsset !== 'boolean') throw new TypeError('TYPE 원소/배열 오류');
        const floats = [...FLOATS.map(name => type[name]),...type.minUsage,...type.maxUsage];
        rows.push(['type',index,...floats.map(floatBits),...SIGNED.map(name => word(type[name],true)),...UNSIGNED.map(name => word(type[name],false)),Number(type.fromAsset),...TEXT.flatMap(name => textFields(type[name]))]);
    }
    const result = rows.map(row => row.join('\t')).join('\n')+'\n';
    parseCppSurfaceTypes(result); return result;
}
