// RawOrdinaryBattleStart.cpp의 일반 로그인 완료 후 Core/Player·스펠·팀 요청 순서를 보존한다.
const STRIDE=180,PLAYER_COUNT=9,CORE_LIMIT=0x7fbc; // 원문 Player9기록과 unsigned WORD 상한32700이다.
// 선택한 실제 효과만 요구하며 호출 전 상태를 되돌리지 않는다.
function need(hook){if(typeof hook!=='function')throw new Error('일반 시작의 실제 하위 장치 미연결');return hook;}
// 같은 실제 표·현재 getter를 빌리며 생성은 게임/전송/UI 효과를 실행하지 않는다.
export class RawOrdinaryBattleStart {
    #globals;#hooks;#players;#options; // 원문 참조를 getter로 유지하는 현재 전역과 선택된 실제 효과다.
    // Player1620/옵션87BYTE의 물리 폭만 검증하고 상태/패킷/난수를 만들지 않는다.
    constructor(globals,hooks){if(!(globals?.players instanceof Uint8Array)||globals.players.length!==STRIDE*PLAYER_COUNT||!(globals.options instanceof Uint8Array)||globals.options.length!==87)throw new TypeError('일반 시작의 실제 Player9/옵션87BYTE 필요');this.#globals=globals;this.#hooks={...hooks};this.#players=globals.players;this.#options=globals.options;}
    // 현재 실제 비정렬 DWORD를 매번 낮은 BYTE부터 읽는다.
    #read(owner,offset){if(!Number.isInteger(owner)||owner<0||owner>=PLAYER_COUNT||offset>STRIDE-4)throw new RangeError('일반 시작 Player 읽기 범위');const bytes=this.#players;return new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).getUint32(owner*STRIDE+offset,true);}
    // 지정 DWORD만 쓰고 주변 padding/필드는 보존한다.
    #put(owner,offset,value){if(!Number.isInteger(owner)||owner<0||owner>=PLAYER_COUNT||offset>STRIDE-4)throw new RangeError('일반 시작 Player 쓰기 범위');const bytes=this.#players;new DataView(bytes.buffer,bytes.byteOffset,bytes.byteLength).setUint32(owner*STRIDE+offset,value,true);}
    // 해당 원문 조회에서 반환한 실제 Core WORD만 읽으며 다음 조회와 합치지 않는다.
    #coreWord(){const core=need(this.#hooks.core)();if(!(core instanceof Uint8Array)||core.length<2)throw new RangeError('일반 시작 Core WORD 누락');return core[0]|(core[1]<<8);}
    // 효과 뒤 달라질 수 있는 getter와 현재 owner를 각각 원문 위치에서 다시 읽는다.
    #startPlayer(){
        if(this.#coreWord()+1<=CORE_LIMIT)this.#coreWord();
        const third=this.#coreWord()+1,value=third>CORE_LIMIT?CORE_LIMIT:this.#coreWord()+1,core=need(this.#hooks.core)();
        if(!(core instanceof Uint8Array)||core.length<2)throw new RangeError('일반 시작 Core 쓰기 WORD 누락');core[0]=value&255;core[1]=(value>>>8)&255;
        const g=this.#globals,h=this.#hooks;need(h.writeCore)(g.templateOwner);need(h.touchFort)(g.templateOwner);need(h.status)(9,g.battleOwner,0);
    }
    // 현재 subscriber/+60 예측카운터만 판정하고 각 실제 송신 뒤 다음 기록을 재조회한다.
    #removeMissing(){for(let owner=1;owner<PLAYER_COUNT;owner++)if(this.#read(owner,0x2c)!==0&&this.#read(owner,0x60)===0){this.#put(owner,0x2c,0);this.#put(owner,0x50,0);need(this.#hooks.broadcastPlayer)(owner);}}
    // 현재 비관전자 subscriber 수+3을 로그에 보낸 뒤 현재 수/게임시각180초 예약을 저장한다.
    #scheduleSpells(){
        const g=this.#globals,h=this.#hooks;let count=0;
        if(g.battle)for(let owner=1;owner<PLAYER_COUNT;owner++)if(this.#read(owner,0x2c)!==0&&this.#options[0x3e+owner]===0)count++; // 현재 여덟 ID/관전자 BYTE만 센다.
        count+=3;need(h.log)(0x1d,'MAKEING '+count+' Spells\n');g.spellCount=count;g.spellDeadline=need(h.gameSeconds)()+180;
    }
    // 원문64DWORD 중복표와 행→열 순서를 유지하며 동맹 변경은 일반 입력으로만 예약한다.
    #queueTeams(){
        const h=this.#hooks,emitted=new Uint32Array(64);
        // 8×8 소유자 쌍을 훑어 같은 팀끼리 동맹 요청을 한 번씩 넣는다.
        for(let row=0;row<8;row++)for(let column=0;column<8;column++){
            const owner=row+1,target=column+1; // 효과 뒤 Player/옵션의 현재 값을 다시 읽는 원문 한 쌍이다.
            if((this.#read(owner,0x54)&(1<<target))||this.#options[0x46+owner]!==this.#options[0x46+target]||this.#options[0x3e+owner]!==0||this.#options[0x3e+target]!==0||emitted[column*8+row]||emitted[row*8+column]||!(this.#read(owner,0x50)&1)||!(this.#read(target,0x50)&1))continue;
            need(h.queueAlliance)((owner<<16)|target);emitted[row*8+column]=1;emitted[column*8+row]=1;
        }
    }
    // 각 단계에서 server/옵션을 재조회하고 하위 실패 전까지의 실제 부분 효과를 보존한다.
    run(){this.#startPlayer();if(this.#globals.server)this.#removeMissing();if(this.#options[8]!==0)this.#scheduleSpells();if(this.#globals.server)this.#queueTeams();}
}
