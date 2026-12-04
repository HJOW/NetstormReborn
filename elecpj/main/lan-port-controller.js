// 검증된 최상위 문서에만 하나의 실제 MessagePort/소켓 세션을 인계한다. Electron 채널 생성/전달은 고정 main 장치가 제공한다.
'use strict';
const {LanSocketSession}=require('./lan-socket-session.js'); // 실제 Node TCP를 소유하며 포트 종료에서 OS 자원을 반납한다.
// 임의 경로/채널/코드는 받지 않고 브라우저에서 만든 단일 UUID만 돌려준다.
function tokenInput(value) { if(!value||typeof value!=='object'||Array.isArray(value)||Object.keys(value).length!==1||typeof value.token!=='string'||!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/iu.test(value.token))throw new TypeError('LAN 포트 요청에는 단일 UUID만 지정할 수 있습니다.');return value.token; }
// 같은 BrowserWindow의 현재 문서 한 개와 진행 요청/반납 순서를 보유한다.
class LanPortController {
    // 실제 채널 생성/전달/출처 검사와 오류 기록 장치다.
    #channel;#deliver;#trusted;#onError;#owner=null;#tail=Promise.resolve();#generation=0;#final=false;#pending=0;
    // 생성은 채널/소켓/파일을 만들지 않는다.
    constructor({createChannel,deliver,isTrustedSender,onError}) { if([createChannel,deliver,isTrustedSender].some((value)=>typeof value!=='function'))throw new TypeError('LAN 실제 채널/전달/출처 장치 필요');this.#channel=createChannel;this.#deliver=deliver;this.#trusted=isTrustedSender;this.#onError=onError; }
    // 같은 문서 소켓의 실제 반납이 끝난 뒤에만 다음 owner를 만들며 실패가 다음 정리 요청을 막지 않는다.
    #enqueue(body,cleanup=false) { if(!cleanup&&this.#pending>=64)return Promise.reject(new RangeError('LAN 포트 진행 요청 상한'));this.#pending++;const result=this.#tail.then(body).finally(()=>{this.#pending--;});this.#tail=result.catch(()=>{});return result; }
    // 현재 세션의 실제 최종 OS close까지 기다린다.
    async #release() { const owner=this.#owner;this.#owner=null;if(owner)await owner.dispose(); }
    // 인수/출처를 먼저 확인하고 기다림 뒤 현재 문서/세대를 다시 검사한다.
    async open(event,...values) {
        try{
            if(this.#final||!this.#trusted(event)||values.length!==1)throw new Error('허용하지 않은 LAN 포트 호출입니다.');const token=tokenInput(values[0]),generation=this.#generation;
            await this.#enqueue(async()=>{
                await this.#release();if(this.#final||generation!==this.#generation||!this.#trusted(event))throw new Error('LAN 포트 준비 중 문서가 바뀌었습니다.');
                const channel=this.#channel();let owner;
                try{owner=new LanSocketSession(channel.port1);this.#deliver(event,token,channel.port2);this.#owner=owner;}
                catch(error){channel.port2.close();if(owner)await owner.dispose();else channel.port1.close();throw error;}
            });return{ok:true};
        }catch(error){if(this.#onError)this.#onError(error);return{ok:false,error:String(error.message)};}
    }
    // 내비게이션/renderer 종료는 과거 요청 세대를 취소하고 같은 앱의 새 문서는 다시 연결할 수 있다.
    release() { this.#generation++;return this.#enqueue(()=>this.#release(),true); }
    // 앱 종료는 새로운 채널 생성을 영구 차단하고 실제 자원 반납을 기다린다.
    dispose() { this.#final=true;return this.release(); }
}
module.exports={LanPortController}; // renderer에는 controller/MessagePortMain/Node 장치를 넘기지 않는다.
