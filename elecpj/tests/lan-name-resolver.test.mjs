// 실제 CPP gethostbyname 관측과 Node OS 첫 IPv4 조회를 같은 로컬/정적 숫자 입력으로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {createRequire} from 'node:module';
// 실제 main 장치이며 DNS 결과/Native 성공을 검사에서 주입하지 않는다.
const{resolveLanIpv4Name}=createRequire(import.meta.url)('../main/lan-name-resolver.js');
// 원문79BYTE와 NUL 관문·각 LAN 범위를 다루는 동일 입력이다.
const names=['','a'.repeat(80),'local\0host','가'.repeat(27),'localhost','127.0.0.1','10.1.2.3','8.8.8.8','0.0.0.0','169.254.4.9','172.15.0.1','172.16.0.1','192.168.2.3','255.255.255.255','127.0.0.2'];
test('CPP OS15관측의 이름 BYTE/NUL 관문·첫 IPv4·LAN 범위·오류가 같다',async()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/lan-name-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/lan-name-cpp-20261204.tsv.json',import.meta.url),'utf8')),rows=bytes.toString('utf8').trimEnd().split(/\r?\n/u).map((line)=>line.split('\t'));assert.equal(rows.length,15);assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);
    for(let index=0;index<names.length;index++){const value=await resolveLanIpv4Name(names[index]);assert.deepEqual(['name',String(index),value.address?Buffer.from(value.address).toString('hex'):'-',String(value.error)],rows[index],'실제 OS '+index);} // localhost와 숫자 입력만 조회하며 원격 서버에 접속하지 않는다.
});
