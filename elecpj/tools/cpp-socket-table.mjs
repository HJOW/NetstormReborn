// 실제 C++ Winsock 관측의 순서·부분 BYTE·동일 실행 프레임 위치를 검증한다. IO/시계를 실행하지 않는다.
import {parseCppTimeTape} from './cpp-time-tape.mjs';

// 손실 없는 십진 문자열만 읽고 지정한 실제 정수 폭을 확인한다.
function integer(text,min=0n,max=0xffffffffn){if(!/^(?:0|-?[1-9][0-9]*)$/u.test(text))throw new Error('C++ 소켓 관측 정수 형식 오류');const value=BigInt(text);if(value<min||value>max)throw new RangeError('C++ 소켓 관측 정수 범위 오류');return value;}
// 원래 요청의 쉼표 필드를 고정 개수로 읽는다.
function numbers(text,count,min=0n,max=0xffffffffn){const cells=text.split(',');if(cells.length!==count)throw new Error('C++ 소켓 관측 인수 수 오류');return cells.map(value=>integer(value,min,max));}
// 미작성/없는 BYTE와 명시한 실제 16진 버퍼를 구별한다.
function bytes(text){if(text==='-')return new Uint8Array(0);if(!/^(?:[0-9a-f]{2})+$/u.test(text))throw new Error('C++ 소켓 관측 BYTE 형식 오류');return Uint8Array.from(Buffer.from(text,'hex'));}
// null과 빈 fd_set·실제 핸들 순서를 보존하고 중복/크기 초과를 거부한다.
function socketSet(text){if(text==='-')return null;if(!/^\[(?:[0-9]+(?:,[0-9]+)*)?\]$/u.test(text))throw new Error('C++ 소켓 관측 select 집합 오류');const body=text.slice(1,-1),values=body?body.split(',').map(value=>integer(value,0n,0xffffffffffffffffn)):[];if(values.length>64||new Set(values).size!==values.length)throw new Error('C++ 소켓 관측 select 집합 범위 오류');return values;}
// 같은 read/write/error 위치의 세 집합만 읽는다.
function socketSets(text){const cells=text.split('/');if(cells.length!==3)throw new Error('C++ 소켓 관측 select 집합 수 오류');return cells.map(socketSet);}
// 실제 한 행의 API 인수와 반환/부분 BYTE를 대조한다.
function operation(row){
    const {op,result,error,args,data}=row;let parsed; // API마다 반환 폭이 달라 인수는 해당 분기에서만 읽는다.
    if(op==='select'){
        const cells=args.split(';');if(cells.length!==3)throw new Error('C++ 소켓 관측 select 인수 오류');integer(cells[0],-0x80000000n,0x7fffffffn);if(cells[1]!=='-')numbers(cells[1],2,-0x80000000n,0x7fffffffn);
        const before=socketSets(cells[2]),after=socketSets(data);if(result< -1n||result>192n)throw new Error('C++ 소켓 관측 select 반환 범위 오류');
        for(let index=0;index<3;index++){if((before[index]===null)!==(after[index]===null)||after[index]?.some(socket=>!before[index].includes(socket)))throw new Error('C++ 소켓 관측 select 결과 집합 불일치');} // 원래 요청하지 않은 핸들을 결과에 추가하지 않는다.
        const ready=after.reduce((count,set)=>count+(set?.length??0),0);if((result===0n&&ready)||(result>0n&&!ready))throw new Error('C++ 소켓 관측 select 준비 결과 불일치'); // 준비0과 양수 결과의 실제 집합을 서로 바꾸지 않는다.
        return{before,after};
    }
    const payload=bytes(data); // select 외의 API만 원래 BYTE 버퍼를 가진다.
    if(['send','recv'].includes(op)){
        parsed=numbers(args,2);const wanted=Number(parsed[0]);if(!wanted||wanted>0x7fffffff||result< -1n||result>parsed[0])throw new Error('C++ 소켓 관측 IO 반환 범위 오류');
        if(payload.length!==(op==='send'?wanted:Math.max(0,Number(result))))throw new Error('C++ 소켓 관측 IO BYTE 길이 불일치');
        return{wanted,flags:Number(parsed[1]),bytes:payload};
    }
    if(op==='socket'){parsed=numbers(args,3);if(payload.length||result< -1n)throw new Error('C++ 소켓 관측 생성 반환 오류');return{parameters:parsed};}
    if(['connect','bind'].includes(op)){parsed=numbers(args,1);if(payload.length!==Number(parsed[0]))throw new Error('C++ 소켓 관측 주소 길이 불일치');}
    else if(op==='accept'){parsed=numbers(args,2);if(result< -1n||payload.length!==(result<0n?0:Number(parsed[0]<parsed[1]?parsed[0]:parsed[1])))throw new Error('C++ 소켓 관측 수락 주소 불일치');return{capacity:Number(parsed[0]),size:Number(parsed[1]),bytes:payload};}
    else if(op==='ioctl'){parsed=numbers(args,3,-0x80000000n,0xffffffffn);if(payload.length)throw new Error('C++ 소켓 관측 ioctl BYTE 오류');}
    else if(op==='listen'){parsed=numbers(args,1);if(payload.length)throw new Error('C++ 소켓 관측 listen BYTE 오류');}
    else if(op==='close'){if(args!=='-'||payload.length)throw new Error('C++ 소켓 관측 close 인수 오류');}
    else if(op==='milliseconds'){if(args!=='-'||payload.length||result<0n||error)throw new Error('C++ 소켓 관측 실제 대기 시각 오류');return{};}
    else throw new Error('C++ 소켓 관측 미지원 API:'+op);
    if(result!==0n&&result!== -1n)throw new Error('C++ 소켓 관측 API 반환 오류');return{parameters:parsed??[],bytes:payload};
}

// 정상 마감한 한 실행만 읽는다. frames/time을 주면 모든 행의 실제 위치까지 대조한다.
export function parseCppSocketTable(text,{frames=null,time=null}={}){
    if(typeof text!=='string')throw new TypeError('C++ 소켓 관측 문자열 필요');if(Boolean(frames)!==Boolean(time))throw new Error('C++ 소켓 관측에는 같은 프레임/시각 쌍이 필요');
    const lines=text.replaceAll('\r\n','\n').trimEnd().split('\n'),last=lines.pop()?.split('\t'),rows=[],tape=time?parseCppTimeTape(time):null; // 압축 시각 기록은 펼치지 않는다.
    if(lines.shift()!=='netstorm_socket_table\t1'||last?.length!==2||last[0]!=='end'||integer(last[1],0n,BigInt(Number.MAX_SAFE_INTEGER))!==BigInt(lines.length))throw new Error('C++ 소켓 관측 머리/정상 마감 오류');
    let previousOffset=0,boundary=0; // 원래 API 순서와 이미 지난 마지막 프레임 경계다.
    for(const line of lines){ // 같은 시각 위치에서 일어난 여러 IO도 합치지 않고 실제 순서대로 남긴다.
        const cells=line.split('\t');if(cells.length!==10)throw new Error('C++ 소켓 관측 행 폭 오류');
        const sequence=Number(integer(cells[0],1n,BigInt(Number.MAX_SAFE_INTEGER))),frame=Number(integer(cells[1])),phase=Number(integer(cells[2])),offset=Number(integer(cells[3],0n,BigInt(Number.MAX_SAFE_INTEGER))),socket=integer(cells[5],0n,0xffffffffffffffffn),result=integer(cells[6],-1n,0x7fffffffffffffffn),error=Number(integer(cells[7]));
        if(sequence!==rows.length+1||![0,1,2,0xffffffff].includes(phase)||offset<previousOffset||(result>=0n&&error))throw new Error('C++ 소켓 관측 순서/오류 불일치');previousOffset=offset;
        if(frames){
            if(offset>tape.calls)throw new Error('C++ 소켓 관측 시각 기록 밖 위치');while(boundary+1<frames.rows.length&&frames.rows[boundary+1].offset<=offset)boundary++; // 두 테이프의 이미 소비한 위치만 함께 전진한다.
            const current=frames.rows[boundary];if(!current||current.offset>offset||current.frame!==frame||current.phase!==phase)throw new Error('C++ 소켓 관측 프레임 위치 불일치');
        }
        const row={sequence,frame,phase,offset,op:cells[4],socket,result,error,args:cells[8],data:cells[9]};row.parsed=operation(row);rows.push(row);
    }
    return{rows};
}
