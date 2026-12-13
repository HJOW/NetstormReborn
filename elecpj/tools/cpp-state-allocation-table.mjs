// 같은 C++ 실행의 빈 State 할당 입력을 결과 바이트와 구분해 검증/공급한다.
import {parseCppTimeTape} from './cpp-time-tape.mjs';

// 정규화되지 않은 십진 정수는 거부하고 실제 원문 폭만 허용한다.
function integer(text,min,max){if(!/^(?:0|[1-9][0-9]*)$/u.test(text))throw new Error('State 할당 관측 정수 형식 오류');const value=Number(text);if(!Number.isSafeInteger(value)||value<min||value>max)throw new RangeError('State 할당 관측 정수 범위 오류');return value;}

// 원시 파일의 정상 마감·호출 순서와 같은 시각/프레임 위치를 교차 검증한다.
export function parseCppStateAllocationTable(input,{timeTape,frameTable}={}){
    const lines=new TextDecoder('utf-8',{fatal:true}).decode(input).split('\n');
    if(lines.pop()!==''||lines.shift()!=='netstorm_state_allocation\t1')throw new Error('State 할당 관측 머리/개행 오류');
    const end=lines.pop()?.split('\t'),rows=[]; // 실제 원문 행과 정상 종료를 분리한다.
    if(end?.length!==2||end[0]!=='end')throw new Error('State 할당 관측 정상 마감 누락');
    const calls=integer(end[1],0,Number.MAX_SAFE_INTEGER),total=timeTape?parseCppTimeTape(timeTape).calls:Number.MAX_SAFE_INTEGER;
    for(const line of lines){ // 관측을 정렬하거나 빠진 입력을 보충하지 않는다.
        const cells=line.split('\t');if(cells.length!==8)throw new Error('State 할당 관측 열 수 오류');
        const row={sequence:integer(cells[0],1,Number.MAX_SAFE_INTEGER),frame:integer(cells[1],0,0xffffffff),phase:integer(cells[2],0,0xffffffff),offset:integer(cells[3],0,total),site:integer(cells[4],0,1),slot:integer(cells[5],0,0xffffffff),size:integer(cells[6],28,28),data:cells[7]}; // site0은 Native 슬롯, site1은 일반 Session의 미지정 슬롯이다.
        if(row.sequence!==rows.length+1||(rows.length&&row.offset<rows.at(-1).offset)||(row.phase>2&&!(row.phase===0xffffffff&&row.frame===0))||(row.site===0?row.slot>=9:row.slot!==0xffffffff)||!/^[0-9a-f]{56}$/u.test(row.data))throw new Error('State 할당 관측 순서/위치/입력 오류');
        if(frameTable){
            const boundaries=frameTable.rows;let low=0,high=boundaries.length; // 같은 offset 직전의 실제 경계를 찾는다.
            while(low<high){const middle=Math.floor((low+high)/2);if(boundaries[middle].offset<=row.offset)low=middle+1;else high=middle;} // 시각 테이프를 전개하거나 시계를 읽지 않는다.
            const boundary=boundaries[low-1];if(boundary?boundary.frame!==row.frame||boundary.phase!==row.phase:row.frame!==0||row.phase!==0xffffffff)throw new Error('State 할당 관측의 같은 실행 프레임 불일치');
        }
        rows.push(row);
    }
    if(rows.length!==calls)throw new Error('State 할당 관측 정상 마감 수 불일치');return{calls,rows};
}

// 관측된 할당 입력만 원래 초기화 앞에 공급하며 게임 결과/프레임은 바꾸지 않는다.
export class CppStateAllocationTapeSource{
    #rows;#where;#position=0; // 원문 사본과 동기 현재 위치, 이미 소비한 실제 입력 수다.
    // 외부 표를 복사하고 현재 프레임/게임 시각 위치만 읽는 장치를 결속한다.
    constructor(table,where){if(!table||table.calls!==table.rows?.length||typeof where!=='function')throw new TypeError('State 할당 공급원의 실제 표/위치 필요');this.#rows=table.rows.map(row=>({...row}));this.#where=where;}
    // 외부 변조가 원래 입력을 바꾸지 못하게 독립 사본을 반환한다.
    peek(){const row=this.#rows[this.#position];return row?{...row}:null;}
    // 기록을 소비하거나 시계를 읽지 않고 남은 수만 반환한다.
    progress(){return{consumed:this.#position,remaining:this.#rows.length-this.#position};}
    // 위치/호출자/슬롯/출력 폭이 모두 맞을 때만 실제 할당 입력 한 건을 복사한다.
    fill(bytes,site,slot){
        const row=this.#rows[this.#position],where=this.#where();
        if(!row||!where||!(bytes instanceof Uint8Array)||bytes.length!==row.size||site!==row.site||slot!==row.slot||['frame','phase','offset'].some(key=>where[key]!==row[key]))throw new Error('State 할당 재생의 실제 호출/위치 불일치');
        for(let index=0;index<bytes.length;index++){bytes[index]=Number.parseInt(row.data.slice(index*2,index*2+2),16);} // State 초기화 이전의 실제 입력만 쓰며 원문 초기화는 caller가 수행한다.
        this.#position++;return bytes;
    }
    // 접두 종료와 전체 입력 소비 완료를 구별한다.
    assertComplete(){if(this.#position!==this.#rows.length)throw new Error('State 할당 실제 입력 미소비');}
}
