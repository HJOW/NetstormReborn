// 원본 건설 기록의 float32와 signed DWORD를 Windows CRT %f/%d로 서식화한다.

// 양의 유리수를 가장 가까운 정수로 반올림하며 정확한 동률은 짝수를 고른다.
function rounded(numerator,denominator) {
    const quotient=numerator/denominator,remainder=numerator%denominator,twice=remainder*2n;
    return quotient+(twice>denominator||(twice===denominator&&(quotient&1n))?1n:0n);
}

// 원본 float 인자의 실제 32비트를 읽어 소수 여섯 자리와 부호를 보존한다.
export function formatBuildFloat(value) {
    if(typeof value!=='number')throw new TypeError('건설 기록의 float 인자가 필요합니다');
    const view=new DataView(new ArrayBuffer(4));view.setFloat32(0,value,true);
    const bits=view.getUint32(0,true),negative=Boolean(bits>>>31),power=(bits>>>23)&255,fraction=bits&0x7fffff;
    if(power===255)return(negative?'-':'')+(fraction?'nan':'inf');
    const mantissa=BigInt(power?fraction|0x800000:fraction),exponent=power?power-150:-149;
    const numerator=mantissa*1000000n*(exponent>=0?1n<<BigInt(exponent):1n),denominator=exponent<0?1n<<BigInt(-exponent):1n;
    const units=rounded(numerator,denominator).toString().padStart(7,'0');
    return(negative?'-':'')+units.slice(0,-6)+'.'+units.slice(-6);
}

// 좁은 원문 이름과 세 float32, 두 DWORD를 한 줄의 실제 기록 바이트로 만든다.
export function formatBuildRecord(name,x,y,argument,rotation,delta) {
    if(typeof name!=='string'||name.length>=20||name.includes('\0')||Array.from(name).some(ch=>ch.charCodeAt(0)>255))throw new RangeError('건설 기록의 원문20BYTE 이름 범위');
    if(!Number.isInteger(argument)||argument<0||argument>0xffffffff||!Number.isInteger(rotation)||rotation<0||rotation>0xffffffff)throw new RangeError('건설 기록의 DWORD 인자 범위');
    const text=`${name} (${formatBuildFloat(x)}, ${formatBuildFloat(y)}) canon=${argument|0} rotation=${rotation|0} delta=${formatBuildFloat(delta)}\n`;
    return Uint8Array.from(text,ch=>ch.charCodeAt(0));
}
