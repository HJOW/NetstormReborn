// 동일 입력의 CPP 실제 관측과 Root 주소/기록·0Fh 현재 쓰기를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {rootLoginInputs,rootLoginInputText} from '../tools/root-login-inputs.mjs';
import {readRootServerRecord,resolveRootServerEndpoint} from '../src/network/root-server-endpoint.js';
import {observeRootLoginReply,receiveRootLoginReply} from '../src/network/raw-root-login-reply.js';
// 원문 결과와 입력의 고정 해시를 각각 확인한다.
const bytes=fs.readFileSync(new URL('./fixtures/root-login-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/root-login-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=bytes.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t')),inputs=rootLoginInputs(),sha=(value)=>createHash('sha256').update(value).digest('hex'),hex=(value)=>Buffer.from(value).toString('hex');
// 실제 선택된 필드만 입력하고 주변 미작성 scratch는 유지한다.
function put(bytes,at,value,width=4) { for(let byte=0;byte<width;byte++)bytes[at+byte]=value>>>(8*byte); } // BYTE/WORD/DWORD 입력이다.
// 오류 전후 같은 저장소/현재 상태를 확인할 독립 물리다.
function storage(phase=23,size=432) { return{state:{old:new Uint32Array(36),phase:Uint32Array.from({length:36},(_,index)=>index===0?phase:0),immediate:new Uint32Array(36),current:new Uint32Array(36),next:new Uint32Array(36).fill(0xcccccccc)},zones:new Uint8Array(size).fill(0xaa),refresh:{value:7}}; }

test('Root CPP 관측38행과 독립 입력/관측 바이트의 SHA가 고정되어 있다',()=>{assert.equal(inputs.length,38);assert.equal(rows.length,inputs.length);assert.equal(metadata.rows,rows.length);assert.equal(sha(bytes),metadata.sha256);assert.equal(sha(rootLoginInputText()),metadata.inputSha256);});

test('CPP 실제 주소11·서버 필드7관측의 첫 패턴/현재 설정 조회·DWORD/79BYTE와 부분 목적지가 같다',()=>{
    for(const input of inputs.filter((value)=>value.kind==='endpoint'||value.kind==='record')){ // 같은 좁은 BYTE 입력을 실제 JS 공개 함수에 전달한다.
        const data=new Uint8Array(Buffer.from(input.data,'hex'));let failed=false,result;
        if(input.kind==='endpoint'){let endpoint={host:'',port:0},calls=0;try{endpoint=resolveRootServerEndpoint(data,input.a,()=>{calls++;return input.b;});}catch{failed=true;}result=['root',input.kind,input.name,String(Number(failed)),Buffer.from(endpoint.host,'latin1').toString('hex'),String(endpoint.port),String(calls)];}
        else{const endpoint=new Uint8Array(input.a).fill(0xaa),name=new Uint8Array(input.b).fill(0xbb),subscriber={value:123};try{readRootServerRecord(data,endpoint,name,subscriber);}catch{failed=true;}result=['root',input.kind,input.name,String(Number(failed)),hex(endpoint),hex(name),String(subscriber.value)];}
        assert.deepEqual(result,rows.find((row)=>row[1]===input.kind&&row[2]===input.name),input.kind+' '+input.name);
    }
});

test('CPP 실제 Root 응답15관측의 목록→존→친구→현재 phase·실패 전 부분 쓰기가 같다',()=>{
    for(const input of inputs.filter((value)=>value.kind==='reply')){ // 실제 CPP에 전달한 정상/compact/손상 입력을 그대로 비교한다.
        const data=new Uint8Array(Buffer.from(input.data,'hex')),globals=storage(input.a,input.b);let failed=false,trace='';const hooks={version:(major,minor)=>{trace+='version:'+major+':'+minor+';';return input.name!=='version-denied';},clearZones:()=>{trace+='clear;';globals.zones.fill(0);},checksum:(value)=>{trace+='checksum:'+value+';';},server:(value)=>{trace+='server:'+Buffer.from(value,'latin1').toString('hex')+';';if(input.name==='server-failure')throw new Error('선택된 서버 장치 실패');},saveServers:()=>{trace+='save;';if(input.name==='save-failure')throw new Error('선택된 저장 장치 실패');}};try{receiveRootLoginReply(data,globals,hooks);}catch{failed=true;}
        assert.deepEqual(['root',input.kind,input.name,String(Number(failed)),trace,[globals.state.next[0],globals.state.next[13],globals.state.next[20],globals.refresh.value].join(','),hex(globals.zones)],rows.find((row)=>row[1]===input.kind&&row[2]===input.name),'CPP 실제 '+input.name);
    }
});

test('CPP 실제 Root observer5관측의 signed 길이·세 진단 복귀 뒤 현재 필드 재조회·수신 무효과가 같다',()=>{
    for(const input of inputs.filter((value)=>value.kind==='observe')){ // 성공/실패 뒤 실제 입력 BYTE 전체를 비교한다.
        const data=new Uint8Array(Buffer.from(input.data,'hex'));let failed=false,trace='';try{observeRootLoginReply(data,input.a,(expression,line)=>{trace+=expression+':'+line+';';if(input.name==='mutate'){if(line===0x3ac)put(data,12,10);if(line===0x3ad)put(data,10,2,1);if(line===0x3ae)put(data,11,3,1);}});}catch{failed=true;}assert.deepEqual(['root',input.kind,input.name,String(Number(failed)),hex(data),trace||'-'],rows.find((row)=>row[1]===input.kind&&row[2]===input.name),'CPP 실제 '+input.name);
    }
});

test('버전 거부/미선택 장치는 packet/World를 앞에서 요구하지 않고 선택 효과의 예외는 보존한다',()=>{
    const header=Uint8Array.of(1,15,8,0,11,0,78,0),g=storage();receiveRootLoginReply(header,{state:g.state},{version:()=>false});assert.equal(g.state.next[0],12);assert.equal(g.state.next[20],0);assert.equal(g.state.next[13],0xcccccccc);assert.equal(g.refresh.value,7);assert.ok(g.zones.every((byte)=>byte===0xaa));assert.doesNotThrow(()=>observeRootLoginReply(null,0));assert.throws(()=>receiveRootLoginReply(header,g,{}),/장치/u);let clears=0;assert.throws(()=>receiveRootLoginReply(header,g,{version:()=>true,clearZones:()=>{clears++;},checksum:()=>{}}),/물리/u);assert.equal(clears,1);assert.equal(g.state.next[0],12);assert.throws(()=>resolveRootServerEndpoint('host',99,null),/조회/u);assert.deepEqual(resolveRootServerEndpoint('host:17',0,null),{host:'host',port:17});assert.throws(()=>resolveRootServerEndpoint('가',0,()=>1),/BYTE/u);
});
