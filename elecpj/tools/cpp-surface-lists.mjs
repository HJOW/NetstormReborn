// 실제 정적 SID 목록과 섬 원문을 독립 C++ 관측 형식으로 읽는다.
import {RawStateSidLists} from '../../webpj/www/core/raw-state-sid-lists.js';

// 이름과 물리 용량은 원래 정적 생성 순서다.
const LISTS=Object.freeze([['factories',500],['dudes',30],['outposts',100],['providers',256],['geysers',100],['priests',16],['residences',50],['temples',20]]);
// 정규 DWORD 텍스트인지 검사하며 signed 음수나 범위 밖 숫자를 정규화하지 않는다.
function word(value) { return typeof value==='string'&&/^(?:0|[1-9][0-9]*)$/u.test(value)&&value.length<=10&&Number(value)<=0xffffffff; }
// 순서·정수 폭·고정 길이·전체 섬 바이트를 검증한다.
export function parseCppSurfaceLists(text) {
    if(typeof text!=='string'||!text.endsWith('\n')||text.includes('\r')) throw new Error('표면 목록 개행 오류');
    const rows=text.slice(0,-1).split('\n').map(row=>row.split('\t'));
    if(rows.length!==11||rows[0].join('\t')!=='netstorm_surface_lists\t1') throw new Error('표면 목록 판번호/행 오류');
    if(rows[1].length!==22||rows[1][0]!=='registry'||rows[1][1]!=='20'||rows[1].slice(2).some(value=>!word(value))) throw new Error('SID 등록 표 물리 오류');
    for(let index=0;index<LISTS.length;index+=1) { // 고정 여덟 목록과 비활성 꼬리 전부 검사한다.
        const [name,capacity]=LISTS[index],row=rows[index+2];
        if(row.length!==capacity+4||row[0]!=='list'||row[1]!==name||!word(row[2])||row[3]!==String(capacity)||row.slice(4).some(value=>!word(value))) throw new Error('SID 목록 물리 오류: '+name);
    }
    const islands=rows[10];
    if(islands.length!==3||islands[0]!=='islands'||islands[1]!=='3204'||!/^[0-9a-f]{6408}$/u.test(islands[2])) throw new Error('섬 기록 물리 오류');
    return rows;
}
// 실제 소유 배열만 읽고 World 대여·상태 쓰기는 수행하지 않는다.
export function dumpCppSurfaceLists(lists,islands) {
    if(!(lists instanceof RawStateSidLists)||!(islands instanceof Uint8Array)||islands.length!==3204) throw new TypeError('표면 목록 실제 소유자 누락');
    const rows=[['netstorm_surface_lists',1],['registry',20,...lists.registeredHeaders]];
    for(const [name,capacity] of LISTS) { // 현재 정적 저장소와 전체 물리만 순서대로 빌린다.
        const list=lists[name];
        if(list.storage()!==list.entries||list.entries.length!==capacity||list.readCount()!==list.count) throw new Error('정적 SID 목록 독립 물리 누락');
        rows.push(['list',name,list.count,capacity,...list.entries]);
    }
    rows.push(['islands',islands.length,Buffer.from(islands).toString('hex')]);
    const text=rows.map(row=>row.join('\t')).join('\n')+'\n';parseCppSurfaceLists(text);return text;
}
