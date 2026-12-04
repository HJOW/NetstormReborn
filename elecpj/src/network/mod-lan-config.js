// ModLanConfig.cpp의 공통 LAN 구성 바이트/검증/비교다. 소켓/guest/파일/난수는 실행하지 않는다.
import {MOD_API_VERSION,MOD_LIMITS} from '../../../webpj/www/modding/mod-api.js';
import {lanSha256} from './lan-sha256.js';
// 플랫폼 간 동일한 고정 프로필과 수신/신뢰 원문 상한이다.
export const MOD_LAN_VERSION=1,MOD_LAN_MAX_CONFIG_BYTES=4096,MOD_LAN_MATH_PROFILE='stdlib-fdlibm-js-v0',MOD_LAN_EXECUTION='peer-local-input-v1';
const TRUSTED_LIMIT=4*1024*1024,ZERO_HASH='0'.repeat(64),HEX=/^[a-f0-9]{64}$/u,ID=/^[a-z][a-z0-9]*(?:[.-][a-z0-9]+)*$/u,VERSION=/^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$/u; // 정확한 ASCII 어휘와 빈 구성의 고정 runtime 해시다.
// 마지막 줄바꿈도 정규식의 문자열 전체와 일치해야 한다.
function exact(pattern,value) { return typeof value==='string'&&pattern.exec(value)?.[0]===value; }
// 원문 UTF-8 BYTE를 한 번 만들며 숫자/객체를 문자열로 강제 변환하지 않는다.
function utf8(value) { if(typeof value!=='string')throw new TypeError('LAN 구성 UTF-8 문자열 필요');return new TextEncoder().encode(value); }
// JSON 값의 key 순서만 무시한다. 이미 검증된 package와 normalized의 값 일치 검사용이다.
function sameJson(left,right) { if(left===null||right===null||typeof left!=='object'||typeof right!=='object')return left===right;if(Array.isArray(left)!==Array.isArray(right))return false;const keys=Object.keys(left).sort(),other=Object.keys(right).sort();return keys.length===other.length&&keys.every((key,index)=>key===other[index]&&sameJson(left[key],right[key])); }
// 원래 SHA 입력 상한을 확인하고 UTF-8 문자열/실제 BYTE를 동기 해시한다.
export function modLanSha256(input) { const bytes=typeof input==='string'?utf8(input):input;if(!(bytes instanceof Uint8Array)||bytes.length>MOD_LIMITS.maxInstalledMods*MOD_LIMITS.maxPackageBytes+2*TRUSTED_LIMIT)throw new RangeError('LAN 해시 입력 크기/형식 오류');return lanSha256(bytes); }
// little endian 정수/길이 문자열/검증된32BYTE 해시만 같은 배열에 추가한다.
class Writer {
    // 작은 구성/명시한 신뢰 원문 자료의 BYTE 결과다.
    bytes=[];
    // 정수는 원문 DWORD 네 바이트다.
    number(value) { for(let shift=0;shift<32;shift+=8)this.bytes.push((value>>>shift)&255); } // 낮은 BYTE부터 기록한다.
    // UTF-8 BYTE 길이를 문자 수와 구별한다.
    text(value) { const bytes=utf8(value);this.number(bytes.length);for(const byte of bytes)this.bytes.push(byte); } // 실제 바이트를 순서대로 복사한다.
    // 검증된 소문자64자만32BYTE로 변환한다.
    hash(value) { if(!exact(HEX,value))throw new TypeError('LAN SHA-256 소문자64자리 필요');for(let index=0;index<64;index+=2)this.bytes.push(parseInt(value.slice(index,index+2),16)); } // 두 hex 문자마다 한 BYTE다.
    // 독립적인 실제 BYTE 배열로 확정한다.
    finish() { return Uint8Array.from(this.bytes); }
}
// 정렬/어휘를 검사하며 digest를 제외한 원문 본문을 만든다.
function body(config) {
    if(!config||!Array.isArray(config.packages)||config.packages.length>MOD_LIMITS.maxInstalledMods||!exact(HEX,config.runtimeSha256)||(!config.packages.length&&config.runtimeSha256!==ZERO_HASH))throw new TypeError('잘못된 LAN 모드 구성');const writer=new Writer();writer.bytes.push(78,83,77,76);writer.number(MOD_LAN_VERSION);writer.text(MOD_API_VERSION);writer.text(MOD_LAN_MATH_PROFILE);writer.text(MOD_LAN_EXECUTION);writer.hash(config.runtimeSha256);writer.number(config.packages.length);let previous='';
    for(const entry of config.packages){if(!exact(ID,entry.id)||entry.id.length>64||!exact(VERSION,entry.version)||entry.version.length>32||(previous&&previous>=entry.id))throw new TypeError('LAN 모드 id/버전/정렬 오류');writer.text(entry.id);writer.text(entry.version);writer.hash(entry.sha256);previous=entry.id;} // ASCII id가 반드시 오름차순이며 중복이 없어야 한다.
    return writer.finish();
}
// 실제 검증 사본과 정규화 원문만 해시하며 패키지 entry를 평가하지 않는다.
export function makeModLanConfig(enabled,trusted={}) {
    if(!Array.isArray(enabled)||enabled.length>MOD_LIMITS.maxInstalledMods)throw new RangeError('활성 LAN 모드 수 오류');const config={packages:[],runtimeSha256:ZERO_HASH,sha256:''};
    for(const entry of enabled){if(!entry?.succeeded||typeof entry.normalized!=='string'||utf8(entry.normalized).length>MOD_LIMITS.maxPackageBytes)throw new TypeError('검증되지 않은 LAN 모드');let parsed;try{parsed=JSON.parse(entry.normalized);}catch{throw new TypeError('LAN 모드 정규화 JSON 오류');}if(!sameJson(parsed,entry.package)||entry.package?.manifest?.apiVersion!==MOD_API_VERSION)throw new TypeError('변경된 LAN 모드 원문');const manifest=entry.package.manifest;config.packages.push({id:manifest.id,version:manifest.version,sha256:modLanSha256(entry.normalized)});} // 호출자의 사본/원문 순서는 바꾸지 않는다.
    config.packages.sort((left,right)=>left.id<right.id?-1:left.id>right.id?1:0);if(enabled.length){if(typeof trusted.api!=='string'||typeof trusted.math!=='string'||!trusted.api.length||!trusted.math.length||utf8(trusted.api).length>TRUSTED_LIMIT||utf8(trusted.math).length>TRUSTED_LIMIT)throw new TypeError('실제 신뢰 LAN 실행 원문 누락/크기 오류');const material=new Writer();material.text('NetStorm MOD runtime 1');material.text(trusted.api);material.text(trusted.math);config.runtimeSha256=modLanSha256(material.finish());}config.sha256=modLanSha256(body(config));return config;
}
// 현재 값이 digest와 일치할 때만 원문 본문 뒤32BYTE digest를 붙인다.
export function encodeModLanConfig(config) { const bytes=body(config);if(modLanSha256(bytes)!==config.sha256)throw new TypeError('변경된 LAN 구성 digest');const suffix=new Writer();suffix.hash(config.sha256);const result=new Uint8Array(bytes.length+32);result.set(bytes);result.set(suffix.finish(),bytes.length);if(result.length>MOD_LAN_MAX_CONFIG_BYTES)throw new RangeError('LAN 구성 크기 상한');return result; }
// 선언 길이를 실제 입력 범위와 대조한 뒤에만 읽는 작은 수신기다.
class Reader {
    // 실제 제한 입력과 다음 읽기 위치를 소유한다.
    bytes;position=0;
    // 입력을 수정하거나 길이만으로 큰 배열을 할당하지 않는다.
    constructor(bytes) { this.bytes=bytes; }
    // 부족한 실제 접두는 효과 전에 거부한다.
    take(count) { if(count>this.bytes.length-this.position)throw new RangeError('잘린 LAN 구성');const value=this.bytes.subarray(this.position,this.position+count);this.position+=count;return value; }
    // 네 바이트 little endian DWORD다.
    number() { const bytes=this.take(4);return(bytes[0]|bytes[1]<<8|bytes[2]<<16|bytes[3]<<24)>>>0; }
    // 실제 BYTE 길이 상한을 할당/디코딩보다 먼저 확인한다.
    text(limit) { const count=this.number();if(count>limit)throw new RangeError('LAN 문자열 크기 상한');return new TextDecoder('utf-8',{fatal:true}).decode(this.take(count)); }
    // 정확히32BYTE를 소문자 hex로 해석한다.
    hash() { return Array.from(this.take(32),(byte)=>byte.toString(16).padStart(2,'0')).join(''); }
}
// 전체 profile/길이/정렬/digest를 검증한 값 사본만 반환한다.
export function decodeModLanConfig(bytes) {
    if(!(bytes instanceof Uint8Array)||bytes.length>MOD_LAN_MAX_CONFIG_BYTES)throw new RangeError('LAN 구성 수신 크기/형식 오류');const reader=new Reader(bytes);if(Array.from(reader.take(4)).join(',')!=='78,83,77,76'||reader.number()!==MOD_LAN_VERSION||reader.text(16)!==MOD_API_VERSION||reader.text(64)!==MOD_LAN_MATH_PROFILE||reader.text(64)!==MOD_LAN_EXECUTION)throw new TypeError('지원하지 않는 LAN profile');const config={packages:[],runtimeSha256:reader.hash(),sha256:''},count=reader.number();if(count>MOD_LIMITS.maxInstalledMods)throw new RangeError('LAN 모드 수신 개수 상한');for(let index=0;index<count;index++)config.packages.push({id:reader.text(64),version:reader.text(32),sha256:reader.hash()}); // 검증된 최대8개만 읽는다.
    const bodySize=reader.position;config.sha256=reader.hash();if(reader.position!==bytes.length||modLanSha256(bytes.subarray(0,bodySize))!==config.sha256)throw new TypeError('잘못된 LAN 구성 digest/길이');const canonical=body(config);if(canonical.length!==bodySize||!canonical.every((byte,index)=>byte===bytes[index]))throw new TypeError('비정규 LAN 구성 본문/정렬');return config;
}
// 검증한 두 구성의 목록→버전→내용→실행 원문 순서로 첫 불일치만 반환한다.
export function compareModLanConfig(expected,actual) {
    encodeModLanConfig(expected);encodeModLanConfig(actual);const count=Math.max(expected.packages.length,actual.packages.length);
    for(let index=0;index<count;index++){if(index>=expected.packages.length)return{code:'modListMismatch',id:actual.packages[index].id};if(index>=actual.packages.length||expected.packages[index].id!==actual.packages[index].id)return{code:'modListMismatch',id:expected.packages[index].id};} // 목록은 내용 차이보다 우선한다.
    for(let index=0;index<count;index++)if(expected.packages[index].version!==actual.packages[index].version)return{code:'modVersionMismatch',id:expected.packages[index].id}; // 같은 id의 정확한 버전만 비교한다.
    for(let index=0;index<count;index++)if(expected.packages[index].sha256!==actual.packages[index].sha256)return{code:'modContentMismatch',id:expected.packages[index].id}; // 한 BYTE 변경도 별도 구성이다.
    if(expected.runtimeSha256!==actual.runtimeSha256)return{code:'modRuntimeMismatch',id:''};return{code:'',id:''};
}
