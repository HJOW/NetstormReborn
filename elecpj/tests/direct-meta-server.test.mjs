// 멀티플레이어 서버 IPv4[:포트] 직접 접속 해석·상태(EL-MPIP-1) 시험이다. cpppj CP1561·dotnetpj 2.439와 같은 규칙을 고정한다. (2026-12-24 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import {parseMultiplayerServerAddress,DirectMetaServer,DIRECT_META_LOGIN_SECONDS} from '../src/network/direct-meta-server.js';
import {runLocalServerConnectionState} from '../src/network/local-server-connection-state.js';
import {runMetaLoginStateAsync} from '../src/network/meta-login-state.js';

// 정상 입력은 앞자리 0을 지운 host와 포트(생략 시 기본 포트)로 정규화한다.
test('유니캐스트 IPv4와 선택 포트를 정규화한다',()=>{
    // 정상 주소 입력마다 정규화된 host와 port를 확인한다.
    for(const [text,host,port] of [['127.0.0.1:24780','127.0.0.1',24780],['  010.000.001.002\t','10.0.1.2',6800],['223.255.255.255:65535','223.255.255.255',65535]])
        assert.deepEqual(parseMultiplayerServerAddress(text,6800),{host,port});
});
// 이름·옥텟 범위·비유니캐스트·포트 범위·빈 값은 거부한다.
test('잘못된 주소를 거부한다',()=>{
    // 잘못된 주소 문자열이 모두 예외를 내는지 확인한다.
    for(const text of ['','example.com','1.2.3','1.2.3.4.5','256.1.1.1','0.1.2.3','224.0.0.1','1.2.3.4:0','1.2.3.4:70000','1.2.3.4:','1.2.3.4:+80','1. 2.3.4'])
        assert.throws(()=>parseMultiplayerServerAddress(text,6800),RangeError,text);
    assert.throws(()=>parseMultiplayerServerAddress('10.0.0.1',0),RangeError);
});
// 기한·응답·실패 안내·36 쓰기가 cpppj와 같은 순서로 동작한다.
test('직접 접속 상태의 기한과 안내는 한 번만 동작한다',()=>{
    const direct=new DirectMetaServer();direct.arm(100);direct.markFailed();assert.equal(direct.active,false);assert.equal(direct.deadline,0);assert.equal(direct.takeFailure(),false);
    direct.select({host:'10.0.0.2',port:6800});assert.equal(direct.endpoint,'10.0.0.2:6800');direct.arm(100);
    assert.equal(direct.takeExpired(27,100+DIRECT_META_LOGIN_SECONDS-0.1),false);assert.equal(direct.takeExpired(33,999),false);assert.equal(direct.takeExpired(26,115),true);assert.equal(direct.takeExpired(26,999),false);
    direct.arm(200);direct.answered();assert.equal(direct.takeExpired(27,999),false);direct.markFailed();assert.equal(direct.takeFailure(),true);assert.equal(direct.takeFailure(),false);
    const block=new Uint32Array(36).fill(0xcccccccc);direct.select({host:'192.168.0.4',port:25780});direct.writeFound(block,6800);
    const bytes=new Uint8Array(block.buffer);assert.equal(String.fromCharCode(...bytes.subarray(8,19)),'192.168.0.4');assert.equal(bytes[19],0);assert.equal(block[0x30/4],25780);assert.equal(block[0],0xcccccccc);assert.equal(block[0x34/4],0xcccccccc);
    direct.clear();assert.throws(()=>direct.writeFound(block,6800));
});
// 36은 직접 접속이면 서버 접촉 문구를, 아니면 원문 발견 문구를 쓴다.
test('36 진행 문구는 직접 접속에서만 바뀐다',()=>{
    // 직접 접속 여부 두 경우의 36번 상태 진행 문구와 접속 순서를 확인한다.
    for(const direct of [true,false]){
        const state={current:new Uint32Array(36),next:new Uint32Array(36),immediate:new Uint32Array(36)},calls=[];state.current[0]=36;
        const d=new DirectMetaServer();d.select({host:'203.0.113.9',port:24780});d.writeFound(state.current,6800);
        runLocalServerConnectionState(state,36,{direct:()=>direct,progress:(text,protocol)=>calls.push(text+'/'+protocol),closeDiscovery:()=>calls.push('close'),connect:(endpoint,port,zone)=>{calls.push(endpoint+':'+port+'/'+zone);return true;}});
        assert.deepEqual(calls,[direct?'Contacting multiplayer server./false':'Local %s server found./true','close','203.0.113.9:24780/1']);assert.equal(state.next[0],26);
    }
});
// 20 문구와 26 실패 다음 State는 직접 접속에서만 바뀐다.
test('20·26 실패는 직접 접속에서 주소 안내와 20 복귀를 쓴다',async()=>{
    // 직접 접속 여부에 따른 20·26 실패 안내와 다음 State를 확인한다.
    for(const direct of [true,false]){
        const fail={current:new Uint32Array(36),next:new Uint32Array(36)},calls=[];fail.current[0]=20;
        await runMetaLoginStateAsync(fail,20,{direct:()=>direct,progress:(text)=>calls.push(text)},()=>{});
        assert.deepEqual(calls,[direct?'Multiplayer server connection failed. Check the address and port.':'Failed to connect.']);assert.equal(fail.next[0],3);
        const wait={current:new Uint32Array(36),next:new Uint32Array(36)};wait.current[0]=26;
        await runMetaLoginStateAsync(wait,26,{direct:()=>direct,status:()=>-1,open:()=>true,disconnect:()=>{}},()=>{});
        assert.equal(wait.next[0],direct?20:38);
    }
});
