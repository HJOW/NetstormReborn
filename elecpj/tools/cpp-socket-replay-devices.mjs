// 실제 Winsock 기록을 전송 장치 경계에서만 재생한다. 패킷·MOD/Native 성공·시각 조회를 합성하지 않는다.
import {LanSocketPort} from '../src/network/lan-socket-port.js';
import {CppSocketTapeSource} from './cpp-socket-tape-source.mjs';

// 동일 송신/주소 BYTE 전체를 기록과 대조하는 16진 문자열이다.
function hex(bytes){return bytes.length?Buffer.from(bytes).toString('hex'):'-';}
// 원래 sockaddr_in16BYTE와 게임의20BYTE 주소 사이에 기록된 필드만 복사한다.
function address(bytes){if(!(bytes instanceof Uint8Array)||bytes.length!==16)throw new Error('C++ 소켓 재생의 실제 sockaddr_in16 필요');const result=new Uint8Array(20);result.set(bytes);result[16]=0x10;return result;}
// 실제 반환 오류를 상위 전송의 기존 오류 경로에 전달한다.
function failure(row){const error=new Error('기록된 C++ Winsock 실패:'+row.op+'/'+row.error);error.code=row.error;return error;}

// 같은 기록의 한 물리 소켓이며 상태 조회도 기록에 있는 OS 요청만 소비한다.
class RecordedTcpSocket{
    #source;#handle;#peer;#local;#listener;#closed=false;#error=0;#status; // 실제 핸들 세대와 관측/주소 사본이다.
    #accepted;#released; // 새 accept 세대의 장치 생성과 같은 핸들 반납 장부다.
    // 같은 실제 생성/수락 결과만 받으며 생성자에서 새 IO/시각을 실행하지 않는다.
    constructor(source,handle,{peer=null,local=null,listener=false,status=1,error=0,accepted,released}){this.#source=source;this.#handle=handle;this.#peer=peer?.slice()??null;this.#local=local?.slice()??null;this.#listener=listener;this.#status=status;this.#error=error;this.#accepted=accepted;this.#released=released;}
    // 닫은 소켓을 과거 기록/다른 세대의 실제 핸들로 재사용하지 않는다.
    #live(){if(this.#closed)throw new Error('반납한 C++ 기록 소켓');}
    // 실패/접두 검사 중단은 기록을 소비하지 않고 메모리 장치만 무효화한다. 정상 close와 구별한다.
    abort(){this.#closed=true;this.#status=0;}
    // 같은 listener 또는 노드의 실제 select 한 번을 소비한다.
    #select(read){this.#live();return this.#source.take('select',{socket:0n,args:'0;0,0;'+(read?'['+this.#handle+']/-':'-/['+this.#handle+']')+'/['+this.#handle+']'});}
    // 캐시된 물리 존재만 읽고 새 OS 준비 조회는 실행하지 않는다.
    isOpen(){return!this.#closed;}
    // 마지막 실제 오류를 읽으며 준비/접속 성공으로 바꾸지 않는다.
    lastError(){return this.#error;}
    // 앞선 실제 select 결과의 사본만 읽는다.
    status(){return this.#closed?0:this.#status;}
    // 실제 쓰기 준비 집합/반환에 따라 현재 상태를 갱신한다.
    async pollStatus(){const row=this.#select(false);this.#error=row.error;if(row.result<0n){this.#status=-1;return-1;}if(row.parsed.after[2]?.includes(this.#handle))throw new Error('C++ select 예외 집합의 별도 오류 관측 미지원');this.#status=row.parsed.after[1]?.includes(this.#handle)?1:0;return this.#status;}
    // 실제 입력/수락으로 관측한 상대 주소만 빌린다.
    peerAddress(){this.#live();if(!this.#peer)throw new Error('C++ 미관측 상대 주소');return this.#peer.slice();}
    // 명시 bind로 관측한 자기 주소만 빌린다. 클라이언트 임시 주소를 추정하지 않는다.
    localAddress(){this.#live();if(!this.#local)throw new Error('C++ 미관측 자기 임시 주소');return this.#local.slice();}
    // 실제 수신 요청 길이를 유지하고 양수 접두만 caller 버퍼에 쓴다.
    receive(output){this.#live();if(!(output instanceof Uint8Array)||!output.length)throw new TypeError('C++ 기록 수신 BYTE 필요');const row=this.#source.take('recv',{socket:this.#handle,args:output.length+',0'});this.#error=row.error;if(row.result>0n){output.set(row.parsed.bytes);return Number(row.result);}return row.result<0n&&row.error===10035?0:-1;}
    // 같은 응답 한 번의 재생이며 추가 read/다음 프레임을 시작하지 않는다.
    async receiveAsync(output){return this.receive(output);}
    // 실제 전체 송신 BYTE를 대조하고 기록된 양수 소비 길이만 돌려준다.
    send(input){this.#live();if(!(input instanceof Uint8Array)||!input.length)throw new TypeError('C++ 기록 송신 BYTE 필요');const row=this.#source.take('send',{socket:this.#handle,args:input.length+',0',data:hex(input)});this.#error=row.error;return row.result<0n&&row.error===10035?0:Number(row.result);}
    // 실제 완료한 send 한 번만 재생하며 잔여 요청은 wire가 유지한다.
    async sendAsync(input){return this.send(input);}
    // 기록된 C++ send는 동기 완료했으므로 미반환 보호 채널 요청이 없다.
    hasPendingWrite(){return false;}
    // 실제 읽기 준비0은 accept 성공으로 바꾸지 않는다.
    accept(){
        if(!this.#listener)throw new Error('C++ 기록 listener 필요');const ready=this.#select(true);this.#error=ready.error;
        if(ready.result<0n)return{result:-1};if(ready.parsed.after[2]?.includes(this.#handle))throw new Error('C++ listener 예외의 별도 오류 관측 미지원');if(!ready.parsed.after[0]?.includes(this.#handle))return{result:0};
        const row=this.#source.take('accept',{socket:this.#handle,args:'16,16'});this.#error=row.error;if(row.result<0n)return{result:-1};return{result:1,device:this.#accepted(row.result,address(row.parsed.bytes))};
    }
    // 동일 실제 accept 결과 한 번만 재생한다.
    async acceptAsync(){return this.accept();}
    // 기록된 물리 close를 소비한 뒤 같은 세대만 한 번 반납한다.
    close(){if(this.#closed)return Promise.resolve();const row=this.#source.take('close',{socket:this.#handle,args:'-',data:'-'});this.#error=row.error;if(row.result<0n)return Promise.reject(failure(row));this.#closed=true;this.#status=0;this.#released(this);return Promise.resolve();}
}

// 실제 LanSocketPort의 장치 생성 경계만 결속한다. 제품 포트·전송/합의 본문은 수정하지 않는다.
export class CppSocketReplayDevices{
    #source;#devices=new Map();#bound=null;#aborted=false; // 현재 기록과 아직 close를 소비하지 않은 핸들 세대다.
    // 한 역할의 실제 소켓/시각 기록을 함께 소비한다.
    constructor(source){if(!(source instanceof CppSocketTapeSource))throw new TypeError('C++ 실제 소켓 테이프 필요');this.#source=source;}
    // 명시 중단한 재생은 새 장치/기록을 다시 시작하지 않는다.
    #live(){if(this.#aborted)throw new Error('중단한 C++ 소켓 재생');}
    // 동일 정수 핸들의 재사용은 앞선 실제 close 뒤에만 허용한다.
    #device(handle,options){if(this.#devices.has(handle))throw new Error('C++ 기록 핸들 세대 중복');const device=new RecordedTcpSocket(this.#source,handle,{...options,accepted:(next,peer)=>this.#device(next,{peer}),released:current=>{if(this.#devices.get(handle)!==current)throw new Error('C++ 기록 핸들 반납 세대 불일치');this.#devices.delete(handle);}});this.#devices.set(handle,device);return device;}
    // 실제 TCP 생성과 원래 비차단 설정을 같은 위치에서 소비한다.
    #create(){this.#live();const row=this.#source.take('socket',{socket:0n,args:'2,1,6',data:'-'});if(row.result<0n)throw failure(row);const ioctl=this.#source.take('ioctl',{socket:row.result,args:'-2147195266,1,1',data:'-'});if(ioctl.result<0n){this.#source.take('close',{socket:row.result,args:'-',data:'-'});throw failure(ioctl);}return row.result;}
    // 실제 wildcard/명시 bind 인수를 sockaddr_in에 작성하며 추정 자기 주소는 만들지 않는다.
    async listenClient(port,bind){
        if(!(bind instanceof Uint8Array)||bind.length!==4||!Number.isInteger(port)||port<1||port>65535)throw new TypeError('C++ 기록 bind 입력 오류');const raw=new Uint8Array(16);raw[0]=2;raw[2]=port>>>8;raw[3]=port;raw.set(bind,4);const handle=this.#create(),bound=this.#source.take('bind',{socket:handle,args:'16',data:hex(raw)});
        if(bound.result<0n){this.#source.take('close',{socket:handle,args:'-',data:'-'});throw failure(bound);}const listening=this.#source.take('listen',{socket:handle,args:'31',data:'-'});if(listening.result<0n){this.#source.take('close',{socket:handle,args:'-',data:'-'});throw failure(listening);}return this.#device(handle,{listener:true,local:address(raw)});
    }
    // 실제 비차단 connect 개시만 소비한다. 연결 완료/Native1은 전송과 MOD 본문이 판정한다.
    async beginConnect(peer){
        if(!(peer instanceof Uint8Array)||peer.length!==20||peer[0]!==2||peer[1]!==0||new DataView(peer.buffer,peer.byteOffset,20).getUint32(16,true)!==0x10)throw new TypeError('C++ 기록 AF_INET/TCP 접속20BYTE 필요');const raw=peer.slice(0,16),handle=this.#create(),row=this.#source.take('connect',{socket:handle,args:'16',data:hex(raw)});
        if(row.result<0n&&row.error!==10035){this.#source.take('close',{socket:handle,args:'-',data:'-'});throw failure(row);}if(row.result===0n)throw new Error('C++ 즉시 connect 완료의 장치 경계 미지원');return this.#device(handle,{peer,status:0,error:row.error});
    }
    // 원래 MOD 단조 시각의 실제 반환만 소비한다. 게임 Clock을 조회하지 않는다.
    milliseconds(){if(this.#aborted)throw new Error('중단한 C++ 소켓 재생');return this.#source.milliseconds();}
    // 새 실제 포트에만 재생 장치 메서드를 설치한다. 기록에 없는 DNS/UDP/Root 경로는 거부한다.
    bind(channel){
        this.#live();if(!(channel instanceof LanSocketPort)||this.#bound)throw new TypeError('C++ 기록의 새 실제 LanSocketPort 필요');this.#bound=channel;
        const unsupported=()=>{throw new Error('C++ 소켓 관측에 없는 전송 장치');}; // 없는 실제 OS 결과를 준비/성공으로 추정하지 않는다.
        Object.assign(channel,{monotonicMilliseconds:()=>this.milliseconds(),listenClient:(...args)=>this.listenClient(...args),beginConnect:peer=>this.beginConnect(peer),connect:peer=>this.beginConnect(peer),listen:unsupported,openDatagram:unsupported,resolveName:unsupported,resolveLocalAddress:unsupported});return channel;
    }
    // 실제 기록의 끝과 모든 물리 close를 함께 확인한다.
    assertComplete(){if(this.#aborted)throw new Error('중단한 C++ 소켓 재생은 정상 완료가 아니다');this.#source.assertComplete();if(this.#devices.size)throw new Error('C++ 소켓 기록의 미반납 핸들:'+this.#devices.size);}
    // 접두/실패 검사 종료에서 미소비 자료는 그대로 두고 가상 장치 대여만 놓는다.
    abort(){this.#aborted=true;for(const device of this.#devices.values())device.abort();this.#devices.clear();} // 실제 OS 소켓은 이 기록 장치가 소유하지 않는다.
}
