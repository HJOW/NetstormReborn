// 실제 CRT24복합서식·260 IEEE 경계와 고정 세션의 printf 연결을 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import crypto from 'node:crypto';
import {formatRootRemotePrintf,createRootRemoteCommandSession} from '../src/root/remote-command-format.js';

// 실제 CPP 전체 출력과 출처 해시다. 범위 실패의 빈 마지막 열도 보존한다.
const fixture=fs.readFileSync(new URL('./fixtures/root-remote-printf-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-remote-printf-cpp-20261204.json',import.meta.url),'utf8')),rows=fixture.toString('utf8').replace(/\r?\n$/u,'').split(/\r?\n/u).map((row)=>row.split('\t'));
// 실제 printf의 가변 인자 타입/포인터 폭을 독립 입력으로 제공한다.
function input(mode) { switch(mode){
case 0:return['plain %% text'];
case 1:return['%s:%c:%d:%i:%u:%x:%X:%o','raw',65,-7,-2147483647,0xffffffff,0xabcdef,0xabcdef,0o777];
case 2:return['[%+08d][% 8d][%-8d][%.0d]',-7,7,7,0];
case 3:return['[%#08x][%#.0x][%#o][%#.0o]',42,0,8,0];
case 4:return['[%8.3s][%-8.3s][%.*s]','abcdef','abcdef',2,'abcdef'];
case 5:return['[%*d][%0*d][%.*d]',-8,7,8,-7,4,7];
case 6:return['%hhd:%hhu:%hd:%hu:%ld:%lu:%lld:%llu',257,257,65537,65537,-7,0xffffffff,-9223372036854775807n,18446744073709551615n];
case 7:return['%f|%.0f|%.0f|%.2f|%#.0f',1.25,2.5,3.5,1.005,2];
case 8:return['%+010.2f|% 10.2f|%-10.2f',-0,2.5,2.5];
case 9:return['%e|%.0e|%.2E|%#.0e',1.25,9.5,0.000123,1];
case 10:return['%g|%.2g|%.3g|%.3g|%#.4g',123456,99.5,0.00001234,0.0001234,12];
case 11:return['%f|%F|%e|%E|%g|%G',Infinity,-Infinity,NaN,NaN,-0,-0];
case 12:return['%a|%A|%.0a|%.2a',1.5,0.1,1.5,1.03125];
case 13:return['%p|%020p',0xabcdefn,null];
case 14:return['%s',null];
case 15:return['%s:%c:%s',Uint8Array.of(255,128),0,'tail'];
case 16:return['%1023s','x'];
case 17:return['%1024s','x'];
case 18:return['%.100f',Number.MIN_VALUE];
case 19:return['%.17g|%.17e|%.0f',0.1,0.1,1000000000000000128];
case 20:return['%zu:%td:%I64u',18446744073709551615n,-7n,18446744073709551615n];
case 21:return['%.*s|%.*f',-1,'abcdef',-1,1.25];
case 22:return['[%#.0g][%#.0G][%.0g]',0,12,12];
case 23:return['%.3a|%a|%a',1.9998779296875,Number.MIN_VALUE,-0];
default:throw new Error('실제 CPP printf 서식 입력 범위');} }

test('CRT24복합서식과 IEEE 경계260개의 현재 출력/길이·실패가 같다',()=>{
    assert.equal(crypto.createHash('sha256').update(fixture).digest('hex'),metadata.fixtureSha256);assert.equal(rows.length,284);
    // float 기대값은 실제 CPP 출력이고 JS는 관측의 원래64bit 입력만 해석한다.
    for(const row of rows){const mode=Number(row[0]),session=createRootRemoteCommandSession();let args;if(mode<24)args=input(mode);else{const view=new DataView(new ArrayBuffer(8));view.setBigUint64(0,BigInt('0x'+row[5]),true);args=[row[4],view.getFloat64(0,true)];}if(row[1]==='ok')session.printf(...args);else assert.throws(()=>session.printf(...args),/1024BYTE/u);assert.equal(session.state().outputLength,Number(row[2]),mode+' length');assert.equal(Buffer.from(session.state().output.subarray(0,session.state().outputLength)).toString('hex'),row[3],mode+' output');}
});

test('서식은 실제 raw BYTE/정수 폭·인자 순서·지역 끝NUL을 보존하고 미정의 입력을 거부한다',()=>{
    assert.deepEqual([...formatRootRemotePrintf('%s',Uint8Array.of(255,128,0,65))],[255,128]);assert.equal(Buffer.from(formatRootRemotePrintf('%hhd:%I32u',255,-1)).toString(),'-1:4294967295');assert.equal(Buffer.from(formatRootRemotePrintf('%s:%*.*f','%d',8,2,1.005)).toString(),'%d:    1.00');assert.equal(Buffer.from(formatRootRemotePrintf('%.0f:%.0f:%.0f:%.0f',0.5,1.5,2.5,-2.5)).toString(),'0:2:2:-2');assert.throws(()=>formatRootRemotePrintf('%d'),/인자 부족/u);assert.throws(()=>formatRootRemotePrintf('%n',{}),/실제 지원 서식/u);assert.throws(()=>formatRootRemotePrintf('%d',1.5),/정수/u);assert.throws(()=>formatRootRemotePrintf('%99999999s','x'),/1024BYTE/u);const session=createRootRemoteCommandSession();session.printf('%s','x'.repeat(1023));assert.equal(session.state().outputLength,1023);assert.throws(()=>session.printf('%s','x'.repeat(1024)),/1024BYTE/u);assert.equal(session.state().outputLength,1023);
});
