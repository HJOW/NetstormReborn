// 실제 C++ 소켓 관측만 순서대로 소비하는 검사 장치다. OS/게임 성공/시각을 생성하지 않는다.

// 기록과 caller가 소유한 BYTE/배열을 분리해 검사 실패가 입력을 바꾸지 못하게 한다.
function copy(value){return structuredClone(value);}
// 기록된 실제 프레임/시각 위치만 받으며 Promise/자동 전진을 허용하지 않는다.
function position(value){if(!value||!['frame','phase','offset'].every(key=>Number.isSafeInteger(value[key])&&value[key]>=0)||![0,1,2,0xffffffff].includes(value.phase))throw new TypeError('C++ 소켓 재생의 동기 실제 위치 필요');return value;}

// 한 역할의 전체 API 순서를 단독 소유하며 조회로 기록을 전진시키지 않는다.
export class CppSocketTapeSource{
    #rows;#where;#at=0; // 원문 사본·실제 Clock/프레임 조회와 이미 소비한 API 수다.
    // 파서가 검증한 실제 표와 효과 없는 현재 위치 getter를 결속한다.
    constructor(table,where){if(!Array.isArray(table?.rows)||typeof where!=='function')throw new TypeError('C++ 소켓 실제 표/위치 조회 필요');this.#rows=copy(table.rows);this.#where=where;}
    // 다음 실제 사건의 독립 사본이며 읽기/시간 조회/소비를 실행하지 않는다.
    peek(){return this.#rows[this.#at]?copy(this.#rows[this.#at]):null;}
    // 현재 소비 수와 남은 수만 읽는다.
    progress(){return{consumed:this.#at,remaining:this.#rows.length-this.#at};}
    // 선택한 실제 API/핸들/인수/송신 BYTE가 모두 맞을 때만 한 번 소비한다.
    take(op,{socket=null,args=null,data=null}={}){
        const row=this.#rows[this.#at],where=position(this.#where());
        if(!row||row.op!==op||row.frame!==where.frame||row.phase!==where.phase||row.offset!==where.offset||socket!==null&&row.socket!==socket||args!==null&&row.args!==args||data!==null&&row.data!==data)throw new Error(`C++ 실제 소켓 재생 순서 불일치: API${this.#at+1}, 요청${op}, 관측${row?.op??'끝'}, 위치${where.frame}/${where.phase}/${where.offset}`);
        this.#at++;return copy(row);
    }
    // 원래 MOD 제한 장치가 실제 요청한 GetTickCount64 한 번의 반환만 소비한다.
    milliseconds(){return this.take('milliseconds',{socket:0n,args:'-',data:'-'}).result;}
    // 현재 범위의 정상 완료는 모든 실제 API를 소비한 경우만 인정한다.
    assertComplete(){if(this.#at!==this.#rows.length)throw new Error('C++ 소켓 재생의 미소비 실제 IO:'+String(this.#rows.length-this.#at));}
}
