// 실제 세 창의 OS 관측과 같은 실행 프레임/시각·전체 Session 출처를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
import {gunzipSync} from 'node:zlib';
import {readCppLanSocketInput} from '../tools/cpp-lan-socket-input.mjs';
import {parseCppSocketTable} from '../tools/cpp-socket-table.mjs';

// 새 실제 세 창 자료만 읽는다(E2199 자료와 구분한다). 게임/소켓/시계는 실행하지 않는다.
const folder=fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2226/',import.meta.url)),input=readCppLanSocketInput(folder);
// 변형 거부 검사의 바탕도 같은 원시 파일이며 fixture 자체는 수정하지 않는다.
const peerText=gunzipSync(fs.readFileSync(new URL('./fixtures/cpp-lan-socket-input-e2226/peer.sockets.tsv.gz',import.meta.url))).toString('utf8');

test('실제 세 C++ 창의 전체 소켓 반환/바이트는 같은 시각·프레임·입력과 정상 반납을 보존한다',()=>{
    assert.equal(input.manifest.capture,'E2226');assert.equal(input.result.passed,true);assert.deepEqual(input.clients.map(client=>client.socketTable.rows.length),[5500,3712,2250]);
    for(const client of input.clients){ // 수락을 포함한 실제 핸들 생성/반납을 원래 순서대로 독립 대조한다.
        const active=new Set(),rows=client.socketTable.rows;
        for(const row of rows){ // 같은 정수 핸들이 나중에 재사용된 경우도 앞선 close 뒤에만 허용한다.
            if(['socket','accept'].includes(row.op)&&row.result>=0n){assert.equal(active.has(row.result),false);active.add(row.result);}
            else if(!['select','milliseconds'].includes(row.op))assert.equal(active.has(row.socket),true,row.op+' 현재 실제 핸들');
            if(row.op==='close'&&row.result===0n)assert.equal(active.delete(row.socket),true);
            if(row.op==='recv'&&row.result<0n){assert.equal(row.error,10035);assert.equal(row.parsed.bytes.length,0);} // 현재 실행에서 실제 미도착은 Winsock would-block이며 가짜 EOF가 아니다.
        }
        assert.equal(active.size,0);assert.deepEqual(client.actions.slice(0,5).map(row=>row.frame),[3,35,42,63,70]);assert.equal(client.checkpoint.length,976);
    }
});

test('같은 실제 실행에서 Peer72는 MOD 응답 미도착이고 Remote72는 응답/ACK 뒤 Join을 송신한다',()=>{
    const peer=input.clients[1],remote=input.clients[2];
    for(const [client,frame,queries] of [[peer,73,1],[remote,72,2]]){ // 다른 실행의 알림 시각을 Canonical 테이프에 대입하지 않는다.
        const rows=client.socketTable.rows,reply=rows.find(row=>row.op==='recv'&&row.result===16n&&row.data.startsWith('fffe4e534d4c010002'));
        assert.equal(reply.frame,frame);assert.equal(rows.find(row=>row.op==='send'&&row.data.startsWith('ff04330001872f004e524c31')).frame,frame);
        const boundary=client.frameTable.rows.filter(row=>row.frame===72);assert.equal(boundary[1].offset-boundary[0].offset-1,queries);
    }
    const waiting=peer.socketTable.rows.filter(row=>row.frame===72&&row.op==='recv');assert.equal(waiting.length,1);assert.equal(waiting[0].result,-1n);assert.equal(waiting[0].error,10035);assert.equal(waiting[0].parsed.wanted,16);
});

test('소켓 관측의 미마감·누락 순서·변조 BYTE·미지원 API는 완료 자료로 읽지 않는다',()=>{
    assert.throws(()=>parseCppSocketTable(peerText.slice(0,peerText.lastIndexOf('end\t'))),/마감/u);
    assert.throws(()=>parseCppSocketTable(peerText.replace('\n1\t','\n2\t')),/순서/u);
    assert.throws(()=>parseCppSocketTable(peerText.replace('fffe4e534d4c0100020000008f000000','fffe4e534d4c0100020000008f0000')),/길이/u);
    assert.throws(()=>parseCppSocketTable(peerText.replace('\tsocket\t','\tunknown\t')),/미지원/u);
    assert.throws(()=>parseCppSocketTable(peerText.replace('\tconnect\t','\tclose\t')),/close/u);
    const selected=peerText.split('\n').find(line=>{const cells=line.split('\t');return cells[4]==='select'&&cells[6]==='1';}),cells=selected.split('\t');cells[6]='0'; // 실제 준비 집합을 남긴 채 반환만0으로 위조한 사본이다.
    assert.throws(()=>parseCppSocketTable(peerText.replace(selected,cells.join('\t'))),/준비 결과/u);
});

test('다른 프레임/시각 쌍과 원래 캡처 번호 변조를 같은 실행 관측으로 합치지 않는다',()=>{
    const client=input.clients[1];
    assert.throws(()=>parseCppSocketTable(peerText,{frames:client.frameTable}),/쌍/u);
    assert.throws(()=>parseCppSocketTable(peerText,{frames:input.clients[0].frameTable,time:input.clients[0].timeTape}),/프레임 위치/u);
    const frames={...client.frameTable,rows:client.frameTable.rows.map(row=>({...row,frame:row.frame+1}))}; // 원문 복제만 변형하고 기록 파일은 보존한다.
    assert.throws(()=>parseCppSocketTable(peerText,{frames,time:client.timeTape}),/프레임 위치/u);
});
