import '../../webpj/tests/nan-exact.mjs';
// 창 없는 독립 C++ 관측과 실제 JS 하위 owner의 원시 상태를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ClientGameplayGlobals} from '../../webpj/www/core/client-gameplay-globals.js';
import {dumpCppGameplayOwners,parseCppGameplayOwners} from '../tools/cpp-gameplay-owners.mjs';
import {applyGameplayOwnersInput} from './gameplay-owners-input.mjs';

// C++ 실제 초기/명시 입력 두 관측과 파일 원문 해시다.
const bytes=fs.readFileSync(new URL('./fixtures/gameplay-owners-cpp-20261215.tsv',import.meta.url));
const metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/gameplay-owners-cpp-20261215.tsv.json',import.meta.url),'utf8'));
const header='netstorm_gameplay_owners\t1\n'; // 개별 관측은 모두 같은 판번호로 시작한다.
const snapshots=bytes.toString('utf8').split(header).slice(1).map(part=>header+part);

test('Gameplay 하위 owner: 독립 C++ 초기/명시 입력과 모든 행·문자열·목록 꼬리가 같다',()=>{
    assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);assert.equal(metadata.observations,2);
    const g=new ClientGameplayGlobals(); // 실제 장기 owner만 만들며 Runtime을 설치하지 않는다.
    assert.equal(dumpCppGameplayOwners(g),snapshots[0]);applyGameplayOwnersInput(g);assert.equal(dumpCppGameplayOwners(g),snapshots[1]);
    const parsed=parseCppGameplayOwners(snapshots[1]); // count2 밖 실제 배열 원소도 관측에서 유지한다.
    assert.equal(parsed.gameplaySelection[8],'2');assert.equal(parsed.gameplayMultiple.length,31);assert.equal(parsed.gameplayMultiple.at(-1),String(0x8123021d));
    assert.deepEqual(parsed.gameplayCursorCameraBinding,['1','1']);assert.deepEqual(parsed.gameplayFinderAuthority,['1','0','1','1']);
});

test('Gameplay 하위 관측 반복은 값·배열·owner 관계와 미생성 캐시를 바꾸지 않는다',()=>{
    const g=new ClientGameplayGlobals();applyGameplayOwnersInput(g);const before=dumpCppGameplayOwners(g); // 원래 실제 데이터 참조를 함께 보관한다.
    const owners=[g.cursor,g.cursorGlobals().lifecycle(),g.cursorGlobals().placement(),g.selection.multiple,g.camera().snapshot(),g.camera().rendererView(),g.camera().savedPositions().bits];
    for(let index=0;index<5;index+=1) assert.equal(dumpCppGameplayOwners(g),before); // 시각·난수·반납을 호출하지 않는다.
    for(const [index,current] of [g.cursor,g.cursorGlobals().lifecycle(),g.cursorGlobals().placement(),g.selection.multiple,g.camera().snapshot(),g.camera().rendererView(),g.camera().savedPositions().bits].entries()) assert.equal(current,owners[index]); // 값이 같은 새 객체로 바꾸지 않았는지 주소 정체성을 검사한다.
    assert.equal(g.borrowed(),false);assert.equal(g.terrainStamp().variants,null);assert.equal(g.camera().snapshot().bytes.buffer===g.camera().rendererView().bytes.buffer,false);
});

test('Gameplay 하위 문자열은 null·빈 값·UTF-8·탭·NUL을 구분하며 손상 UTF-16을 거부한다',()=>{
    const g=new ClientGameplayGlobals();assert.deepEqual(parseCppGameplayOwners(dumpCppGameplayOwners(g)).gameplayAssertionDetail,['0','0','']);
    g.aiDebug().assertionDetail().value='';assert.deepEqual(parseCppGameplayOwners(dumpCppGameplayOwners(g)).gameplayAssertionDetail,['1','0','']);
    applyGameplayOwnersInput(g);const parsed=parseCppGameplayOwners(dumpCppGameplayOwners(g)); // C++의 NUL 포함 문자열 전체와 같은 BYTE다.
    assert.equal(Buffer.from(parsed.gameplayDescription[2],'hex').toString('utf8'),'설명\t값\0끝\n');assert.equal(Buffer.from(parsed.gameplayCostText[2],'hex').toString('utf8'),'cost\t12\0tail\n');
    g.cursorGlobals().placement().description='\ud800';assert.throws(()=>dumpCppGameplayOwners(g),/문자열/);
});

test('Gameplay 하위 float와 카메라 원시 배열은 음수0·신호 NaN·payload를 관측으로 바꾸지 않는다',()=>{
    const g=new ClientGameplayGlobals(), data=new DataView(new ArrayBuffer(8)); // binary32에서 확장된 신호 NaN을 현재 Number 필드에 입력한다.
    data.setBigUint64(0,0x7ff0000020000000n,true);g.cursor.x=data.getFloat64(0,true);g.cursor.y=-0;
    g.camera().snapshot().data.setUint32(0,0x7f800001,true);g.camera().savedPositions().bits[0]=0x7fc12345;
    const parsed=parseCppGameplayOwners(dumpCppGameplayOwners(g));assert.equal(parsed.gameplayCursorDrop[8],String(0x7f800001));assert.equal(parsed.gameplayCursorDrop[9],String(0x80000000));
    assert.equal(parsed.gameplayCameraSnapshot[0],String(0x7f800001));assert.equal(parsed.gameplaySavedCamera[0],String(0x7fc12345));assert.equal(Object.is(g.cursor.y,-0),true);
    data.setFloat64(0,g.cursor.x,true);assert.equal(data.getBigUint64(0,true),0x7ff0000020000000n);
    data.setBigUint64(0,0x7ff0000000000001n,true);g.cursor.x=data.getFloat64(0,true);assert.throws(()=>dumpCppGameplayOwners(g),/NaN 비트/); // binary32로 표현할 수 없는 payload를 임의로 자르지 않는다.
});

test('Gameplay 하위 엄격 판독은 순서·폭·길이·문자열 손상을 숨기지 않는다',()=>{
    const text=snapshots[0]; // 독립 관측을 변형해 거부 조건만 확인한다.
    const invalid=[text.trimEnd(),text.replaceAll('\n','\r\n'),text.replace(header,'netstorm_gameplay_owners\t2\n'),text.replace('gameplayPlayer\t','wrong\t'),text.replace('gameplayPlayerFlags\t0','gameplayPlayerFlags\t2'),text.replace('gameplayPlayer\t0','gameplayPlayer\t4294967296'),text.replace('gameplayPlayer\t0','gameplayPlayer\t00'),text.replace('gameplayCursorTokens\t0','gameplayCursorTokens\t-1'),snapshots[1].replace('636f7374','636F7374'),text.replace('gameplayMultiple\t30','gameplayMultiple\t31'),text.replace('gameplayMultiple\t30','gameplayMultiple\t4097'),text.replace('gameplayCostText\t1\t0\t','gameplayCostText\t0\t0\t'),text.replace('gameplayDescription\t1\t0\t','gameplayDescription\t1\t1\t0g'),text.replace('gameplayAssertionDetail\t0\t0\t','gameplayAssertionDetail\t0\t1\t00'),text+text];
    for(const value of invalid) assert.throws(()=>parseCppGameplayOwners(value),/Gameplay 하위 관측/); // 변형한 행을 정렬/정규화해 맞추지 않는다.
    assert.throws(()=>dumpCppGameplayOwners({}),/실제 owner/);const g=new ClientGameplayGlobals();g.cursor.x=undefined;assert.throws(()=>dumpCppGameplayOwners(g),/실제 float/);
});

// 실제 미션 상태는 차단값을 boolean으로 쓸 수 있으나 정수 물리는 그대로 보존한다.
test('커서 차단 boolean과 DWORD는 원래 비트로 관측한다',()=>{
    const g=new ClientGameplayGlobals();
    for(const [value,expected] of [[false,'0'],[true,'1'],[0xffffffff,'4294967295']]) { // 실제 미션과 명시 숫자 입력을 구별한다.
        g.cursor.blocked=value;assert.equal(parseCppGameplayOwners(dumpCppGameplayOwners(g)).gameplayCursorDrop[12],expected);
    }
    g.cursor.blocked=null;assert.throws(()=>dumpCppGameplayOwners(g),/DWORD/u); // 없는 물리를 임의로 0으로 만들지 않는다.
});
