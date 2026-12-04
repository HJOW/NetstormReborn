// LAN 구성의 동기 codec용 SHA-256이다. Node/OS API 없이 원래 바이트를 해시하고 guest 코드를 실행하지 않는다.
// 각 라운드는 표준 SHA-256의32비트 덧셈/회전이며 JS 부동소수 합계는 DWORD로 자른다.
const K=new Uint32Array([0x428a2f98,0x71374491,0xb5c0fbcf,0xe9b5dba5,0x3956c25b,0x59f111f1,0x923f82a4,0xab1c5ed5,0xd807aa98,0x12835b01,0x243185be,0x550c7dc3,0x72be5d74,0x80deb1fe,0x9bdc06a7,0xc19bf174,0xe49b69c1,0xefbe4786,0x0fc19dc6,0x240ca1cc,0x2de92c6f,0x4a7484aa,0x5cb0a9dc,0x76f988da,0x983e5152,0xa831c66d,0xb00327c8,0xbf597fc7,0xc6e00bf3,0xd5a79147,0x06ca6351,0x14292967,0x27b70a85,0x2e1b2138,0x4d2c6dfc,0x53380d13,0x650a7354,0x766a0abb,0x81c2c92e,0x92722c85,0xa2bfe8a1,0xa81a664b,0xc24b8b70,0xc76c51a3,0xd192e819,0xd6990624,0xf40e3585,0x106aa070,0x19a4c116,0x1e376c08,0x2748774c,0x34b0bcb5,0x391c0cb3,0x4ed8aa4a,0x5b9cca4f,0x682e6ff3,0x748f82ee,0x78a5636f,0x84c87814,0x8cc70208,0x90befffa,0xa4506ceb,0xbef9a3f7,0xc67178f2]); // 표준64개 라운드 상수다.
// 부호 있는 JS bitwise의 결과도 최종 DWORD 회전으로 해석한다.
function rotate(value,bits) { return(value>>>bits)|(value<<(32-bits)); }
// 명시 BYTE 배열을 소문자64자리로 반환하며 caller 입력은 변경하지 않는다.
export function lanSha256(bytes) {
    if(!(bytes instanceof Uint8Array))throw new TypeError('LAN SHA-256 BYTE 입력 필요');const length=bytes.length,padded=new Uint8Array(Math.ceil((length+9)/64)*64),view=new DataView(padded.buffer),words=new Uint32Array(64),state=new Uint32Array([0x6a09e667,0xbb67ae85,0x3c6ef372,0xa54ff53a,0x510e527f,0x9b05688c,0x1f83d9ab,0x5be0cd19]);padded.set(bytes);padded[length]=0x80;view.setUint32(padded.length-8,Math.floor(length/0x20000000));view.setUint32(padded.length-4,(length*8)>>>0);
    for(let offset=0;offset<padded.length;offset+=64){ // 각512비트 블록의 big endian16개 WORD를64개로 확장한다.
        for(let index=0;index<16;index++)words[index]=view.getUint32(offset+index*4); // 입력 순서는 network endian이다.
        for(let index=16;index<64;index++){const x=words[index-15],y=words[index-2],small0=rotate(x,7)^rotate(x,18)^(x>>>3),small1=rotate(y,17)^rotate(y,19)^(y>>>10);words[index]=(words[index-16]+small0+words[index-7]+small1)>>>0;} // 작은 시그마로 메시지를 확장한다.
        let[a,b,c,d,e,f,g,h]=state;
        for(let index=0;index<64;index++){const big1=rotate(e,6)^rotate(e,11)^rotate(e,25),choice=(e&f)^(~e&g),first=(h+big1+choice+K[index]+words[index])>>>0,big0=rotate(a,2)^rotate(a,13)^rotate(a,22),majority=(a&b)^(a&c)^(b&c),second=(big0+majority)>>>0;h=g;g=f;f=e;e=(d+first)>>>0;d=c;c=b;b=a;a=(first+second)>>>0;} // 실제64라운드를 같은 순서로 누적한다.
        const working=[a,b,c,d,e,f,g,h];for(let index=0;index<8;index++)state[index]=(state[index]+working[index])>>>0; // 블록 앞 상태에 라운드 결과를 더한다.
    }
    return Array.from(state,(word)=>word.toString(16).padStart(8,'0')).join('');
}
