// ModLanAdmission.cpp의 원본 패킷 앞 요청→수락→확인 제어 채널이다. 실제 socket/Native 분배기는 호출하지 않는다.
import {encodeModLanConfig,decodeModLanConfig,compareModLanConfig,MOD_LAN_MAX_CONFIG_BYTES} from './mod-lan-config.js';
// 동일한 제어 magic/phase 번호·최대 payload와 UINT64 단조 시간 폭이다.
const MAGIC=Uint8Array.of(255,254,78,83,77,76,1,0),HELLO=1,WELCOME=2,CONFIRM=3,REJECT=4,HEADER=16,MAX_PAYLOAD=MOD_LAN_MAX_CONFIG_BYTES+12,MASK=(1n<<64n)-1n;
export const MOD_ADMISSION_TIMEOUT=15000; // OS connect/offer 준비도 포함하는 실제 네트워크 대기 상한(ms)이다.
const CODES=new Set(['modListMismatch','modVersionMismatch','modContentMismatch','modRuntimeMismatch','modBattleMismatch','modSeedMismatch','modProtocolRequired','modInvalidAdmission','modAdmissionTimeout']); // 상대가 보낸 임의 문장을 UI 원인 코드로 쓰지 않는다.
// 명시 DWORD를 같은 little endian BYTE로 쓴다.
function put(bytes,offset,value) { for(let index=0;index<4;index++)bytes[offset+index]=(value>>>(index*8))&255; } // 네 BYTE만 기록한다.
// 실제 범위 안의 DWORD만 읽는다.
function get(bytes,offset) { if(offset>bytes.length||bytes.length-offset<4)throw new TypeError('잘린 MOD 입장 필드');return(bytes[offset]|bytes[offset+1]<<8|bytes[offset+2]<<16|bytes[offset+3]<<24)>>>0; }
// 제한된 제어 접두를 합치고 caller 입력은 변경하지 않는다.
function append(first,second) { const result=new Uint8Array(first.length+second.length);result.set(first);result.set(second,first.length);return result; }
// 원문 uint64 인수는 반올림/음수 강제 변환 없이 받는다.
function milliseconds(value) { if(typeof value==='number'){if(!Number.isSafeInteger(value)||value<0)throw new TypeError('MOD 실제 단조 정수 ms 필요');value=BigInt(value);}if(typeof value!=='bigint'||value<0n||value>MASK)throw new RangeError('MOD 단조 ms UINT64 범위');return value; }
// 원문 세 bool 기본값을 값 사본으로 고정한다.
export function modAdmissionRules(rules={}) { return{verifyBattle:rules.verifyBattle===undefined?true:Boolean(rules.verifyBattle),verifySeed:Boolean(rules.verifySeed),sendEmptyProfile:Boolean(rules.sendEmptyProfile)}; }
// 구성 digest/전투/seed/비교 flags의 실제 원문 payload다.
function offerBytes(offer,flags) { const config=encodeModLanConfig(offer.config),result=new Uint8Array(12+config.length);put(result,0,offer.battleId);put(result,4,offer.seed);put(result,8,flags);result.set(config,12);return result; }
// 구성 decoder가 전체 제한/해시/정렬을 검사한다.
function readOffer(bytes) { if(bytes.length<12)throw new TypeError('잘린 MOD offer');return{config:decodeModLanConfig(bytes.subarray(12)),battleId:get(bytes,0),seed:get(bytes,4)}; }
// 합의한 config digest32BYTE와 같은 전투/seed를 그대로 확인한다.
function confirmation(offer) { const bytes=new Uint8Array(40);for(let index=0;index<32;index++)bytes[index]=parseInt(offer.config.sha256.slice(index*2,index*2+2),16);put(bytes,32,offer.battleId);put(bytes,36,offer.seed);return bytes; } // 검증한64자리 digest만 변환한다.
// 거부 응답의 제한된 ASCII 문자열에 DWORD BYTE 길이를 붙인다.
function text(value) { const result=new Uint8Array(4+value.length);put(result,0,value.length);for(let index=0;index<value.length;index++)result[index+4]=value.charCodeAt(index);return result; } // 고정 코드/검증 ID만 받는다.
// 원문 제어 phase와 실제 미송신/수신 접두만 소유한다.
export class ModLanAdmission {
    // 생성 당시 역할/offer/rules/시작점은 이후 외부 설정 변경과 독립이다.
    #incoming;#local;#accepted;#rules;#started;#phase;
    // 상한이 있는 제어 입력/출력과 기존 Native2BYTE 접두다.
    #input=new Uint8Array(0);#output=new Uint8Array(0);#native=new Uint8Array(0);#sent=0;#failure={code:'',id:''};
    // 유효 구성만 받고 outgoing은 확장 offer 또는 빈 프로필의 기존 Native 경로를 선택한다.
    constructor(incoming,local,rules={},started=0) { this.#incoming=Boolean(incoming);this.#local={...structuredClone(local),battleId:local.battleId??0,seed:local.seed??0};for(const key of ['battleId','seed'])if(!Number.isInteger(this.#local[key])||this.#local[key]<0||this.#local[key]>0xffffffff)throw new RangeError('MOD offer DWORD 범위');this.#accepted=structuredClone(this.#local);this.#rules=modAdmissionRules(rules);this.#started=milliseconds(started);this.#phase=this.#incoming?'probe':'sendHello';encodeModLanConfig(this.#local.config);if(!this.#incoming){if(!this.#local.config.packages.length&&!this.#rules.sendEmptyProfile){this.#phase='ready';return;}this.#frame(HELLO,offerBytes(this.#local,(this.#rules.verifySeed?1:0)|(this.#rules.verifyBattle?2:0)),'sendHello');} }
    // 아직 실제 OS가 받지 않은 접두만 반환한다.
    outgoing() { return this.#output.subarray(this.#sent); }
    // 제한16BYTE 헤더와 실제 payload를 확정하고 다음 제어 phase를 선택한다.
    #frame(kind,payload,sending) { if(payload.length>MAX_PAYLOAD)throw new RangeError('MOD 입장 payload 상한');this.#output=new Uint8Array(HEADER+payload.length);this.#output.set(MAGIC);put(this.#output,8,kind);put(this.#output,12,payload.length);this.#output.set(payload,HEADER);this.#sent=0;this.#input=new Uint8Array(0);this.#phase=sending; }
    // 양수 실제 send 완료만 소비하며 마지막 접두 뒤에만 다음 수신 phase로 간다.
    sent(count) { if(!Number.isInteger(count)||count<1||count>this.outgoing().length)throw new TypeError('MOD 입장 실제 송신 개수 오류');this.#sent+=count;if(this.#sent!==this.#output.length)return;this.#output=new Uint8Array(0);this.#sent=0;switch(this.#phase){case'sendHello':this.#phase='welcome';break;case'sendWelcome':this.#phase='confirm';break;case'sendConfirm':this.#phase='ready';break;case'rejecting':this.#phase='failed';break;default:throw new Error('MOD 입장 송신 phase 불일치');} }
    // 다음 제어 필드까지의 부족량이며 선언 상한을 확인하지 않은 큰 할당을 요구하지 않는다.
    wanted() { if(this.outgoing().length||this.ready()||this.failed())return 0;if(this.#phase==='probe')return 2-this.#input.length;if(this.#input.length<HEADER)return HEADER-this.#input.length;const size=get(this.#input,12);if(size>MAX_PAYLOAD)throw new Error('미검증 MOD 입장 길이');return HEADER+size-this.#input.length; }
    // Wanted 이하의 실제 양수 수신만 소비하며 기존 빈 프로필의 원본 접두는 따로 보관한다.
    received(bytes) {
        if(!(bytes instanceof Uint8Array)||!bytes.length||bytes.length>this.wanted())throw new TypeError('MOD 입장 실제 수신 개수 오류');this.#input=append(this.#input,bytes);
        if(this.#phase==='probe'&&this.#input.length===2){if(this.#input[0]!==MAGIC[0]||this.#input[1]!==MAGIC[1]){if(!this.#local.config.packages.length){this.#native=this.#input;this.#input=new Uint8Array(0);this.#phase='ready';}else this.#reject('modProtocolRequired');return;}this.#phase='hello';}
        if(this.#input.length<HEADER||this.ready()||this.failed())return;if(!MAGIC.every((byte,index)=>byte===this.#input[index])||get(this.#input,12)>MAX_PAYLOAD){this.#reject('modInvalidAdmission');return;}if(this.#input.length===HEADER+get(this.#input,12)){try{this.#process();}catch(error){if(error instanceof TypeError||error instanceof RangeError)this.#reject('modInvalidAdmission');else throw error;}}
    }
    // incoming은 제한 거부 프레임을 실제 송신한 뒤 실패하고 outgoing은 즉시 실패한다.
    #reject(code,id='') { this.#failure={code,id};if(this.#incoming)this.#frame(REJECT,append(text(code),text(id)),'rejecting');else{this.#input=new Uint8Array(0);this.#output=new Uint8Array(0);this.#sent=0;this.#phase='failed';} }
    // 완성한 제어 하나의 실제 phase/구성/전투/seed를 검증한다.
    #process() {
        const kind=get(this.#input,8),payload=this.#input.subarray(HEADER);
        if(kind===REJECT&&this.#phase==='welcome'){const codeSize=get(payload,0);if(codeSize>32||payload.length<4+codeSize+4)throw new TypeError('MOD 거부 코드 길이 오류');const code=String.fromCharCode(...payload.subarray(4,4+codeSize)),idSize=get(payload,4+codeSize);if(idSize>64||payload.length!==8+codeSize+idSize)throw new TypeError('MOD 거부 ID 길이 오류');const id=String.fromCharCode(...payload.subarray(8+codeSize));if(!CODES.has(code)||/^[A-Za-z0-9.-]*$/u.exec(id)?.[0]!==id)throw new TypeError('미지원 MOD 거부 코드/ID');this.#reject(code,id);return;}
        if(this.#phase==='hello'&&kind===HELLO){const remote=readOffer(payload),flags=get(payload,8);if(flags&~3)throw new TypeError('MOD offer flags 오류');const mismatch=compareModLanConfig(this.#local.config,remote.config);if(mismatch.code){this.#reject(mismatch.code,mismatch.id);return;}if((this.#rules.verifyBattle||(flags&2))&&remote.battleId!==this.#local.battleId){this.#reject('modBattleMismatch');return;}if((this.#rules.verifySeed||(flags&1))&&remote.seed!==this.#local.seed){this.#reject('modSeedMismatch');return;}this.#accepted=structuredClone(this.#local);this.#frame(WELCOME,offerBytes(this.#accepted,0),'sendWelcome');return;}
        if(this.#phase==='welcome'&&kind===WELCOME){const remote=readOffer(payload);if(get(payload,8))throw new TypeError('MOD welcome flags 오류');const mismatch=compareModLanConfig(this.#local.config,remote.config);if(mismatch.code){this.#reject(mismatch.code,mismatch.id);return;}if(this.#rules.verifyBattle&&remote.battleId!==this.#local.battleId){this.#reject('modBattleMismatch');return;}if(this.#rules.verifySeed&&remote.seed!==this.#local.seed){this.#reject('modSeedMismatch');return;}this.#accepted=remote;this.#frame(CONFIRM,confirmation(this.#accepted),'sendConfirm');return;}
        if(this.#phase==='confirm'&&kind===CONFIRM){const expected=confirmation(this.#accepted);if(payload.length!==40||!expected.every((byte,index)=>byte===payload[index]))throw new TypeError('MOD 확인 값 오류');this.#input=new Uint8Array(0);this.#phase='ready';return;}throw new TypeError('미지원 MOD 입장 phase/프레임');
    }
    // 실제 UINT64 단조 경과가 상한 이상이면 미완료 제어를 실패로 닫는다.
    tick(now) { const elapsed=(milliseconds(now)-this.#started)&MASK;if(!this.ready()&&!this.failed()&&elapsed>=BigInt(MOD_ADMISSION_TIMEOUT)){this.#failure={code:'modAdmissionTimeout',id:''};this.#input=new Uint8Array(0);this.#output=new Uint8Array(0);this.#sent=0;this.#phase='failed';} }
    // 확장 합의 또는 빈 구성의 기존 원본 경로 확인 완료다.
    ready() { return this.#phase==='ready'; }
    // 거부 프레임의 실제 송신까지 완료된 실패다.
    failed() { return this.#phase==='failed'; }
    // 제한된 고정 원인 코드/ID의 값 사본만 공개한다.
    failure() { return{...this.#failure}; }
    // 실제 Ready 뒤에만 합의한 최초 seed/구성 사본을 읽는다.
    accepted() { if(!this.ready())throw new Error('MOD 입장 합의 대기 중');return structuredClone(this.#accepted); }
    // 기존 Native 경로의 선행2BYTE는 한 번만 원래 프레임 수신기에 돌려준다.
    takeNativePrefix() { if(!this.ready())throw new Error('MOD 입장 합의 대기 중');const result=this.#native;this.#native=new Uint8Array(0);return result; }
}
