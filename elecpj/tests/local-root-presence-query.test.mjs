// 내장 존재 IPC와 Windows 창의 구분·보호 요청·preload 최소 권한을 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import vm from 'node:vm';
import {createRequire} from 'node:module';

// main의 실제 제공자와 요청 검사를 그대로 사용한다.
const require=createRequire(import.meta.url), {findLocalRoot}=require('../main/local-root-presence-query.js'), {makeLocalRootHandler}=require('../main/local-root-ipc.js');

test('내장 서버가 있으면 Windows 창을 대신 조회하지 않고 없을 때만 원문 창을 확인한다',async()=>{
    const calls=[],embedded=async(root)=>{calls.push(root);return true;},native=async()=>assert.fail('내장 존재 뒤 Windows 조회'); // 실제 제공자 선택 순서를 기록한다.
    assert.equal(await findLocalRoot('root',{platform:'win32',embedded,native}),true);assert.deepEqual(calls,['root']);
    assert.equal(await findLocalRoot('root',{platform:'win32',embedded:async()=>false,native:async()=>true}),true);
    assert.equal(await findLocalRoot('root',{platform:'win32',embedded:async()=>false,native:async()=>false}),false);
    for(const platform of ['linux','darwin'])assert.equal(await findLocalRoot('root',{platform,embedded:async()=>false,native}),false); // Windows 전용 실행 파일을 다른 OS에서 추정하지 않는다.
});

test('존재 장치의 오류·잘못된 응답·미지원 OS는 부재로 바뀌지 않는다',async()=>{
    await assert.rejects(findLocalRoot('root',{embedded:async()=>{throw new Error('실제 IPC 실패');}}),/실제 IPC 실패/u);
    await assert.rejects(findLocalRoot('root',{embedded:async()=>1}),/불리언/u);
    await assert.rejects(findLocalRoot('root',{platform:'win32',embedded:async()=>false,native:async()=>{throw new Error('실제 창 조회 실패');}}),/실제 창 조회 실패/u);
    await assert.rejects(findLocalRoot('root',{platform:'win32',embedded:async()=>false,native:async()=>null}),/불리언/u);
    await assert.rejects(findLocalRoot('root',{platform:'other'}),/플랫폼/u);
});

test('보호 존재 요청은 owner 생성·추가 필드·다른 출처 없이 실제 불리언/오류만 반환한다',async()=>{
    let queried=0,value=true;const handler=makeLocalRootHandler({getService:()=>assert.fail('존재 조회의 불필요한 서비스 생성'),findServer:async()=>{queried++;if(value instanceof Error)throw value;return value;},isTrustedSender:(event)=>event.trusted===true}); // 요청 전후 실제 조회 횟수를 확인한다.
    assert.deepEqual(await handler({trusted:true},{op:'exists'}),{ok:true,value:true});value=false;assert.deepEqual(await handler({trusted:true},{op:'exists'}),{ok:true,value:false});
    assert.equal((await handler({trusted:false},{op:'exists'})).ok,false);assert.equal((await handler({trusted:true},{op:'exists',port:1})).ok,false);assert.equal(queried,2);
    value=new Error('실제 존재 장치 실패');assert.deepEqual(await handler({trusted:true},{op:'exists'}),{ok:false,error:value.message});value='false';assert.equal((await handler({trusted:true},{op:'exists'})).ok,false);
});

test('preload의 존재 API는 호출 인수와 Node API를 넘기지 않고 고정 요청/실제 응답만 제공한다',async()=>{
    const calls=[];let host,result={ok:true,value:true}; // sandbox preload가 받을 제한된 Electron 경계다.
    vm.runInNewContext(fs.readFileSync(new URL('../preload/preload.js',import.meta.url),'utf8'),{require:(name)=>{assert.equal(name,'electron');return{contextBridge:{exposeInMainWorld:(_name,value)=>{host=value;}},ipcRenderer:{invoke:async(...args)=>{calls.push(args);return result;}}};}});
    assert.equal(await host.localRoot.exists('ignored'),true);assert.equal(calls[0][0],'netstorm:local-root');assert.deepEqual(JSON.parse(JSON.stringify(calls[0][1])),{op:'exists'});assert.equal(calls[0].length,2);
    result={ok:false,error:'OS 조회 실패'};await assert.rejects(host.localRoot.exists(),/OS 조회 실패/u);assert.equal(host.require,undefined);assert.equal(host.ipcRenderer,undefined);
});
