// NoWorld Fort 저장의 현재 가상60/80을 장기 Pool/TYPE/Hash/frames의 기존 순수 몸체로 연결한다.
import {supportsConstructedVtable} from '../../../webpj/www/core/squid-constructors.js';
import {RawSquidLevel,makeSquidLevelAssertion} from '../../../webpj/www/core/raw-squid-level.js';
import {RawSquidFinder} from '../../../webpj/www/core/raw-squid-finder.js';
import {pathDirection} from '../../../webpj/www/core/raw-path-animation.js';

// 실제 생성 가상표 중 항상 저장을 거부하는 아홉 표와 벌룬/제단/다이스의 주소 정체성이다.
const REJECTED=new Set([0x5070c0,0x508cc8,0x5092d0,0x5096a0,0x509758,0x509810,0x50a8e8,0x50db78,0x50ee08]),BALLOONS=new Set([0x5040c0,0x504198]),ALTAR=0x5076b8,DAIS=0x507950;
// 비정렬 현재 필드의 지정 폭만 읽고 주변 BYTE를 섞지 않는다.
function read(bytes,at,width=4) { if(at>bytes.length||width>4||width>bytes.length-at)throw new RangeError('Fort 가상 조회의 선택 필드 물리 범위 부족');let value=0;for(let byte=0;byte<width;byte++)value|=bytes[at+byte]<<(byte*8);return value>>>0; } // 낮은 BYTE부터 합친다.
// 제단 좌표는 원문 signed DWORD의 0방향 절삭을 사용한다.
function cell(value) { if(!Number.isFinite(value)||value< -2147483648||value>=2147483648)throw new RangeError('Fort 제단 Count 좌표의 실제 signed DWORD 범위 부족');return Math.trunc(value); }
// 선택된 원시 float32 좌표를 현재 슬롯에서 읽는다.
function point(raw,at) { return new DataView(raw.buffer,raw.byteOffset+at,4).getFloat32(0,true); }

// 생성/반납/Runtime을 요구하지 않고 두 장기 owner의 현재 필드를 호출 위치마다 빌린다.
export class NativeFortSaveVirtual {
    #storage;#globals;#counts=new Set(); // 실제 저장소/현재 TYPE 전역과 동기 조회 사슬의 순환 표식이다.
    // globals는 같은 Client GameAux이며 constructor는 게임 전역을 쓰지 않는다.
    constructor(storage,globals) { if(storage?.pool?.edition!=='patch1078')throw new TypeError('Fort 가상 저장 adapter는10.78 현재 자료가 필요하다');this.#storage=storage;this.#globals=globals; }
    // 기존 공통 level은 임시 순수 view이며 현재 TYPE 배열과 진단을 직접 빌린다.
    #level() { const s=this.#storage;return new RawSquidLevel(s.pool,s.types,makeSquidLevelAssertion((...args)=>s.assertDisplay(...args))); }
    // 현재 VT를 확인한 뒤 거부/벌룬/일반 TYPE flags를 선택된 순서로 읽는다.
    objectRobust(sid) {
        const s=this.#storage,raw=s.pool.slot(sid),table=read(raw,0);if(!supportsConstructedVtable(table))throw new Error('Fort Robust의 현재 가상표 몸체 미연결');if(REJECTED.has(table))return 0;
        if(BALLOONS.has(table)){const frame=read(raw,36)|0,type=s.pool.slot(sid)[10];if(type>=s.types.length||type>=s.frames.length)throw new RangeError('Fort 벌룬 Robust의 현재 TYPE/frames 물리 범위 부족');return Number(frame<(s.frames[type].codes.length|0));}
        const type=s.pool.slot(sid)[10];if(type>=s.types.length)throw new RangeError('Fort Robust의 현재 TYPE 물리 범위 부족');return Number(!(s.types[type].flags1&0x20000000));
    }
    // 진단이 복귀하며 현재 flags를 바꿔도 같은 하위 BYTE를 다시 읽는다.
    contentRobust(sid) { const s=this.#storage;if(read(s.pool.slot(sid),20,1)&0x80)s.assertDisplay('!(getListFlags() & CFF_WORLD)','\\Ns\\O\\Squid.cpp',0xbb1);return Number((read(s.pool.slot(sid),20,1)&0x34)!==0); }
    // 원본 hasLevel의 항상 참 OR 조건과 현재 TYPE 물리 검사를 공유한다.
    hasLevel(sid) { return Number(this.#level().has(sid)); }
    // 제단/다이스만 실제 가상 Count를 사용하고 나머지는 현재 상태 BYTE의 상위3비트를 읽는다.
    level(sid) {
        const s=this.#storage;if(!sid||sid>=s.pool.capacity)throw new RangeError('Fort 가상80의 현재 SID 물리 범위 부족');const raw=s.pool.slot(sid);if(raw[10]>=s.types.length)throw new RangeError('Fort 가상80의 현재 TYPE 물리 범위 부족');const table=read(raw,0);if(!supportsConstructedVtable(table))throw new Error('Fort 가상80의 현재 가상표 몸체 미연결');if(this.#counts.has(sid))throw new Error('Fort 가상80의 현재 SID 재귀 사슬 순환');this.#counts.add(sid);
        try {
            if(table===ALTAR){const xValue=point(raw,14),yValue=point(raw,18),type=this.#globals.daisType;if(type>=s.types.length)throw new RangeError('Fort 제단 Count의 현재 Dais TYPE 물리 범위 부족');const x=cell(xValue),y=cell(yValue),finder=new RawSquidFinder(s.pool,s.hash,s.types);
                for(let current=finder.begin({left:x,top:y,right:x,bottom:y},(s.types[type].flags2&6)===0?1:0);current;current=finder.next())if(s.pool.slot(current)[10]===type)return this.level(current); // 현재 공간 후보 중 첫 현재 Dais TYPE만 선택한다.
                return 0;
            }
            if(table===DAIS){const current=s.pool.slot(sid),type=current[10];if(type>=s.types.length||type>=s.frames.length)throw new RangeError('Fort Dais Count의 현재 TYPE/frames 물리 범위 부족');const frame=read(current,36)|0,direction=pathDirection(s.frames[type],frame);if(direction===13)return 1;if(direction===12)return 2;if(direction===11)return 3;return frame<64?1:frame<=119?2:3;}
            return this.#level().get(sid)>>>0;
        }finally{this.#counts.delete(sid);} // 정상/예외 모두 호스트 표식만 반납하며 게임 전역을 복구하지 않는다.
    }
}
