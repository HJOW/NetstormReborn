// UberLan RequestLanBattle의 실제 next7/주소/소유 Zone과 취소를 같은 Client에서 보유한다.
export class NetstormLanBattleRequest {
    #local;#request=null; // 현재 Client의 실제 저장소와 한 번 예약한 요청이다.
    // 생성은 State/Zone을 변경하지 않는다.
    constructor(local){this.#local=local;}
    // 실제 ACK 뒤의 요청만 받으며 현재 일반 Fort의 이름과 불변 경로/구성을 보존한다.
    reserve(battle,handle){
        const local=this.#local,state=local.state();
        if(this.#request||state.next[0])throw new Error('LAN 시작의 단일 실제 요청 계약');
        const request={...battle,handle,storedZone:battle.host,zoneToken:0,consumed:false};
        if(battle.host)request.zoneToken=local.zonePackets().adopt(battle.zone);
        const next=state.next.slice(),bytes=new Uint8Array(next.buffer,next.byteOffset,next.byteLength);
        bytes.set(battle.host?Uint8Array.from([122,108,111,99,97,108,44,42,0]):battle.serverAddress,0x54);
        next[0]=7;next[31]=battle.gamePort;next[32]=request.zoneToken;next[33]=0;next[34]=0;
        state.next.set(next);local.zonePending().value=battle.host?(local.zonePending().value+1)>>>0:0;
        this.#request=request;return request;
    }
    // 현재 실제 예약을 조회한다. World 생성/성공/소비 상태를 대신 쓰지 않는다.
    current(){return this.#request;}
    // 실행 중인 current7과 다른 수신이 덮어쓴 next는 보존하고 자기 미소비 할당만 반납한다.
    cancel(){
        const request=this.#request,local=this.#local,state=local.state();
        if(!request||request.consumed||state.current[0]===7)return;
        const own=state.next[0]===7&&(!request.storedZone||state.next[32]===request.zoneToken);
        if(own){state.next[0]=0;local.zonePending().value=0;}
        if(request.storedZone){local.zonePackets().release(request.zoneToken);if(own)state.next[32]=0;}
        this.#request=null;
    }
}
