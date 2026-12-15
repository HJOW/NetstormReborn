// EL-9-03 후보: 현재 풀·공간 해시·spot을 원래 물리 순서로 읽는다.
import {SidPool} from '../../webpj/www/core/sid-pool.js';
import {SquidHash} from '../../webpj/www/core/squid-hash.js';

// 원문 길이와 모든 BYTE의 소문자 hex를 쌍으로 제공한다.
function bytesFields(value) {
    if (!(value instanceof Uint8Array)) throw new TypeError('표면 공간 BYTE 배열 오류');
    return [value.length,Buffer.from(value.buffer,value.byteOffset,value.byteLength).toString('hex')];
}

// 저장소 복사 API만 읽으며 자유 목록 변경·월드 대여·시각/난수 호출을 하지 않는다.
export function dumpCppSurfaceSpatial(pool,hash,spots) {
    if (!(pool instanceof SidPool) || !(hash instanceof SquidHash) || !(spots instanceof Uint8Array)) throw new TypeError('실제 표면 공간 owner 필요');
    const raw=pool.bytes(); // 실제 전체 풀을 보호된 읽기 사본으로 얻는다.
    if (!pool.capacity || raw.length !== pool.capacity*pool.layout.stride || raw.length>4000000 || spots.length!==65536) throw new RangeError('표면 공간 관측 물리 크기 오류');
    const rows=[['netstorm_surface_spatial',1],['pool',pool.capacity,pool.layout.stride,pool.freeCount,pool.predictableCursor,pool.firstFree(false),pool.firstFree(true),pool.tail(false),pool.tail(true)],['poolBytes',...bytesFields(raw)]];
    for (const client of [false,true]) { // 서버·클라이언트 삭제 기록의 모든 SID/type을 읽는다.
        const entries=pool.deletions(client); rows.push(['deletions',Number(client),entries.length,...entries.flatMap(entry=>[entry.sid,entry.type])]);
    }
    rows.push(['hashSelected',hash.selected]);
    for (let level=0;level<4;level+=1) { // 네 개 공간 해시의 모든 실제 WORD를 순서대로 읽는다.
        const entries=hash.entries(level); rows.push(['hash',level,entries.length,...entries]);
    }
    rows.push(['spots',...bytesFields(spots)]);
    return rows.map(row=>row.join('\t')).join('\n')+'\n';
}

// 정규 십진 문자열과 실제 폭 상한만 허용한다.
function bounded(value,maximum) {
    return typeof value==='string' && /^(?:0|[1-9][0-9]*)$/u.test(value) && value.length<=String(maximum).length && Number(value)<=maximum;
}

// 관측한 풀/삭제 장부/네 단계/spot의 크기·순서·원문을 엄격히 검사한다.
export function parseCppSurfaceSpatial(text) {
    if (typeof text!=='string' || !text.endsWith('\n') || text.includes('\r')) throw new Error('공간 관측 개행 오류');
    const rows=text.slice(0,-1).split('\n').map(line=>line.split('\t'));
    if(rows.length!==11 || rows[0].join('\t')!=='netstorm_surface_spatial\t1') throw new Error('공간 관측 판번호/행 수 오류');
    const pool=rows[1];
    if(pool.length!==9 || pool[0]!=='pool' || !bounded(pool[1],65535) || Number(pool[1])===0 || !bounded(pool[2],100) || Number(pool[2])===0 || pool.slice(3,5).some(value=>!bounded(value,0xffffffff)) || pool.slice(5).some(value=>!bounded(value,65535))) throw new Error('공간 풀 메타 오류');
    const checkBytes=(row,name,max)=>{ // hex 전체 길이와 바이트를 확인한다.
        if(row.length!==3 || row[0]!==name || !bounded(row[1],max) || /[^0-9a-f]/u.test(row[2]) || row[2].length!==Number(row[1])*2) throw new Error('공간 BYTE 오류: '+name);
    };
    checkBytes(rows[2],'poolBytes',4000000);
    if(Number(rows[2][1])!==Number(pool[1])*Number(pool[2])) throw new Error('공간 풀 크기 불일치');
    for(let index=0;index<2;index+=1) { // 삭제 장부의 두 영역, 20개와 실제 DWORD를 모두 검증한다.
        const row=rows[3+index];
        if(row.length!==43 || row[0]!=='deletions' || row[1]!==String(index) || row[2]!=='20' || row.slice(3).some(value=>!bounded(value,0xffffffff))) throw new Error('공간 삭제 기록 오류');
    }
    if(rows[5].length!==2 || rows[5][0]!=='hashSelected' || !bounded(rows[5][1],3)) throw new Error('공간 해시 선택 오류');
    for(let level=0;level<4;level+=1) { // 각 단계의 실제 정사각 WORD 크기와 모든 원소를 검사한다.
        const row=rows[6+level], count=[65536,16384,4096,256][level];
        if(row.length!==count+3 || row[0]!=='hash' || row[1]!==String(level) || row[2]!==String(count) || row.slice(3).some(value=>!bounded(value,65535))) throw new Error('공간 해시 표 오류');
    }
    checkBytes(rows[10],'spots',65536);
    if(rows[10][1]!=='65536') throw new Error('공간 spot 크기 불일치');
    return rows;
}
