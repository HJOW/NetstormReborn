// 수정 없는 CPP 공개 대기실/실제 TCP의 전체 명단·요청/Player·장부를 JS 실제 TCP와 독립 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {replayLobbyCase} from './lan-battle-lobby-cpp-support.mjs';
// 실험 중에만 Git 제외 초안을 읽으며 일반 회귀는 동결 관측과 SHA를 요구한다.
const fixture=process.env.NETSTORM_LOBBY_CPP_FIXTURE??new URL('./fixtures/lan-battle-lobby-cpp-20261205.jsonl',import.meta.url);

test('CPP 실제 loopback 대기실12사례/86상태의 전체 필드·원시 Player·명단/Zone·요청·장부가 같다',async(t)=>{
    const bytes=fs.readFileSync(fixture),rows=bytes.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),inputs=rows.filter((row)=>row.kind==='input');assert.equal(inputs.length,12);assert.equal(rows.filter((row)=>row.kind==='state').length,86);
    if(!process.env.NETSTORM_LOBBY_CPP_FIXTURE){const metadata=JSON.parse(fs.readFileSync(new URL(fixture.href+'.json'),'utf8'));assert.equal(metadata.sha256,createHash('sha256').update(bytes).digest('hex'));assert.equal(metadata.cases,12);assert.equal(metadata.states,86);}
    for(const input of inputs){ // 같은 사례들을 순차 실행하며 실패하면 실제 입력 사례와 원래 OS/기한 오류를 함께 남긴다.
        try{await replayLobbyCase(t,input,rows.filter((row)=>row.kind==='state'&&row.id===input.id));}
        catch(error){throw new Error('CPP LAN 대기실 실제 사례 실패: '+input.id,{cause:error});}
    }
});
