// 원격 명령의 좁은 CRT printf를 raw BYTE/정수 폭·이진 ties-to-even으로 서식화한다.
import {RootCommandPage} from './command-pages.js';
import {RootRemoteCommandSession} from './remote-command-session.js';

// CString의 raw BYTE를 JS 코드 단위 하나씩 보관해 UTF-8을 두 번 인코딩하지 않는다.
function raw(input) { if(input===null)return'(null)';const text=new RootCommandPage(input).raw(),end=text.indexOf('\0');return text.slice(0,end<0?text.length:end); }
// 실제1024BYTE 지역에서 끝NUL 공간을 제외한 출력 상한이다.
function bounded(text) { if(text.length>=1024)throw new RangeError('R 원격 명령 printf의 실제1024BYTE 지역 범위');return text; }
// 실제 정수 인자는 포인터/정수의64비트 정밀도를 잃지 않는다.
function integer(value) { if(typeof value==='bigint')return value;if(!Number.isSafeInteger(value))throw new TypeError('R 원격 서식의 실제 정수/BigInt 인자 필요');return BigInt(value); }
// 양의 정수 비의 가장 가까운 정수이며 정확한 동률은 짝수를 선택한다.
function rounded(numerator,denominator) { const quotient=numerator/denominator,remainder=numerator%denominator,twice=remainder*2n;return quotient+(twice>denominator||(twice===denominator&&(quotient&1n))?1n:0n); }
// IEEE double의 sign/정수 가수/2의 지수를 정확한 양의 유리수로 변환한다.
function numberParts(value) { if(typeof value!=='number')throw new TypeError('R 원격 서식의 실제 double 인자 필요');const view=new DataView(new ArrayBuffer(8));view.setFloat64(0,value,true);const bits=view.getBigUint64(0,true),negative=Boolean(bits>>63n),power=Number((bits>>52n)&2047n),fraction=bits&0xfffffffffffffn,mantissa=power?fraction|0x10000000000000n:fraction,exponent=power?power-1075:-1074;return{value,negative,power,fraction,mantissa,numerator:exponent>=0?mantissa<<BigInt(exponent):mantissa,denominator:exponent<0?1n<<BigInt(-exponent):1n}; }
// 유리수에10의 signed 지수를 곱한 뒤 이진 원값 기준으로 한 번만 반올림한다.
function decimalUnits(parts,scale) { return scale>=0?rounded(parts.numerator*10n**BigInt(scale),parts.denominator):rounded(parts.numerator,parts.denominator*10n**BigInt(-scale)); }
// 실제 double과10^exponent를 정수 교차곱으로 비교한다.
function comparePower(parts,exponent) { return exponent>=0?parts.numerator-parts.denominator*10n**BigInt(exponent):parts.numerator*10n**BigInt(-exponent)-parts.denominator; }
// Math.log10의 경계 오차는 실제 원값 비교로 보정한다.
function decimalExponent(parts) { if(!parts.numerator)return 0;let exponent=Math.floor(Math.log10(Math.abs(parts.value)));while(comparePower(parts,exponent)<0)exponent--;while(comparePower(parts,exponent+1)>=0)exponent++;return exponent; }
// 소수점 뒤 정밀도만큼 정확한 고정소수점 숫자를 만든다. 부호는 caller가 붙인다.
function fixed(parts,precision,alternate) { const units=decimalUnits(parts,precision).toString().padStart(precision+1,'0');return precision?units.slice(0,-precision)+'.'+units.slice(-precision):units+(alternate?'.':''); }
// 같은 정밀도 가수의 캐리를 먼저 적용하고 MSVC의 최소 두 자리 십진 지수를 쓴다.
function scientific(parts,precision,alternate) { let exponent=decimalExponent(parts),units=decimalUnits(parts,precision-exponent);if(units>=10n**BigInt(precision+1)){units/=10n;exponent++;}const digits=units.toString().padStart(precision+1,'0');return digits[0]+(precision?'.'+digits.slice(1):alternate?'.':'')+'e'+(exponent<0?'-':'+')+String(Math.abs(exponent)).padStart(2,'0'); }
// %g는 반올림 뒤 지수로 표현 방식을 고르고 #가 없으면 소수의 끝0/점을 제거한다.
function general(parts,precision,alternate) { precision=Math.max(1,precision);let exponent=decimalExponent(parts);if(decimalUnits(parts,precision-1-exponent)>=10n**BigInt(precision))exponent++;let text=exponent< -4||exponent>=precision?scientific(parts,precision-1,alternate):fixed(parts,Math.max(0,precision-exponent-1),alternate);if(!alternate){const split=text.indexOf('e'),body=split<0?text:text.slice(0,split);text=body.includes('.')?body.replace(/0+$/u,'').replace(/\.$/u,''):body;if(split>=0)text+=scientific(parts,precision-1,false).slice(split);}return text; }
// %a의 가수는52분수bit를16진 정밀도로 한 번 반올림한다. leading2 캐리는 원문 지수를 유지한다.
function hexadecimal(parts,precision,alternate) { const exponent=parts.power?parts.power-1023:parts.mantissa?-1022:0,shift=52-precision*4,units=shift>0?rounded(parts.mantissa,1n<<BigInt(shift)):parts.mantissa<<BigInt(-shift),digits=units.toString(16).padStart(precision+1,'0');return'0x'+digits.slice(0,digits.length-precision)+(precision?'.'+digits.slice(-precision):alternate?'.':'')+'p'+(exponent<0?'-':'+')+Math.abs(exponent); }
// 양의 float 본문과 실제 부호를 만들며 NaN/Inf도 signbit/대소문자를 보존한다.
function floating(value,type,precision,flags) { const parts=numberParts(value),lower=type.toLowerCase(),alternate=flags.includes('#');precision??=lower==='a'?13:6;if(precision>1100){if(lower==='g'&&!alternate)precision=1100;else throw new RangeError('R 원격 명령 printf의 실제1024BYTE 지역 범위');}let text;if(!Number.isFinite(value))text=Number.isNaN(value)?'nan':'inf';else if(lower==='f')text=fixed(parts,precision,alternate);else if(lower==='e')text=scientific(parts,precision,alternate);else if(lower==='g')text=general(parts,precision,alternate);else text=hexadecimal(parts,precision,alternate);if(type===type.toUpperCase())text=text.toUpperCase();return{body:text,sign:parts.negative?'-':flags.includes('+')?'+':flags.includes(' ')?' ':''}; }
// 실제 형식 길이는 x64 MSVC의 long32/long long·uintptr64와 hh/h 절삭을 따른다.
function integerWidth(size) { return size==='hh'?8:size==='h'?16:['ll','I64','j','z','t'].includes(size)?64:32; }
// 한 필드의 raw BYTE 폭·부호/접두·정밀도·좌우/0 채움을 적용한다.
function field(type,size,value,flags,width,precision) {
    let body,sign='',prefix='',numeric=false,zero=flags.includes('0'),lower=type.toLowerCase();
    if(type==='s'||type==='S'){if(size==='l'||type==='S'){if(typeof value!=='string'||Array.from(value.split('\0')[0]).some((character)=>character.codePointAt(0)>127))throw new RangeError('R 원격 printf C locale의 wide 문자열 변환 실패');}body=raw(value);if(precision!==undefined)body=body.slice(0,precision);zero=false;}
    else if(type==='c'||type==='C'){const character=Number(integer(value));if((size==='l'||type==='C')&&(character<0||character>127))throw new RangeError('R 원격 printf C locale의 wide 문자 변환 실패');body=String.fromCharCode(character&255);zero=false;}
    else if('diuoxX'.includes(type)){numeric=true;const bits=integerWidth(size),signed=type==='d'||type==='i',number=signed?BigInt.asIntN(bits,integer(value)):BigInt.asUintN(bits,integer(value)),magnitude=number<0n?-number:number,radix=type==='o'?8:lower==='x'?16:10;sign=signed?(number<0n?'-':flags.includes('+')?'+':flags.includes(' ')?' ':''):'';body=magnitude.toString(radix);if(precision===0&&!magnitude)body='';if(precision!==undefined){if(precision>1024)throw new RangeError('R 원격 명령 printf의 실제1024BYTE 지역 범위');body=body.padStart(precision,'0');zero=false;}if(flags.includes('#')){if(lower==='x'&&magnitude)prefix='0x';if(type==='o'&&!body.startsWith('0'))prefix='0';}if(type==='X'){body=body.toUpperCase();prefix=prefix.toUpperCase();}}
    else if(type==='p'){numeric=true;zero=false;body=BigInt.asUintN(64,value===null?0n:integer(value)).toString(16).toUpperCase().padStart(16,'0');}
    else{numeric=true;({body,sign}=floating(value,type,precision,flags));if(lower==='a'&&body.slice(0,2).toLowerCase()==='0x'){prefix=body.slice(0,2);body=body.slice(2);}if(!Number.isFinite(value))zero=false;}
    const padding=Math.max(0,width-sign.length-prefix.length-body.length);if(padding>=1024)throw new RangeError('R 원격 명령 printf의 실제1024BYTE 지역 범위');return bounded(flags.includes('-')?sign+prefix+body+' '.repeat(padding):zero&&numeric?sign+prefix+'0'.repeat(padding)+body:' '.repeat(padding)+sign+prefix+body);
}

// 실제 narrow printf 토큰/순차 가변 폭·정밀도를 해석한다. 미정의 인자/서식은 성공으로 바꾸지 않는다.
export function formatRootRemotePrintf(pattern,...values) {
    pattern=raw(pattern);let output='',argument=0;
    // 인자를 한 번씩 소비하고 삽입한 문자열의 %를 다시 서식으로 해석하지 않는다.
    const next=()=>{if(argument>=values.length)throw new TypeError('R 원격 printf 실제 인자 부족');return values[argument++];};
    // 서식 문자열을 훑어 인자를 끼워 넣은 결과를 만든다.
    for(let at=0;at<pattern.length;){if(pattern[at]!=='%'){output=bounded(output+pattern[at++]);continue;}if(pattern[at+1]==='%'){output=bounded(output+'%');at+=2;continue;}const token=/^%([-+ #0]*)(\*|\d*)(?:\.(\*|\d*))?(hh|ll|I64|I32|h|l|j|z|t|L)?([diuoxXscSCfFeEgGaAp])/u.exec(pattern.slice(at));if(!token)throw new TypeError('R 원격 printf의 실제 지원 서식 필요');let[,flags,rawWidth,rawPrecision,size,type]=token,width=rawWidth==='*'?Number(BigInt.asIntN(32,integer(next()))):Number(rawWidth||0),precision=rawPrecision==='*'?Number(BigInt.asIntN(32,integer(next()))):rawPrecision===undefined?undefined:Number(rawPrecision||0);if(width<0){flags+='-';width=-width;}if(precision<0)precision=undefined;if(width>=1024||!Number.isSafeInteger(width)||(precision!==undefined&&!Number.isSafeInteger(precision)))throw new RangeError('R 원격 명령 printf의 실제1024BYTE 지역 범위');output=bounded(output+field(type,size,next(),flags,width,precision));at+=token[0].length;}
    return Uint8Array.from(output,(character)=>character.charCodeAt(0));
}

// 실제 서버의 네 세션은 이 생성 함수로 좁은 CRT 서식 장치까지 한 번 고정한다.
export function createRootRemoteCommandSession() { return new RootRemoteCommandSession({format:formatRootRemotePrintf}); }
