// CPP/JS 양쪽에 그대로 전달할 주소·응답 경계 입력이다. 구현의 결과/기대값은 계산하지 않는다.
// 원문 BYTE 문자열의 고정 hex다.
const hex=(value)=>Buffer.from(value,'latin1').toString('hex');
// 각 응답 필드의 선택 폭만 기록한다.
function put(bytes,at,value,width=4) { for(let byte=0;byte<width;byte++)bytes[at+byte]=value>>>(8*byte); } // little endian 필드 입력이다.
// 서버 문자열 두 개·존 두 개·친구 한 개를 가진10.78/10.71 고정 응답 입력이다.
function packet(compact=false) {
    const names=['tcp,127.0.0.1:47624;Local;1','x\0ignored'],rootLength=2+names.reduce((sum,name)=>sum+2+name.length,0),stride=compact?3:47,bytes=new Uint8Array(20+rootLength+2*stride+5).fill(0xaa);bytes.set([1,15]);put(bytes,2,bytes.length,2);put(bytes,4,10,2);put(bytes,6,compact?71:78,2);bytes[9]=0xfe;bytes[10]=2;bytes[11]=1;put(bytes,12,rootLength);put(bytes,16,0xfedcba98);bytes[20]=0;bytes[21]=2;let at=22;
    for(const name of names){bytes[at++]=name.length>>>8;bytes[at++]=name.length;for(let byte=0;byte<name.length;byte++)bytes[at++]=name.charCodeAt(byte);} // 실제 network WORD 목록을 작성한다.
    for(let index=0;index<2;index++){const start=20+rootLength+index*stride;bytes.set([index+1,0x80+index,0xff-index],start);if(!compact){bytes.set([90+index,0],start+3);put(bytes,start+43,0x80000000+index);}} // 같은 두 존의 실제 기록 입력이다.
    const friend=20+rootLength+2*stride;bytes[friend]=1;put(bytes,friend+1,0x12345678);return bytes;
}
// 결과와 별개인 독립 입력 목록이다. JS tests도 이 입력만 재사용하고 CPP 기대행을 읽는다.
export function rootLoginInputs() {
    const inputs=[];
    for(const [name,value,port,configured] of [['empty','',0,47624],['plain','localhost',0,-1],['digits','localhost:123tail:456',0,7],['failed-colon','a:no:b:53end',0,7],['empty-host',':9',0,7],['override','abc:0',99,7],['wrapped','abc:4294967297',0,7],['nul','abc\0:9',0,47624],['79','a'.repeat(79),0,7],['80','a'.repeat(80),0,7],['default-override','localhost',88,7]])inputs.push({kind:'endpoint',name,data:hex(value),a:port,b:configured}); // 각 C문자열 경계를 독립 실행한다.
    for(const [name,value,a,b] of [['valid','tcp,127.0.0.1;Local; +123x\n-99',80,80],['none','no separators',4,5],['single','abc;xyz',80,80],['short','abcdef;name\x80;4294967295',3,4],['empty',';;-5',0,0],['nul','host;name\0;12',4,5],['large','x;y;'+'9'.repeat(90),80,80]])inputs.push({kind:'record',name,data:hex(value),a,b}); // 목적지 크기와 좁은 상위BYTE를 포함한다.
    const full=packet(),compact=packet(true),reply=(name,bytes,a=23,b=432)=>inputs.push({kind:'reply',name,data:Buffer.from(bytes).toString('hex'),a,b});reply('full',full);reply('compact',compact);reply('refresh',compact,28);reply('version-denied',compact);reply('short-version',compact.slice(0,6));reply('short-after-clear',compact.slice(0,17));reply('short-server',compact.slice(0,24));reply('short-zone',compact.slice(0,compact.length-5));reply('short-target',full,23,148);reply('server-failure',compact);reply('save-failure',compact);const extended=compact.slice();put(extended,2,extended.length-1,2);reply('not-compact',extended);const negative=full.slice();negative[10]=negative[11]=255;reply('negative-count',negative);const rootLimit=full.slice();put(rootLimit,12,1);reply('root-limit',rootLimit);
    const long=new Uint8Array(20+2+2+300).fill(65);long.set([1,15]);put(long,2,long.length,2);put(long,4,10,2);put(long,6,78,2);long[9]=long[10]=long[11]=0;put(long,12,long.length-20);put(long,16,7);long[20]=0;long[21]=1;long[22]=1;long[23]=44;reply('long-server',long);
    const normal=new Uint8Array(20).fill(0xaa);normal[10]=2;normal[11]=3;put(normal,12,100);const allFF=new Uint8Array(20).fill(255);for(const [name,bytes,sending] of [['normal',normal,1],['all-ff',allFF,1],['mutate',allFF,1],['short',new Uint8Array(3),1],['receive',new Uint8Array(0),0]])inputs.push({kind:'observe',name,data:Buffer.from(bytes).toString('hex'),a:sending,b:0}); // 송신 진단과 수신 무효과 입력을 구별한다.
    return inputs;
}
// console 도구는 hex와 숫자만 읽어 문자열/개행 shell 해석을 피한다.
export function rootLoginInputText(inputs=rootLoginInputs()) { return inputs.map((input)=>[input.kind,input.name,input.data,input.a,input.b].join('\t')).join('\n')+'\n'; }
