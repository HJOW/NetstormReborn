// 메타 입장 감시의 실제 옵션 관문과 바이트 경계를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {monitorNativeMetaParticipant} from '../src/network/native-meta-participant-monitor.js';

// NUL 종료된 단일 바이트 문자열을 만든다.
const encoded=text=>Uint8Array.from([...text].map(char=>char.charCodeAt(0)).concat(0));

test('경고가 감시 관문보다 먼저 실행되고 자기 이름은 EVERYONE으로 제출된다',()=>{
 const calls=[],hooks={focused:()=>{calls.push('focused');return false;},focus:()=>calls.push('focus'),handle:()=>{calls.push('handle');return encoded('Player');},message:()=>{calls.push('message');return 'hello';},format:()=>{calls.push('format');return '%s';},submit:(format,line)=>calls.push([format,line])};
 monitorNativeMetaParticipant({alert:1,monitor:1},encoded('pLaYeR'),hooks);
 assert.deepEqual(calls,['focused','focus','handle','message','format',['%s','EVERYONE: hello\n']]);
 calls.length=0;monitorNativeMetaParticipant({alert:1,monitor:0},encoded('X'),hooks);assert.deepEqual(calls,['focused','focus']);
});

test('원격 이름, 종료 NUL과 256바이트 경계를 지킨다',()=>{
 let result;const hooks={handle:()=>encoded('Me'),message:()=>`hi\0ignored`,format:()=>'%s',submit:(_format,line)=>{result=line;}};
 monitorNativeMetaParticipant({alert:0,monitor:1},encoded('Other'),hooks);assert.equal(result,'Other: hi\n');
 hooks.message=()=> 'x'.repeat(247);monitorNativeMetaParticipant({alert:0,monitor:1},encoded('Other'),hooks);assert.equal(result.length,255);
 hooks.message=()=> 'x'.repeat(248);assert.throws(()=>monitorNativeMetaParticipant({alert:0,monitor:1},encoded('Other'),hooks),RangeError);
 assert.throws(()=>monitorNativeMetaParticipant({alert:0,monitor:1},new Uint8Array([65]),hooks),RangeError);
});
