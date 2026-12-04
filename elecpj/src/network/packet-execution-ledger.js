// C++ PacketExecutionLedger의 고정128세대·64비트 포화 계수를 소켓/시계/게임 실행 없이 보존한다.
// 사용: Client 수명에 한 번 생성해 hooks.execution에 전달한다. read()는 원래 값을 바꾸지 않는 독립 스냅샷이다.
const CAPACITY=128,TYPE_COUNT=138,MAX=(1n<<64n)-1n; // 원문 슬롯/타입 폭과 UINT64 최댓값이다.
// 모든 노드의 고정 배열과 최초 상태를 미리 할당한다.
function emptyNode() { return{generation:0,token:0,channel:'game',incoming:false,admissionRequired:false,admissionReady:false,rejected:false,closed:false,nativeConnect:0n,connectPacketStored:0n,queued:0n,dispatched:0n,queuedByType:new BigUint64Array(TYPE_COUNT),dispatchedByType:new BigUint64Array(TYPE_COUNT),lastQueuedEntry:0,lastDispatchedEntry:0,rejectionCode:'',rejectionId:''}; }
// 원문 string_view의 BYTE 접두만 보존한다. UTF-8 문장을 오류 본문으로 수집하는 API가 아니다.
function byteText(value) { if(typeof value!=='string'||[...value].some((character)=>character.charCodeAt(0)>255))throw new TypeError('실행 계수 거부 사유는 BYTE 문자열이어야 합니다.');return value; }
// 한 Client에서 발급한 세대는 연결/World가 반납된 뒤에도 덮어쓰거나 초기화하지 않는다.
export class PacketExecutionLedger {
    // 기록 경계에서는 미리 할당한 슬롯과 계수만 바꾼다.
    #state={nodes:Array.from({length:CAPACITY},emptyNode),count:0,dropped:0n,invalid:0n,overflow:false,guestCreateEntered:0n,guestRegisterEntered:0n,guestStartEntered:0n,unboundDispatched:0n,unboundByType:new BigUint64Array(TYPE_COUNT),lastUnboundEntry:0};
    // UINT64 wrap 대신 포화를 표시한다.
    #increment(owner,key) { if(owner[key]===MAX)this.#state.overflow=true;else owner[key]++; }
    // 세대0/미발급은 실제 진단 손실로 센다.
    #find(generation) { if(!Number.isInteger(generation)||generation<1||generation>this.#state.count){this.#increment(this.#state,'invalid');return null;}return this.#state.nodes[generation-1]; }
    // 전체 진입 수를 올린 뒤 유효 타입별 계수만 선택한다.
    #type(type) { if(!Number.isInteger(type)||type<1||type>=TYPE_COUNT){this.#increment(this.#state,'invalid');return false;}return true; }
    // token 재사용도 새 세대다. 초과 슬롯은 기존 증거를 덮지 않는다.
    open(token,channel='game',incoming=false,admissionRequired=false) { if(!Number.isInteger(token)||token<1||token>0xffffffff||!['game','lobby','meta'].includes(channel)){this.#increment(this.#state,'invalid');return 0;}if(this.#state.count===CAPACITY){this.#increment(this.#state,'dropped');return 0;}const node=this.#state.nodes[this.#state.count++];Object.assign(node,{generation:this.#state.count,token,channel,incoming:Boolean(incoming),admissionRequired:Boolean(admissionRequired),admissionReady:!admissionRequired});return node.generation; }
    // 이미 선택한 수신기 타입/고정 주소를 실제 진입 경계에서만 기록한다.
    record(generation,stage,type=0,nativeEntry=0) { const node=this.#find(generation);if(!node)return;switch(stage){case'nativeConnect':case'connectPacketStored':this.#increment(node,stage);break;case'queued':case'dispatched':this.#increment(node,stage);if(this.#type(type))this.#increment(node[stage+'ByType'],type);node[stage==='queued'?'lastQueuedEntry':'lastDispatchedEntry']=nativeEntry>>>0;break;case'closed':node.closed=true;break;default:this.#increment(this.#state,'invalid');} }
    // 합의 완료 사실은 이전 거부/닫힘을 지우지 않는다.
    ready(generation) { const node=this.#find(generation);if(node)node.admissionReady=true; }
    // 최초 거부만 각각63/64BYTE로 잘라 보존하고 초과는 invalid로 공개한다.
    reject(generation,code,id) { const node=this.#find(generation);if(!node||node.rejected)return;code=byteText(code);id=byteText(id);node.rejected=true;if(code.length>=64||id.length>=65)this.#increment(this.#state,'invalid');node.rejectionCode=code.slice(0,63);node.rejectionId=id.slice(0,64); }
    // 실제 guest runtime 생성 진입 시도다.
    guestCreate() { this.#increment(this.#state,'guestCreateEntered'); }
    // 실제 guest 등록 진입 시도다.
    guestRegister() { this.#increment(this.#state,'guestRegisterEntered'); }
    // 실제 guest 세션 시작 진입 시도다.
    guestStart() { this.#increment(this.#state,'guestStartEntered'); }
    // 실제 연결이 없는 직접 수신기도 같은 Client에 남긴다.
    unboundDispatch(type,nativeEntry) { this.#increment(this.#state,'unboundDispatched');if(this.#type(type))this.#increment(this.#state.unboundByType,type);this.#state.lastUnboundEntry=nativeEntry>>>0; }
    // 외부 변경으로 진단을 위조하지 못하도록 고정 메모리의 독립 사본을 돌려준다. 64비트는 BigInt 그대로다.
    read() { const state=this.#state;return{...state,nodes:state.nodes.slice(0,state.count).map((node)=>({...node,queuedByType:node.queuedByType.slice(),dispatchedByType:node.dispatchedByType.slice()})),unboundByType:state.unboundByType.slice()}; }
}
// 실제 연결과 지연 Entry가 같은 최초 장부/세대를 보유하며 현재 hooks 교체에 영향받지 않는다.
export class PacketExecutionMark {
    // 장부 없는 독립 전송은 원문처럼 아무 효과가 없다.
    constructor(ledger=null,generation=0) { if(ledger!==null&&!(ledger instanceof PacketExecutionLedger))throw new TypeError('실제 실행 장부 필요');this.ledger=ledger;this.generation=generation;Object.freeze(this); }
    // 동일 생성 세대의 실제 기록이다.
    record(stage,type=0,nativeEntry=0) { this.ledger?.record(this.generation,stage,type,nativeEntry); }
    // 동일 생성 세대의 합의 완료다.
    ready() { this.ledger?.ready(this.generation); }
    // 동일 생성 세대의 최초 거부다.
    reject(code,id) { this.ledger?.reject(this.generation,code,id); }
}
