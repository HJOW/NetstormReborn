// 실제 ChunkMap의 고정 256칸과 현재 치수를 C++ 독립 관측 형식으로 읽는다.
import {ChunkMap} from '../../webpj/www/assets/territory.js';
// 정규 unsigned 텍스트와 명시된 최대값만 허용한다.
function unsigned(value,max) { return typeof value==='string'&&/^(?:0|[1-9][0-9]*)$/u.test(value)&&value.length<=10&&Number(value)<=max; }
// 원래 signed DWORD를 숫자로 정규화하지 않고 범위를 검증한다.
function signed(value) { return typeof value==='string'&&/^(?:0|-?[1-9][0-9]*)$/u.test(value)&&value.length<=11&&Number(value)>=-2147483648&&Number(value)<=2147483647; }
// 헤더·모드·치수와 고정 순서·각 BYTE·signed 순번의 전체 폭을 검증한다.
export function parseCppChunkMap(text) {
    if(typeof text!=='string'||!text.endsWith('\n')||text.includes('\r')) throw new Error('청크 원문 개행 오류');
    const rows=text.slice(0,-1).split('\n').map(row=>row.split('\t'));
    if(rows.length!==258||rows[0].join('\t')!=='netstorm_chunk_map\t1') throw new Error('청크 원문 판번호/행 오류');
    const map=rows[1];if(map.length!==4||map[0]!=='map'||!unsigned(map[1],0xffffffff)||!unsigned(map[2],16)||!unsigned(map[3],16)||map[2]==='0'||map[3]==='0') throw new Error('청크 지도 물리 오류');
    for(let index=0;index<256;index+=1) { // 현재 차원 밖을 포함한 원래 256행이다.
        const row=rows[index+2];if(row.length!==11||row[0]!=='entry'||row[1]!==String(index)||row.slice(2,10).some(value=>!unsigned(value,255))||!signed(row[10])) throw new Error('청크 항목 물리 오류');
    }
    return rows;
}
// 실제 저장소를 복사하거나 변경하지 않고 원래 전체 항목을 순서대로 읽는다.
export function dumpCppChunkMap(map) {
    if(!(map instanceof ChunkMap)||!Array.isArray(map.entries)||map.entries.length!==256) throw new TypeError('실제 청크 지도 소유자 누락');
    const rows=[['netstorm_chunk_map',1],['map',map.mode,map.xLength,map.yLength]];
    for(let index=0;index<256;index+=1) { // 대여 중인 고정 항목을 그대로 관측한다.
        const item=map.entries[index];if(!item||!(item.record instanceof Uint8Array)||item.record.length!==6) throw new TypeError('청크 항목 물리 누락');
        // 일반 영역 배치의 문자와 Native 섬 빌더가 저장한 BYTE를 같은 물리로 읽는다.
        const side=typeof item.side==='string'&&item.side.length<=1?(item.side.length?item.side.charCodeAt(0):0):item.side;
        if(!Number.isInteger(side)||side<0||side>255) throw new TypeError('청크 항목 방향 BYTE 오류');
        rows.push(['entry',index,item.island,side,...item.record,item.ordinal]);
    }
    const text=rows.map(row=>row.join('\t')).join('\n')+'\n';parseCppChunkMap(text);return text;
}
