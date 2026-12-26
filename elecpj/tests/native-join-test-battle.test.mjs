// CPP의 실제 공개 Join25사례를 전체 물리·파일·부분 실패까지 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {nativeJoinTestBattleCase} from './native-join-test-battle-support.mjs';
import {GameAuxState} from '../../webpj/www/core/game-aux-state.js';
import {ClientLocalStateGlobals} from '../../webpj/www/core/client-local-state-globals.js';
import {ClientSubscriberGlobals} from '../../webpj/www/core/client-subscriber-globals.js';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {joinNativeTestBattle} from '../src/network/native-join-test-battle.js';

// fixture 전체 BYTE와 독립 입력에서 얻은 모든 행을 생략 없이 비교한다.
test('CPP 공개 Native Join25사례의 전체720BYTE·현재 전역·실제 기록 파일·Source 실패가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/native-join-test-battle-cpp-20261206.tsv',import.meta.url)),meta=JSON.parse(fs.readFileSync(new URL('./fixtures/native-join-test-battle-cpp-20261206.tsv.json',import.meta.url),'utf8')),sha=(value)=>createHash('sha256').update(value).digest('hex');assert.equal(sha(bytes),meta.sha256);
    let actual=[],at=0,cases=0,rows=0,warnings=0,last=-1;
    for(const line of bytes.toString('utf8').replace(/\n$/u,'').split('\n')){
        const expected=line.split('\t');if(line==='To join test battle, you must be zsimpson, jgreer, tbratton, or kdemarest'){assert.equal(at,actual.length);assert.equal(last,[4,5,6,7,22][warnings++]);rows++;continue;} // 콘솔 경고도 정확한 앞선 사례/횟수로 검증하고 다음 warning BYTE 전체와 별도로 보존한다.
        if(expected[0]==='case'){assert.equal(at,actual.length);last=Number(expected[1]);actual=nativeJoinTestBattleCase(last,expected[2]).map((row)=>row.map(String));at=0;cases++;}
        assert.deepEqual(actual[at++],expected,'행'+rows);rows++;
    } // 미작성 인접 State와 이름 거부 뒤의 현재 값도 실제 전체 행에 포함한다.
    assert.equal(at,actual.length);assert.equal(cases,25);assert.equal(rows,180);assert.equal(warnings,5);assert.equal(meta.cases,cases);assert.equal(meta.rows,rows);
    for(const[name,hash]of Object.entries(meta.sources))if(name.startsWith('elecpj/'))assert.equal(sha(fs.readFileSync(new URL('../../'+name,import.meta.url))),hash,name); // 관측/입력 코드 출처를 고정한다.
});

// 할당 입력으로 실제 지역 버퍼를 관측하며 미작성 tail을0이나38BYTE wire로 바꾸지 않았는지 확인한다.
test('직접 Join은 현재 생성 헤더와 seed0·NUL만40BYTE에 쓰고 할당 tail을 보존한다',()=>{
    const local=new ClientLocalStateGlobals(),subscribers=new ClientSubscriberGlobals(),game=new ClientGameplayGlobals(subscribers),client={gameplayGlobals:()=>game,localStateGlobals:()=>local,packetRecordOwner:()=>({requested:0}),surfaceStorage:()=>({checking:()=>0}),menu:()=>null};subscribers.handle().set(Buffer.from('jgreer'));local.testBattleAddress().set(Buffer.from('x'));
    let packet;const allocationBytes=(bytes)=>{packet=bytes;bytes.fill(0xa5);};Object.assign(game.gameAux().battleStartPeerHeader(),{message:0x97,protocol:0xff,length:3});
    assert.throws(()=>joinNativeTestBattle(client,()=>null,{allocationBytes}),/UI State 부모/u);assert.equal(packet.length,40);assert.equal(Buffer.from(packet).toString('hex'),'7f970400000000007800'+'a5'.repeat(30));assert.equal(local.state().current[0],7);
    Object.assign(game.gameAux().battleStartPeerHeader(),{message:27,protocol:0x81,length:65535});assert.throws(()=>joinNativeTestBattle(client,()=>null,{allocationBytes}),/UI State 부모/u);assert.equal(Buffer.from(packet).toString('hex'),'011bffff000000007800'+'a5'.repeat(30));
});

// 대조할 원본 실행 파일이다. 저장소에 담지 않으므로 없는 체크아웃에서는 이 대조만 건너뛴다(2026-12-27 D15 사용자 결정).
const ORIGINAL_EXE=new URL('../../originals/Netstorm.exe',import.meta.url);

// 직접 생성자 헤더는 원본 PE 초기값과 독립 owner/reset 수명으로 보존한다.
test('직접1bh 생성 헤더는 보호 PE의 BYTE/BYTE/WORD이며 일반 reset이 바꾸지 않는다',{skip:!fs.existsSync(ORIGINAL_EXE)&&'originals/Netstorm.exe 없음'},()=>{
    const exe=fs.readFileSync(ORIGINAL_EXE),pe=exe.readUInt32LE(0x3c),sections=exe.readUInt16LE(pe+6),optional=pe+24,base=exe.readUInt32LE(optional+28),table=optional+exe.readUInt16LE(pe+20);
    // PE의 실제 섹션을 따라 원문 가상 주소의 파일 BYTE를 읽는다.
    const byte=(address)=>{for(let section=0;section<sections;section++){const at=table+section*40,rva=exe.readUInt32LE(at+12),size=exe.readUInt32LE(at+16);if(address-base>=rva&&address-base-rva<size)return exe[exe.readUInt32LE(at+20)+address-base-rva];}throw new Error('보호 PE 주소 없음');};
    const first=new GameAuxState(),second=new GameAuxState(),header=first.battleStartPeerHeader();assert.deepEqual(header,{message:byte(0x52ed78),protocol:byte(0x52ed79),length:byte(0x52ed7c)|(byte(0x52ed7d)<<8)});assert.deepEqual(header,{message:27,protocol:1,length:38});
    header.message=0x97;header.protocol=0xff;header.length=3;first.resetForGeneralWorld();assert.equal(first.battleStartPeerHeader(),header);assert.deepEqual(header,{message:0x97,protocol:0xff,length:3});assert.deepEqual(second.battleStartPeerHeader(),{message:27,protocol:1,length:38});
});
