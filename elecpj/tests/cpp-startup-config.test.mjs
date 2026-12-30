// 같은 실제 세 창의 부팅 전 원문/CLI·환경·종료 후 불변을 시각 기록과 독립 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {fileURLToPath} from 'node:url';
import {readCppLanSocketInput} from '../tools/cpp-lan-socket-input.mjs';
import {parseCppStartupConfig} from '../tools/cpp-startup-config.mjs';

// 새 실행 자료(E2229)만 읽는다. 이전 자료(E2226)에 누락된 부팅 파일을 덧붙이지 않는다.
const folder=new URL('./fixtures/cpp-lan-socket-input-e2229/',import.meta.url),input=readCppLanSocketInput(fileURLToPath(folder));
// 각 변형 검사는 원문 사본만 사용하고 기존 fixture는 수정하지 않는다.
const text=fs.readFileSync(new URL('host.startup.json',folder),'utf8'),read=name=>new Uint8Array(fs.readFileSync(new URL('host.'+name,folder)));

test('새 세 창의 초기 외부 설정은 setup 기본1·CLI 포트/이름이며 원본 후보는 종료 후에도 동일하다',()=>{
    assert.equal(input.manifest.capture,'E2229');assert.deepEqual(input.clients.map(client=>client.socketTable.rows.length),[5609,3772,2171]);
    for(const client of input.clients){ // 같은 역할의 시작 입력을 최종 cfg/checkpoint·시간 테이프에서 유추하지 않는다.
        const {startup}=client;assert.equal(startup.startupStateCheck,1);assert.equal(startup.snapshot.userDataExisted,false);assert.equal(startup.snapshot.verifiedUnchangedOnExit,true);assert.deepEqual(Object.keys(startup.snapshot.files),['user.cfg','options.cfg','dev.cfg','guild.cfg','setup.cfg']);assert.equal(startup.snapshot.files['options.cfg'].existed,false);assert.equal(startup.raw['setup.cfg'].length,17433);assert.equal(startup.values.SCREENW,'1024');assert.equal(startup.values.SCREENH,'768');assert.equal(startup.values.lanServerAddress,'127.0.0.1');assert.equal(Number(startup.values.gameServerPort),input.result.ports[client.owner]);
    }
});

test('초기 외부 설정의 CLI는 원문 setup보다 우선하며 부팅 직전 입력만 조회한다',()=>{
    const snapshot=JSON.parse(text);snapshot.command[6]+=';startupStateCheck=0';const startup=parseCppStartupConfig(JSON.stringify(snapshot),read);assert.equal(startup.startupStateCheck,0);assert.equal(input.clients[0].startup.startupStateCheck,1);
});

test('초기 사용자 부재/환경/후보 순서와 종료 후 불변이 변조되면 같은 부팅 자료로 읽지 않는다',()=>{
    for(const mutate of [snapshot=>{snapshot.userDataExisted=true;},snapshot=>{snapshot.verifiedUnchangedOnExit=false;},snapshot=>{snapshot.files['setup.cfg'].after.bytes++;},snapshot=>{delete snapshot.files['dev.cfg'];},snapshot=>{snapshot.environment.USER='different';},snapshot=>{snapshot.files['options.cfg'].snapshot='startup.1.cfg';}]){ // 원문/없던 파일/환경 후보 누락을 별도 사본에서 확인한다.
        const snapshot=JSON.parse(text);mutate(snapshot);assert.throws(()=>parseCppStartupConfig(JSON.stringify(snapshot),read));
    }
});

test('초기 설정의 부분 BYTE·파일명 우회·미관측 CLI 파일 포함은 부작용 전에 거부한다',()=>{
    assert.throws(()=>parseCppStartupConfig(text,name=>read(name).subarray(1)),/해시/u);
    const path=JSON.parse(text);path.files['setup.cfg'].snapshot='../setup.cfg';assert.throws(()=>parseCppStartupConfig(JSON.stringify(path),()=>assert.fail('검증 전 파일 열기')),/파일명/u);
    const cli=JSON.parse(text);cli.command[6]+=';@unobserved.cfg';assert.throws(()=>parseCppStartupConfig(JSON.stringify(cli),()=>assert.fail('검증 전 파일 열기')),/CLI/u);
});

test('기존 E2226은 부팅 원문이 없는 그대로 남고 새 실행의 설정을 합성하지 않는다',()=>{
    const old=readCppLanSocketInput(fileURLToPath(new URL('./fixtures/cpp-lan-socket-input-e2226/',import.meta.url)));assert.ok(old.clients.every(client=>client.startup===null));
});
