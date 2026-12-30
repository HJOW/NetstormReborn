// 실제 Windows 숫자 파서85관측과 CPP 주소/고리/로컬 장치 계약을 대조한다. DNS/소켓/게임은 실행하지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { RootAddressCodec } from '../src/root/address-codec.js';
import { parseRootInetAddress, isRootLanIpv4 } from '../src/root/inet-address.js';
import { readRootField as read, writeRootField as put } from '../src/root/byte-fields.js';

// 수집기는 Windows Ws2_32.inet_addr만 호출했다. 옛 게임 CPU/전체 CPP 주소 파서 관측으로 세지 않는다.
const fixture = JSON.parse(fs.readFileSync(new URL('./fixtures/root-inet-addr-windows-20261203.json', import.meta.url), 'utf8'));

test('서버 숫자 IPv4는 실제 Windows85입력의 DWORD/network BYTE와 같다', () => {
    assert.equal(fixture.rows.length, 85); assert.equal(fixture.dns, false); assert.equal(fixture.sockets, false);
    // 축약/진수/overflow/공백/첫NUL을 실제 OS 반환과 독립 대조한다.
    for (const row of fixture.rows) { const value = parseRootInetAddress(row.text), bytes = new Uint8Array(4); put(bytes,0,value); assert.equal(value,row.value,JSON.stringify(row.text)); assert.deepEqual([...bytes],row.networkBytes,JSON.stringify(row.text)); }
});

test('서버 주소는20BYTE family/포트/현재 flags와 IPX 단일 dot·wildcard 원문 문법을 보존한다', () => {
    const codec = new RootAddressCodec(), ipv4 = codec.parse('tcp,192.168.0.94:6799,csnbr');
    assert.deepEqual(ipv4,Uint8Array.of(2,0,0x1a,0x8f,192,168,0,94,0,0,0,0,0,0,0,0,0x97,9,0,0)); assert.equal(String(codec.format(ipv4,true,true,true)),'tcp,192.168.0.94:6799,csnbr');
    assert.equal(String(codec.format(codec.parse('1.2.3.4:123',-1),true)),'1.2.3.4:65535');
    assert.equal(String(codec.format(codec.parse('1.2.3.4:123',0x100000000),true)),'1.2.3.4:123');
    const ipx = codec.parse('ipx,1234.001122334455:4660,s'); assert.deepEqual(ipx,Uint8Array.of(6,0,0,0,0,0,0,17,34,51,68,85,18,52,0,0,0x82,2,0,0)); assert.equal(String(codec.format(ipx,true,true,true)),'ipx,0.001122334455:4660,s');
    const short = codec.parse('127.1'); assert.equal(read(short,0,2),6); assert.deepEqual([...short.subarray(6,12)],[15,239,239,239,239,239]);
    assert.equal(String(codec.format(codec.parse('udp,*:123,b'),true,true,true)),'udp,*:123,b'); assert.equal(String(codec.format(codec.parse('*'),true,true,true)),'zlocal,*:0,');
});

test('서버 서식은5칸 빌린 뷰의 폭/잔여와30BYTE 실패 앞의 고리 증가를 보존한다', () => {
    const codec = new RootAddressCodec(), address = codec.parse('1.2.3.4'), star = codec.parse('*'), first = codec.format(address,false); assert.equal(String(first),'1.2.3.4');
    // 네 칸을 거친 뒤 같은 칸을 짧게 덮어도 이전 뷰는 반환 당시 길이를 유지한다.
    for (let index=0;index<4;index++) codec.format(star,false);
    codec.format(star,false); assert.equal(first.text,'*\0'+'2.3.4');
    const second = new RootAddressCodec(), saved = second.format(address,false), overflow = new Uint8Array(20).fill(255); put(overflow,0,6,2);
    // 다음 재사용이 실패해도 원문의 buffer[0]=0/고리 증가가 먼저 남는다.
    for (let index=0;index<4;index++) second.format(star,false);
    assert.throws(()=>second.format(overflow,true,true,true),/30BYTE/u); assert.equal(saved.text,'\0.2.3.4'); second.format(star,false); assert.equal(saved.text,'\0.2.3.4');
});

test('서버 명시 이름은 첫 LAN IPv4만 쓰고 public/실패/broadcast를 IP0으로 처리한다', () => {
    const events=[],codec=new RootAddressCodec({resolveLocalName:(name)=>{events.push(name);return name==='peer'?Uint8Array.of(192,168,0,7):name==='public'?Uint8Array.of(8,8,8,8):null;}});
    assert.equal(String(codec.format(codec.parse('tcp,peer:6789'),true)),'192.168.0.7:6789'); assert.equal(read(codec.parse('tcp,public'),4),0); assert.equal(read(codec.parse('255.255.255.255'),4),0); assert.deepEqual(events,['peer','public','255.255.255.255']);
    assert.equal(read(codec.parse('8.8.8.8'),4),0x08080808); assert.equal(events.length,3); // 숫자 파싱은 연결 허용이 아니며 실제 SocketDevice가 LAN을 제한한다.
    assert.equal(read(new RootAddressCodec().parse(''),0,2),2); assert.equal(read(new RootAddressCodec().parse(''),4),0); // 빈 이름은 실제 OS 조회 앞에서 실패한다.
    assert.throws(()=>new RootAddressCodec().parse('tcp,peer'),/미연결/u); assert.throws(()=>new RootAddressCodec({resolveLocalName:()=>Promise.resolve(null)}).parse('tcp,peer'),/동기 IPv4/u);
});

test('서버 Local/Bind는 실제 반환 순서의 Up LAN만 선택하고 실패는 family만0으로 쓴다', () => {
    const adapters=[{up:false,addresses:[{family:4,bytes:Uint8Array.of(10,0,0,1)}]},{up:true,addresses:[{family:6,bytes:new Uint8Array(16)},{family:4,bytes:Uint8Array.of(8,8,8,8)},{family:4,bytes:Uint8Array.of(169,254,10,11)},{family:4,bytes:Uint8Array.of(192,168,0,7)}]}],codec=new RootAddressCodec({adapters:()=>adapters}),address=new Uint8Array(20).fill(0xa5);
    assert.equal(codec.local(address),true); assert.deepEqual(address,Uint8Array.of(2,0,0,0,169,254,10,11,0,0,0,0,0,0,0,0,0,0,0,0)); const login={},challenge={}; codec.bind(login,challenge); assert.deepEqual(login.localAddress(),address); assert.equal(challenge.localAddress(address),undefined);
    const text=challenge.addressText(address,true); // Bind는 고리 뷰 대신 즉시 소유 문자열을 반환한다.
    // 주소 서식을 여러 번 호출해 앞서 받은 문자열이 덮이지 않는지 확인할 준비를 한다.
    for(let index=0;index<6;index++)codec.format(address,false);
    assert.equal(text,'169.254.10.11:0'); adapters.length=0; address.fill(0xa5); assert.equal(codec.local(address),false); assert.deepEqual(address,Uint8Array.of(0,0,...Array(18).fill(0xa5))); assert.throws(()=>new RootAddressCodec().local(address),/미연결/u);
});

test('서버 지역80BYTE·LAN 범위와 비정렬 BYTE 필드는 실제 폭/인접 바이트를 보존한다', () => {
    const codec=new RootAddressCodec({resolveLocalName:()=>null}); assert.throws(()=>codec.parse(null),/NULL/u); assert.throws(()=>codec.parse('x'.repeat(78)+','),/80BYTE/u); assert.throws(()=>codec.parse('가'.repeat(26)+','),/80BYTE/u); assert.throws(()=>codec.parse('x'.repeat(70)+'.'+'f'.repeat(8)),/IPX node/u);
    const bytes=new Uint8Array(8).fill(0xaa); put(bytes,1,0x12345678); assert.equal(read(bytes,1),0x12345678); assert.equal(bytes[0],0xaa); assert.equal(bytes[5],0xaa); assert.throws(()=>put(bytes,7,1,2),/물리 범위/u); assert.equal(bytes[7],0xaa);
    // 같은 LAN 필터의 바로 안/밖 경계만 대조한다.
    for(const [ip,expected]of [[[127,0,0,1],true],[[10,0,0,1],true],[[172,15,1,1],false],[[172,16,1,1],true],[[172,31,1,1],true],[[172,32,1,1],false],[[192,168,0,1],true],[[192,167,0,1],false],[[169,254,1,1],true],[[169,255,1,1],false],[[0,0,0,0],false],[[255,255,255,255],false]]) assert.equal(isRootLanIpv4(Uint8Array.from(ip)),expected,ip.join('.'));
});
