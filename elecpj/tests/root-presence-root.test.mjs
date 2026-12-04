// 두 격리 게임 프로필의 공통 존재 IPC와 OS별 저장 위치·명시 검사 격리를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import {createRequire} from 'node:module';

// 실제 main 경로 해석기를 그대로 호출하며 OS/파일 IO는 고정 장치로 대체한다.
const require=createRequire(import.meta.url), {rootPresenceRoot}=require('../main/root-presence-root.js');

test('Windows의 서로 다른 게임 프로필은 같은 OS 사용자 Saved Games의 Root 존재 위치를 공유한다',()=>{
    const env={USERPROFILE:'C:\\Users\\One',NETSTORM_USER_DATA:'D:\\profile-a'},before={...env},options={platform:'win32',readSavedGames:()=> 'E:\\Moved Saves'}; // 게임 저장 경로와 OS 공통 IPC 경로를 구별한다.
    assert.equal(rootPresenceRoot({...options,env}),'E:\\Moved Saves\\Netstorm');
    assert.equal(rootPresenceRoot({...options,env:{...env,NETSTORM_USER_DATA:'D:\\profile-b'}}),'E:\\Moved Saves\\Netstorm');assert.deepEqual(env,before);
});

test('Linux/macOS에서도 게임 프로필을 제외한 같은 홈의 .netstorm을 선택한다',()=>{
    for(const platform of ['linux','darwin'])assert.equal(rootPresenceRoot({platform,homedir:'/home/one',env:{NETSTORM_USER_DATA:'/tmp/isolated-game'}}),'/home/one/.netstorm'); // 두 대상 OS가 같은 사용자 범위를 유지한다.
});

test('검사 전용 공통 IPC 경로는 명시 재정의로 격리하고 잘못된 환경은 거부한다',()=>{
    assert.equal(rootPresenceRoot({platform:'win32',cwd:'C:\\tests',env:{NETSTORM_USER_DATA:'D:\\game',NETSTORM_ROOT_PRESENCE_DATA:'shared'}}),'C:\\tests\\shared');
    assert.equal(rootPresenceRoot({platform:'linux',env:{NETSTORM_ROOT_PRESENCE_DATA:'/tmp/shared'}}),'/tmp/shared');
    for(const value of [null,1,'bad\0path'])assert.throws(()=>rootPresenceRoot({env:{NETSTORM_ROOT_PRESENCE_DATA:value}}),/NETSTORM_ROOT_PRESENCE_DATA/u); // 불리언·객체·NUL을 경로로 바꾸지 않는다.
});
