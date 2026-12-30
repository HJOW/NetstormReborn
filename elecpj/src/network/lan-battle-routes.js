// LanBattleRoutes.cpp의 최대8개 불변 subscriber→게임 광고 포트 값 사본이다.
// 넓은 입력을 검사한 뒤에만 WORD 포트로 게시하며 같은 포트의 다른 ID는 허용한다.
export class LanBattleRoutes {
    #entries; // 생성 시 고정한 ID 오름차순 목록이며 caller의 입력 저장소와 공유하지 않는다.
    // 광고 경로 쌍을 검증하고 ID순으로 정렬해 고정한다.
    constructor(input){
        if(!Array.isArray(input)||input.length>8)throw new TypeError('LAN 광고 경로 최대8명');const entries=input.map((pair)=>{if(!Array.isArray(pair)||pair.length!==2||!Number.isInteger(pair[0])||pair[0]<1||pair[0]>0xffffffff||!Number.isInteger(pair[1])||pair[1]<1||pair[1]>65535)throw new TypeError('LAN 광고 subscriber/포트 범위');return Object.freeze({subscriber:pair[0],port:pair[1]});});
        entries.sort((first,second)=>first.subscriber-second.subscriber);for(let index=1;index<entries.length;index++)if(entries[index-1].subscriber===entries[index].subscriber)throw new TypeError('LAN 광고 subscriber 중복'); // 정렬된 인접 ID만 비교한다.
        this.#entries=Object.freeze(entries);
    }
    // 현재 실제 DWORD ID 하나만 이진 검색하며 없으면 null이다.
    find(subscriber){if(!Number.isInteger(subscriber)||subscriber<0||subscriber>0xffffffff)throw new TypeError('LAN 경로 조회 ID DWORD');let first=0,last=this.#entries.length;while(first<last){const middle=(first+last)>>>1;if(this.#entries[middle].subscriber<subscriber)first=middle+1;else last=middle;}return first<this.#entries.length&&this.#entries[first].subscriber===subscriber?this.#entries[first].port:null;} // 후보/주소/Player는 변경하지 않는다.
    // 목록에 없는 기존 ID는 Native 포트 DWORD의 모든 비트를 보존한다.
    resolve(subscriber,nativePort){if(!Number.isInteger(nativePort)||nativePort<0||nativePort>0xffffffff)throw new TypeError('LAN 기존 포트 DWORD');return this.find(subscriber)??nativePort;}
    // owner 수명의 실제 불변 목록을 읽는다. 새 목록이나 경로를 추가하지 않는다.
    entries(){return this.#entries;}
}
