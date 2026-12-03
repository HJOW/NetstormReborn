// 실제 R 로그 버퍼/진단 guard를 명시 OS/출력 장치 계약으로 검사한다. 파일/경고 창의 실제 제품 연결은 최종 owner 후속이다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { RootProcessTrace } from '../src/root/process-trace.js';
import { createRootOptions } from '../src/root/configuration.js';
import { createRootConnectionState } from '../src/root/connection-state.js';

// 외부 장치는 받은 바이트를 복사해 원문 호출 순서와 UTF-8 문자열을 관측한다.
function scene() {
    const options = createRootOptions(), connections = createRootConnectionState(), events = [], decode = (input) => new TextDecoder().decode(input), devices = { output: (bytes) => events.push(['out',decode(bytes)]), stderr: (bytes) => events.push(['err',decode(bytes)]),
        timestamp: () => { events.push(['time']); return 'Mon Nov  7 13:44:00 2026'; }, flush: () => events.push(['flush']), report: (bytes) => events.push(['report',decode(bytes)]), stack: () => { events.push(['stack']); return 'actual JS stack'; }, warning: (message) => events.push(['warning',message]) };
    const trace = new RootProcessTrace(connections, options, devices); return { options, connections, devices, trace, events };
}

test('서버 로그는 생성/억제/미개방 flush에서 IO 없이 현재 모드·색상·들여쓰기·개행과 stderr 복제를 적용한다', () => {
    const s = scene(), log = s.trace.logDevice(); s.trace.flush(); log(-1,'skip'); log(30,'skip'); assert.deepEqual(s.events, []);
    s.connections.modeFlags = 7; s.trace.indentation = 2; s.options.traceToStdErr = 1; s.options.flushAfterTrace = 1; log(29,'~r~3본문\r\n\n\0tail');
    assert.deepEqual(s.events, [['out','diag root chal '],['time'],['out','Mon Nov  7 13:44:00: '],['err','~r~3  본문\n'],['out','~r~3  본문\n'],['flush']]);
    s.events.length = 0; s.trace.indentation = -2; s.options.traceToStdErr = 0; s.options.flushAfterTrace = 0; s.trace.log(0,''); assert.equal(s.events.at(-1)[1], ''); s.trace.flush(); assert.deepEqual(s.events.at(-1), ['flush']);
});

test('서버 로그의 선두 색상/UTF-8 1024BYTE 물리 오류는 출력/시각 앞에서 거부한다', () => {
    const s = scene(); assert.throws(() => s.trace.log(0,'~'), /불완전한/u); assert.throws(() => s.trace.log(0,'가'.repeat(342)), /1024BYTE/u); assert.deepEqual(s.events, []);
    s.trace.indentation = 1; assert.throws(() => s.trace.log(0,'x'.repeat(1023)), /1024BYTE/u); assert.deepEqual(s.events, []); s.trace.indentation = 0; s.trace.log(0,'x'.repeat(1023)); assert.equal(s.events.at(-1)[1].length, 1023);
});

test('서버 출력 실패/재진입 뒤 현재 공유 버퍼 재조회와 이전 전송 바이트 소유를 보존한다', () => {
    const s = scene(), retained = []; let nested = false;
    s.devices.output = (bytes) => { retained.push(bytes); if (!nested) { nested = true; s.trace.log(0,'new longer body'); } }; s.trace.log(0,'old');
    assert.equal(new TextDecoder().decode(retained.at(-1)), 'new longer body'); const before = retained.at(-1).slice(); s.trace.log(0,'other'); assert.deepEqual(retained[retained.length - 4], before);
    const second = scene(); second.devices.timestamp = () => { throw new Error('OS time failure'); }; assert.throws(() => second.trace.log(0,'body'), /OS time failure/u); assert.deepEqual(second.events, [['out','   ']]); second.trace.flush(); assert.deepEqual(second.events.at(-1), ['flush']);
});

test('서버 진단은 stderr→사용자 HTML→기존 출력 flush→실제 스택→동기 경고와11.01·signed 줄을 보존한다', () => {
    const s = scene(); s.trace.log(0,'start'); s.events.length = 0; s.trace.extraInformation = '추가\0tail'; s.trace.assertionDevice()('x<y\0tail','source.cpp\0tail',0xffffffff);
    assert.deepEqual(s.events.map((event) => event[0]), ['err','report','flush','stack','warning']); assert.equal(s.events[0][1], 'ZAssertion failed (x<y) at source.cpp line -1\n'); assert.match(s.events[1][1], /<h2>Crash Results<\/h2>\nZAssertion failed \(x<y\)/u); const message = s.events.at(-1)[1]; assert.equal(message.title, 'Assertion failed.'); assert.match(message.message, /version 11\.01\./u); assert.match(message.message, /Extra info: 추가\nStack:\r\nactual JS stack/u); assert.equal(s.trace.extraInformation, null);
});

test('서버 진단의 재진입과 실패는 원문 guard/추가정보의 정상 복귀 경계만 바꾼다', () => {
    const s = scene(); s.trace.extraInformation = 'before'; s.devices.stack = () => { s.trace.assertion('nested','nested',1); return 'stack'; }; s.trace.assertion('outer','source',2); assert.equal(s.events.filter((event) => event[0] === 'report').length, 1); assert.match(s.events.at(-1)[1].message, /Extra info: \n/u);
    const second = scene(); second.devices.report = () => { throw new Error('report IO failure'); }; second.trace.extraInformation = 'before'; assert.throws(() => second.trace.assertion('x','source',3), /report IO failure/u); const before = second.events.slice(); second.trace.assertion('later','source',4); assert.deepEqual(second.events, before); assert.equal(second.trace.extraInformation, null);
});

test('서버 진단은 비동기 경고를 정상 닫힘으로 확정하지 않고 원문 throwOnAssert 옵션도 별도 예외로 만들지 않는다', () => {
    const s = scene(); s.options.throwOnAssert = 1; s.trace.assertion('normal','source',1); assert.equal(s.events.filter((event) => event[0] === 'warning').length, 1);
    const second = scene(); second.devices.warning = () => Promise.resolve(0); assert.throws(() => second.trace.assertion('pending','source',2), /동기 복귀/u); second.events.length = 0; second.trace.assertion('later','source',3); assert.deepEqual(second.events, []);
});

// 목록의 유효하지 않은 UTF-8도 C++ raw 문자열과 같은 물리 BYTE로 기록한다.
test('서버 로그는 raw BYTE/첫NUL과 공유 버퍼 복사를 보존한다',()=>{const s=scene(),output=[];s.devices.output=(bytes)=>output.push(bytes);const source=Uint8Array.of(0x7e,0x72,0xff,0x80,13,10,0,65);s.trace.indentation=2;s.trace.log(0,source);assert.deepEqual(output.at(-1),Uint8Array.of(0x7e,0x72,32,32,0xff,0x80,10));source.fill(0);assert.equal(output.at(-1)[4],0xff);});
