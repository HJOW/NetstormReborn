// 실제 Client 연결표와 노드 수명 관계를 원래 관측 형식으로 읽는다.
import {RawConnectionRegistry} from '../../webpj/www/core/raw-connection-registry.js';

// 현재 DWORD의 원래 비트 폭을 검사한다.
function word(value) {
    if(!Number.isInteger(value)||value<0||value>0xffffffff) throw new RangeError('연결 관측 DWORD 오류');
    return value;
}
// 지연 큐의 현재 대기 수(열13)다. 대기 수를 알려 주지 않는 대역은 합성하지 않고 거부한다.
// 지연 큐 대기 항목을 C++ 관측기와 같은 `sender:selectedType:deadline비트16hex:packet hex`로 쉼표 연결한다. 비면 '-'다.
function delayContent(queue) {
    if(typeof queue.snapshot!=='function') throw new TypeError('지연 큐 내용 관측 장치 필요');
    const view=new DataView(new ArrayBuffer(8)),entries=queue.snapshot();
    if(entries.length===0) return '-';
    return entries.map(entry=>{view.setFloat64(0,entry.deadline,false);return `${entry.sender>>>0}:${entry.selectedType>>>0}:${[...new Uint8Array(view.buffer)].map(byte=>byte.toString(16).padStart(2,'0')).join('')}:${Buffer.from(entry.packet).toString('hex')}`;}).join(',');
}
function delayPending(queue) {
    if(typeof queue.pending!=='function') throw new TypeError('지연 큐 대기 수 관측 장치 필요');
    const count=queue.pending();if(!Number.isInteger(count)||count<0||count>99) throw new RangeError('지연 큐 대기 수 범위');return count;
}
// 지정 token의 NULL·미등록·살아 있는 노드를 실제 등록소에서만 읽는다.
function nodeRow(registry,kind,index,token,version) {
    if(!token)return ['node',kind,index,0,0,...Array(version===3?10:version===2?9:8).fill('-')];
    if(!registry.owns(token))return ['node',kind,index,token,1,...Array(version===3?10:version===2?9:8).fill('-')];
    const node=registry.node(token); // 가상 장치나 소켓을 호출하지 않는다.
    if(!(node.address instanceof Uint8Array)||node.address.length!==20||typeof node.delayed!=='boolean') throw new TypeError('연결 노드 물리 오류');
    return ['node',kind,index,token,2,...[node.flags,node.sender,node.received,node.heartbeat,node.depth].map(word),Number(node.delayed),Number(node.delayQueue!=null),Buffer.from(node.address).toString('hex'),...(version>=2?[node.delayQueue!=null?delayPending(node.delayQueue):'-']:[]),...(version===3?[node.delayQueue!=null?delayContent(node.delayQueue):'-']:[])];
}
// 실제 표22·22·32와 현재 노드 필드를 읽기만 한다.
export function dumpCppConnectionRegistry(registry,version=1) { // 판 2만 열13(지연 큐 대기 수)을 더하며 기본은 기존 13열 판 1이다.
    if(version!==1&&version!==2&&version!==3) throw new RangeError('연결 관측 판번호');
    if(!(registry instanceof RawConnectionRegistry)) throw new TypeError('실제 연결 Registry 필요');
    const view=registry.cleanup(),rows=[['netstorm_connection_registry',version]]; // 같은 현재 표의 짧은 참조다.
    if(!(view.transceivers instanceof Uint32Array)||view.transceivers.length!==22||!(view.buffers instanceof Uint32Array)||view.buffers.length!==22||!(view.pending instanceof Uint32Array)||view.pending.length!==32) throw new TypeError('연결 표 물리 오류');
    rows.push(['transceivers',...view.transceivers],['buffers',...view.buffers],['pending',...view.pending],['registryMeta',word(view.pendingCount.value),word(view.synchronization.value)]);
    for(const [index,token] of view.transceivers.entries()) rows.push(nodeRow(registry,'transceiver',index,token,version)); // 양수 연결의 모든 칸이다.
    for(const [index,token] of view.pending.entries()) rows.push(nodeRow(registry,'pending',index,token,version)); // pending 0번도 보존한다.
    rows.push(nodeRow(registry,'sync',0,view.synchronization.value,version));
    const text=rows.map(row=>row.join('\t')).join('\n')+'\n';parseCppConnectionRegistry(text);return text;
}

// canonical DWORD만 받아서 잘못된 숫자를 정규화하지 않는다.
function bounded(text,max) {
    return typeof text==='string'&&/^(?:0|[1-9][0-9]*)$/u.test(text)&&text.length<=String(max).length&&Number(text)<=max;
}
// 표·노드의 모든 칸, NULL과 미등록, 토큰 공유 관계를 검사한다.
export function parseCppConnectionRegistry(text) {
    if(typeof text!=='string'||!text.endsWith('\n')||text.includes('\r')) throw new Error('연결 관측 개행 오류');
    const rows=text.slice(0,-1).split('\n').map(line=>line.split('\t'));
    if(rows.length!==60||!['netstorm_connection_registry\t1','netstorm_connection_registry\t2','netstorm_connection_registry\t3'].includes(rows[0].join('\t'))) throw new Error('연결 관측 판번호/행 수 오류');
    for(const [position,name,count] of [[1,'transceivers',22],[2,'buffers',22],[3,'pending',32],[4,'registryMeta',2]]) { // 세 원래 표와 현재 동기화/개수다.
        const row=rows[position];if(row.length!==count+1||row[0]!==name||row.slice(1).some(value=>!bounded(value,0xffffffff))) throw new Error('연결 관측 표 오류: '+name);
    }
    const seen=new Map(); // 같은 살아 있는 token의 반복 참조는 같은 현재 노드를 가리킨다.
    for(let index=0;index<55;index+=1) { // 양수22·pending32·동기화1을 전부 검사한다.
        const row=rows[5+index],kind=index<22?'transceiver':index<54?'pending':'sync',slot=index<22?index:index<54?index-22:0,token=index<22?rows[1][1+index]:index<54?rows[3][1+slot]:rows[4][2];
        const width={1:13,2:14,3:15}[rows[0][1]]; // 판 2는 열13에 지연 큐 대기 수, 판 3은 열14에 대기 항목 내용이 있다.
        if(row.length!==width||row[0]!=='node'||row[1]!==kind||row[2]!==String(slot)||row[3]!==token||!bounded(row[4],2)) throw new Error('연결 관측 노드/토큰 오류');
        if(row[4]==='2') {
            if(token==='0'||row.slice(5,10).some(value=>!bounded(value,0xffffffff))||!bounded(row[10],1)||!bounded(row[11],1)||!/^[0-9a-f]{40}$/u.test(row[12])||(width>=14&&((row[13]==='-')!==(row[11]==='0')||(row[13]!=='-'&&!bounded(row[13],99))))||(width===15&&!/^(?:-|\d+:\d+:[0-9a-f]{16}:(?:[0-9a-f]{2})*(?:,\d+:\d+:[0-9a-f]{16}:(?:[0-9a-f]{2})*)*)$/u.test(row[14]))) throw new Error('연결 관측 노드 물리 오류');
        } else if((row[4]==='0')!==(token==='0')||row.slice(5).some(value=>value!=='-')) throw new Error('연결 관측 노드 생존 오류');
        const prior=seen.get(token); // 실제로 같은 token이면 동일 생존 상태와 노드 값이어야 한다.
        if(prior&&prior!==row.slice(4).join('\t')) throw new Error('연결 관측 공유 관계 오류');seen.set(token,row.slice(4).join('\t'));
    }
    return rows;
}
