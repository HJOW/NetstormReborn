// 인트로 영상 해독기를 cpppj 해독기의 전체 프레임·소리 해시와 대조한다. 창과 소리 장치는 쓰지 않는다. (2026-12-26 E3035)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { SmackerDecoder } from '../src/platform/smacker-decoder.js';

// cpppj의 netstorm_smacker_dump가 만든 기대값과 두 영상 원본의 위치다.
const expected = JSON.parse(fs.readFileSync(new URL('./fixtures/intro-movie-cpp.json', import.meta.url), 'utf8'));
// 지정한 언어의 인트로 SMK 영상 파일을 읽는다.
const read = language => new Uint8Array(fs.readFileSync(new URL(`../../cpppj/assets/MOVIE/${language}intro2x.smk`, import.meta.url)));
// 바이트 배열의 SHA256 문자열이다.
const sha = bytes => createHash('sha256').update(bytes).digest('hex');

// 영어·독일어 두 영상의 모든 프레임과 PCM을 끝까지 견준다.
for (const language of ['english', 'german']) test(`${language} 인트로의 모든 색 번호·팔레트·PCM이 cpppj 해독 결과와 같다`, () => {
    const movie = new SmackerDecoder(read(language)), want = expected[language], digest = createHash('sha256');
    assert.deepEqual([movie.info.width, movie.info.height, movie.info.frameCount, movie.info.microsecondsPerFrame], [want.width, want.height, want.frameCount, want.microsecondsPerFrame]);
    assert.equal(movie.frame, -1);
    // 프레임마다 cpppj 덤프와 같은 줄을 만들어 하나의 해시로 모은다.
    while (movie.next()) digest.update(`${movie.frame}\t${sha(movie.pixels)}\t${sha(movie.palette)}\n`);
    assert.equal(movie.frame, want.frameCount - 1); assert.equal(movie.next(), false); assert.equal(digest.digest('hex'), want.frames);
    const pcm = movie.decodeAudio(0); assert.equal(pcm.length, want.pcmBytes); assert.equal(sha(pcm), want.pcm); assert.equal(movie.decodeAudio(1).length, 0);
});

test('소리는 영상 해독 위치와 무관하게 먼저 풀 수 있다', () => { const movie = new SmackerDecoder(read('english')); movie.next(); const before = sha(movie.pixels); assert.equal(sha(movie.decodeAudio(0)), expected.english.pcm); assert.equal(movie.frame, 0); assert.equal(sha(movie.pixels), before); });

test('서명·크기·길이가 틀린 파일은 해독을 시작하지 않는다', () => {
    const good = read('english');
    assert.throws(() => new SmackerDecoder(new Uint8Array(10)), /바이트/u); assert.throws(() => new SmackerDecoder('SMK2'), /바이트/u);
    const signature = good.slice(); signature[3] = 0x39; assert.throws(() => new SmackerDecoder(signature), /서명/u);
    const width = good.slice(); width[4] = 3; assert.throws(() => new SmackerDecoder(width), /크기/u);
    assert.throws(() => new SmackerDecoder(good.slice(0, 4000)), /잘렸/u); assert.throws(() => new SmackerDecoder(good.slice(0, good.length - 1)), /잘렸/u);
    assert.throws(() => new SmackerDecoder(good).decodeAudio(7), /트랙/u);
});

// SMK4의 두 배·반 배 전체 색 블록을 직접 만든 비트로 확인한다. 원본 두 영상은 SMK2라 이 가지에 닿지 않는다.
test('SMK4 전체 색 블록은 칸별·2×2칸·두 줄 반복 세 방식을 구별한다', () => {
    const bits = [], put = (value, count) => { for (let index = 0; index < count; index += 1) bits.push((value >> index) & 1); }; // 낮은 비트부터 쌓는다.
    // 값 두 개(0x2211과 0x4433)를 0/1로 고르는 큰 나무다. escape 세 값은 잎에 없는 수로 둔다.
    const byteTree = (first, second) => { put(1, 1); put(1, 1); put(0, 1); put(first, 8); put(0, 1); put(second, 8); put(0, 1); };
    // 두 색 값을 고르는 해독 트리 한 벌의 비트열을 기록한다.
    const pair = () => { put(1, 1); byteTree(0x11, 0x33); byteTree(0x22, 0x44); for (const value of [0xfff1, 0xfff2, 0xfff3]) put(value, 16); put(1, 1); put(0, 1); put(0, 2); put(0, 1); put(3, 2); put(0, 1); };
    // 주어진 16비트 값 하나만 내는 트리의 비트열을 기록한다.
    const constant = value => { put(1, 1); for (const byte of [value & 255, value >> 8]) { put(1, 1); put(0, 1); put(byte, 8); put(0, 1); } for (const escape of [0xfff1, 0xfff2, 0xfff3]) put(escape, 16); put(0, 1); put(0, 2); put(0, 1); };
    const pack = () => { const bytes = new Uint8Array(Math.ceil(bits.length / 8)); bits.forEach((bit, index) => { bytes[index >> 3] |= bit << (index & 7); }); bits.length = 0; return bytes; };
    put(0, 1); put(0, 1); pair(); constant(1); const trees = pack(); // 단색 두 나무는 없음, 전체 색은 두 값, 블록 종류는 항상 전체 색 1개다.
    // 블록 모드와 선택 비트를 적어 4바이트 배수로 채운 프레임 데이터를 만든다.
    const frame = choices => { put(...choices.mode); for (const choice of choices.values) put(choice, 1); const body = pack(), padded = new Uint8Array(Math.max(4, Math.ceil(body.length / 4) * 4)); padded.set(body); return padded; };
    const frames = [frame({ mode: [0b00, 2], values: [0, 1, 1, 0, 0, 0, 1, 1] }), frame({ mode: [1, 1], values: [0, 1] }), frame({ mode: [0b10, 2], values: [0, 1, 1, 0] })];
    const head = new Uint8Array(104 + frames.length * 5), view = new DataView(head.buffer); head.set([0x53, 0x4d, 0x4b, 0x34]); view.setUint32(4, 4, true); view.setUint32(8, 4, true); view.setUint32(12, frames.length, true); view.setInt32(16, -6666, true); view.setUint32(52, trees.length, true);
    frames.forEach((bytes, index) => view.setUint32(104 + index * 4, bytes.length | 1, true)); // 아래 비트는 핵심 프레임 표시이며 크기에서 빠져야 한다.
    const movie = new SmackerDecoder(new Uint8Array([...head, ...trees, ...frames.flatMap(bytes => [...bytes])])), rows = () => [0, 1, 2, 3].map(row => Buffer.from(movie.pixels.subarray(row * 4, row * 4 + 4)).toString('hex'));
    assert.equal(movie.info.microsecondsPerFrame, 66660);
    movie.next(); assert.deepEqual(rows(), ['33441122', '11223344', '11221122', '33443344']);
    movie.next(); assert.deepEqual(rows(), ['11112222', '11112222', '33334444', '33334444']);
    movie.next(); assert.deepEqual(rows(), ['33441122', '33441122', '11223344', '11223344']);
});
