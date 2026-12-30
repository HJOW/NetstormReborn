// 원본 인트로 영상(Smacker SMK2/SMK4 파일)을 렌더러에서 직접 푸는 해독기다(elecpj 전용). 파일·DOM·Node API를 쓰지 않는다.
// 사용: const movie = new SmackerDecoder(bytes); movie.info → { width, height, frameCount, frameSeconds, audio:[…7] }
//       while (movie.next()) { movie.frame; movie.pixels(색 번호, 가로×세로 BYTE); movie.palette(RGB 768BYTE); }
//       const pcm = movie.decodeAudio(0)  // 트랙 전체 PCM 바이트. 영상 해독 위치와 무관하게 언제든 부를 수 있다.
// 공개된 Smacker 형식 설명(헤더·허프만 나무·4×4 블록·DPCM)을 바탕으로 새로 작성했다. cpppj가 쓰는 libsmacker 소스는 옮기지 않았다.
// 결과는 cpppj 해독기(netstorm_smacker_dump)의 1,890프레임 색 번호·팔레트·PCM 해시와 tests/smacker-decoder.test.mjs가 대조한다.
// (2026-12-26 E3035: 사용자 요청 "elecpj 에 인트로 영상 넣어줘"로 추가. 원본 SMK를 변환하지 않고 그대로 쓰기 위해서다)

// 파일 머리의 고정 길이다. 이 뒤에 프레임 크기표가 온다.
const HEADER_BYTES = 104;
// 머리의 flags 비트0이다. 되감기용 프레임 한 장이 더 들어 있음을 뜻한다.
const FLAG_RING_FRAME = 1;
// 소리 트랙 자리의 수다.
const TRACK_COUNT = 7;
// 트랙 규격 DWORD의 비트다: 압축, 존재, 16비트, 스테레오.
const AUDIO_PACKED = 0x80000000, AUDIO_PRESENT = 0x40000000, AUDIO_16BIT = 0x20000000, AUDIO_STEREO = 0x10000000;
// 허용하는 영상 한 변과 프레임 수의 상한이다. 손상된 머리로 큰 메모리를 잡지 않게 한다.
const MAX_SIDE = 4096, MAX_FRAMES = 200_000;
// 나무 노드의 잎 표시다. 이보다 작은 값은 오른쪽 가지의 노드 번호다.
const LEAF = 0x40000000;
// 큰 나무의 잎이 최근 값 칸을 가리킬 때의 표시다. 아래 2비트가 칸 번호다.
const RECENT = 0x20000000;

// 블록 종류 값의 6비트 번호가 뜻하는 연속 블록 수다. 0~58은 1~59이고 나머지 다섯은 128~2048이다.
const RUN_LENGTHS = Uint16Array.from({ length: 64 }, (_, index) => index < 59 ? index + 1 : 128 << (index - 59));
// 6비트 색 성분을 8비트로 넓힌 표다(위 두 비트를 아래에 채운다).
const SIX_TO_EIGHT = Uint8Array.from({ length: 64 }, (_, value) => (value << 2) | (value >> 4));

// 낮은 비트부터 읽는 비트 흐름이다. 끝을 넘겨 읽으면 오류를 던진다.
class BitReader {
    // 읽을 바이트 범위 [start, end)를 빌린다.
    constructor(bytes, start, end) { this.bytes = bytes; this.position = start * 8; this.limit = end * 8; }
    // 비트 하나를 읽는다.
    bit() {
        const position = this.position;
        if (position >= this.limit) throw new RangeError('Smacker 비트 자료가 끝났습니다.');
        this.position = position + 1;
        return (this.bytes[position >> 3] >> (position & 7)) & 1;
    }
    // 비트 count개(최대 16)를 낮은 자리부터 읽는다.
    bits(count) {
        let value = 0;
        // 자리마다 한 비트씩 채운다.
        for (let index = 0; index < count; index += 1) value |= this.bit() << index;
        return value;
    }
}

// 8비트 값을 내는 작은 허프만 나무다. 노드는 왼쪽 가지가 바로 다음 칸, 오른쪽 가지 번호가 값인 배열이다.
class SmallTree {
    // 비트 흐름에서 8비트 허프만 나무를 읽어 만든다.
    constructor(reader) {
        this.nodes = [];
        if (reader.bit()) { this.#build(reader, 0); if (reader.bit()) throw new Error('Smacker 작은 나무의 끝 표시가 다릅니다.'); }
        else this.nodes.push(LEAF); // 나무가 없으면 항상 0이다.
    }
    // 가지를 앞순서로 만든다. 256개 값의 나무이므로 깊이는 255를 넘을 수 없다.
    #build(reader, depth) {
        if (depth > 255) throw new Error('Smacker 작은 나무가 너무 깊습니다.');
        if (!reader.bit()) { this.nodes.push(LEAF | reader.bits(8)); return; }
        const node = this.nodes.push(0) - 1;
        this.#build(reader, depth + 1);
        this.nodes[node] = this.nodes.length;
        this.#build(reader, depth + 1);
    }
    // 비트를 따라 내려가 잎의 값을 돌려준다.
    read(reader) {
        let node = 0, value = this.nodes[0];
        // 잎에 닿을 때까지 0이면 다음 칸, 1이면 적힌 칸으로 간다.
        while (value < LEAF) { node = reader.bit() ? value : node + 1; value = this.nodes[node]; }
        return value & 0xff;
    }
}

// 16비트 값을 내는 큰 허프만 나무다. 최근 값 세 칸을 기억하는 특수 잎이 있으며 프레임마다 resetRecent()로 비운다.
class BigTree {
    // 하위 나무 둘과 탈출 값으로 16비트 허프만 나무를 만든다.
    constructor(reader) {
        this.recent = new Uint16Array(3); // 가장 최근에 나온 서로 다른 값 세 개다.
        if (!reader.bit()) { this.nodes = Int32Array.of(LEAF); return; }
        const low = new SmallTree(reader), high = new SmallTree(reader);
        const escapes = [reader.bits(16), reader.bits(16), reader.bits(16)]; // 최근 값 칸을 뜻하는 잎 값 세 개다.
        const nodes = [], pending = [-1]; // pending은 아직 오른쪽 가지를 붙이지 않은 부모다. 영상 나무는 깊을 수 있어 재귀하지 않는다.
        // 앞순서로 노드를 읽는다. 잎이 나올 때마다 마지막 부모의 오른쪽 가지로 옮겨 간다.
        while (pending.length) {
            if (reader.bit()) { pending.push(nodes.push(0) - 1); continue; }
            const value = low.read(reader) | (high.read(reader) << 8), slot = escapes.indexOf(value);
            nodes.push(slot >= 0 ? LEAF | RECENT | slot : LEAF | value);
            const parent = pending.pop();
            if (parent >= 0) nodes[parent] = nodes.length;
        }
        if (reader.bit()) throw new Error('Smacker 큰 나무의 끝 표시가 다릅니다.');
        this.nodes = Int32Array.from(nodes);
    }
    // 프레임 시작 때 최근 값을 모두 0으로 돌린다.
    resetRecent() { this.recent.fill(0); }
    // 값 하나를 읽고 최근 값 순서를 갱신한다.
    read(reader) {
        const nodes = this.nodes, recent = this.recent;
        let node = 0, value = nodes[0];
        // 잎에 닿을 때까지 내려간다.
        while (value < LEAF) { node = reader.bit() ? value : node + 1; value = nodes[node]; }
        const result = value & RECENT ? recent[value & 3] : value & 0xffff;
        if (result !== recent[0]) { recent[2] = recent[1]; recent[1] = recent[0]; recent[0] = result; }
        return result;
    }
}

// Smacker 파일 하나의 해독 상태다. 입력 바이트를 빌려 읽기만 한다.
export class SmackerDecoder {
    // 입력, 프레임별 위치·크기·종류, 큰 나무 네 개(단색 모양·단색 색·전체 색·블록 종류)와 SMK4 여부다.
    #bytes; #offsets; #sizes; #types; #maps; #colors; #full; #blocks; #version4;
    // 현재 화면의 색 번호와 RGB 팔레트다. next()가 같은 배열을 갱신하므로 보관하려면 복사한다.
    pixels; palette = new Uint8Array(768);
    // 마지막으로 푼 프레임 번호다. 아직 없으면 -1이다.
    frame = -1;
    // 영상 정보다. audio는 { exists, packed, channels, bits, rate } 일곱 칸이다.
    info;

    // 머리·크기표·나무를 읽는다. 형식이 다르거나 잘린 파일이면 오류를 던진다.
    constructor(bytes) {
        if (!(bytes instanceof Uint8Array) || bytes.length < HEADER_BYTES) throw new TypeError('Smacker 파일 바이트가 필요합니다.');
        const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength), signature = String.fromCharCode(...bytes.subarray(0, 4));
        if (signature !== 'SMK2' && signature !== 'SMK4') throw new Error('Smacker 서명이 아닙니다.');
        const width = view.getUint32(4, true), height = view.getUint32(8, true), frameCount = view.getUint32(12, true), rate = view.getInt32(16, true);
        if (!width || !height || width > MAX_SIDE || height > MAX_SIDE || (width | height) & 3 || !frameCount || frameCount > MAX_FRAMES) throw new RangeError('Smacker 영상 크기가 올바르지 않습니다.');
        const stored = frameCount + (view.getUint32(20, true) & FLAG_RING_FRAME), treeBytes = view.getUint32(52, true), audio = [];
        // 일곱 트랙의 규격을 읽는다. 아래 24비트가 초당 표본 수다.
        for (let track = 0; track < TRACK_COUNT; track += 1) {
            const format = view.getUint32(72 + track * 4, true), exists = Boolean(format & AUDIO_PRESENT);
            audio.push(Object.freeze({ exists, packed: Boolean(format & AUDIO_PACKED), channels: exists ? format & AUDIO_STEREO ? 2 : 1 : 0, bits: exists ? format & AUDIO_16BIT ? 16 : 8 : 0, rate: exists ? format & 0xffffff : 0 }));
        }
        // 간격은 양수면 밀리초, 음수면 10마이크로초 단위, 0이면 초당 10장이다.
        const microseconds = rate > 0 ? rate * 1000 : rate < 0 ? -rate * 10 : 100_000;
        this.info = Object.freeze({ width, height, frameCount, microsecondsPerFrame: microseconds, frameSeconds: microseconds / 1e6, audio: Object.freeze(audio) });
        const treeStart = HEADER_BYTES + stored * 5; let position = treeStart + treeBytes;
        if (position > bytes.length) throw new RangeError('Smacker 머리 자료가 잘렸습니다.');
        this.#bytes = bytes; this.#version4 = signature === 'SMK4'; this.pixels = new Uint8Array(width * height);
        this.#offsets = new Float64Array(stored); this.#sizes = new Uint32Array(stored); this.#types = bytes.subarray(HEADER_BYTES + stored * 4, treeStart);
        // 프레임마다 시작 위치를 누적한다. 크기의 아래 두 비트는 표시용이므로 뺀다.
        for (let index = 0; index < stored; index += 1) { const size = (view.getUint32(HEADER_BYTES + index * 4, true) & ~3) >>> 0; this.#offsets[index] = position; this.#sizes[index] = size; position += size; }
        if (position > bytes.length) throw new RangeError('Smacker 프레임 자료가 잘렸습니다.');
        const reader = new BitReader(bytes, treeStart, treeStart + treeBytes);
        this.#maps = new BigTree(reader); this.#colors = new BigTree(reader); this.#full = new BigTree(reader); this.#blocks = new BigTree(reader);
    }

    // 다음 프레임의 팔레트와 화면을 푼다. 마지막 뒤에는 false다. 되감기용 프레임은 풀지 않는다.
    next() {
        const index = this.frame + 1;
        if (index >= this.info.frameCount) return false;
        const end = this.#offsets[index] + this.#sizes[index], types = this.#types[index]; let position = this.#offsets[index];
        if (types & 1) { const length = this.#bytes[position] * 4; this.#readPalette(position + 1, this.#checked(position, length, end)); position += length; }
        // 소리 조각은 앞에 적힌 길이만큼 건너뛴다. 소리는 decodeAudio가 따로 푼다.
        for (let track = 0; track < TRACK_COUNT; track += 1) if (types & (2 << track)) position = this.#checked(position, this.#uint32(position, end), end);
        if (position < end) this.#readVideo(new BitReader(this.#bytes, position, end));
        this.frame = index; return true;
    }

    // 한 트랙의 PCM 전체를 이어 돌려준다(8비트는 부호 없음, 16비트는 리틀엔디언). 트랙이 없으면 빈 배열이다.
    decodeAudio(track) {
        const format = this.info.audio[track];
        if (!format) throw new RangeError('Smacker 소리 트랙 번호가 아닙니다.');
        const chunks = []; let total = 0;
        // 프레임 순서대로 이 트랙의 조각만 푼다.
        for (let index = 0; format.exists && index < this.info.frameCount; index += 1) {
            const types = this.#types[index], end = this.#offsets[index] + this.#sizes[index]; let position = this.#offsets[index];
            if (!(types & (2 << track))) continue;
            if (types & 1) position = this.#checked(position, this.#bytes[position] * 4, end);
            // 앞선 트랙의 조각은 건너뛴다.
            for (let other = 0; other < track; other += 1) if (types & (2 << other)) position = this.#checked(position, this.#uint32(position, end), end);
            const chunkEnd = this.#checked(position, this.#uint32(position, end), end);
            const pcm = format.packed ? this.#unpackAudio(position + 4, chunkEnd) : this.#bytes.slice(position + 4, chunkEnd);
            chunks.push(pcm); total += pcm.length;
        }
        const joined = new Uint8Array(total); let offset = 0;
        // 조각을 한 배열로 잇는다.
        for (const chunk of chunks) { joined.set(chunk, offset); offset += chunk.length; }
        return joined;
    }

    // 프레임 안의 32비트 길이를 읽는다.
    #uint32(position, end) {
        if (position + 4 > end) throw new RangeError('Smacker 프레임이 잘렸습니다.');
        const bytes = this.#bytes; return (bytes[position] | (bytes[position + 1] << 8) | (bytes[position + 2] << 16) | (bytes[position + 3] << 24)) >>> 0;
    }
    // position에서 length만큼 나아간 자리를 돌려준다. 길이가 없거나 프레임을 넘으면 오류다.
    #checked(position, length, end) {
        if (!length || position + length > end) throw new RangeError('Smacker 프레임 조각 길이가 올바르지 않습니다.');
        return position + length;
    }

    // 이전 팔레트를 바탕으로 건너뛰기·이전 색 복사·새 색 세 명령을 적용한다.
    #readPalette(position, end) {
        const bytes = this.#bytes, previous = this.palette.slice(); let color = 0;
        // 256색이 찰 때까지 명령을 읽는다. 조각이 먼저 끝나면 나머지 색은 그대로 둔다.
        while (color < 256 && position < end) {
            const command = bytes[position++];
            if (command & 0x80) color += (command & 0x7f) + 1;
            else if (command & 0x40) {
                const count = (command & 0x3f) + 1, source = bytes[position++];
                if (position > end || color + count > 256 || source + count > 256) throw new RangeError('Smacker 팔레트 복사 범위가 올바르지 않습니다.');
                this.palette.set(previous.subarray(source * 3, (source + count) * 3), color * 3); color += count;
            } else {
                if (position + 2 > end) throw new RangeError('Smacker 팔레트가 잘렸습니다.');
                this.palette[color * 3] = SIX_TO_EIGHT[command]; this.palette[color * 3 + 1] = SIX_TO_EIGHT[bytes[position++] & 0x3f]; this.palette[color * 3 + 2] = SIX_TO_EIGHT[bytes[position++] & 0x3f]; color += 1;
            }
        }
    }

    // 4×4 블록을 왼쪽 위부터 차례로 채운다. 한 종류 값이 연속 블록 수를 함께 정한다.
    #readVideo(reader) {
        const { width, height } = this.info, pixels = this.pixels, columns = width >> 2, count = columns * (height >> 2);
        // 네 나무의 최근 값은 프레임마다 새로 시작한다.
        for (const tree of [this.#maps, this.#colors, this.#full, this.#blocks]) tree.resetRecent();
        let block = 0;
        // 모든 블록이 정해질 때까지 종류를 읽는다.
        while (block < count) {
            const type = this.#blocks.read(reader), kind = type & 3, end = Math.min(count, block + RUN_LENGTHS[(type >> 2) & 0x3f]);
            if (kind === 2) { block = end; continue; } // 앞 프레임의 그림을 그대로 둔다.
            // SMK4의 전체 색 블록만 두 배·반 배 방식을 고른다.
            const mode = kind === 1 && this.#version4 ? reader.bit() ? 1 : reader.bit() ? 2 : 0 : 0;
            // 같은 종류의 블록을 차례로 그린다.
            for (; block < end; block += 1) {
                const origin = Math.trunc(block / columns) * 4 * width + (block % columns) * 4;
                if (kind === 0) this.#monoBlock(reader, pixels, origin, width);
                else if (kind === 1) this.#fullBlock(reader, pixels, origin, width, mode);
                else for (let row = 0; row < 4; row += 1) pixels.fill(type >> 8, origin + row * width, origin + row * width + 4); // 한 색으로 채운다.
            }
        }
    }

    // 두 색과 16비트 모양으로 블록 하나를 그린다. 1인 비트가 위 바이트 색이다.
    #monoBlock(reader, pixels, origin, width) {
        const colors = this.#colors.read(reader), map = this.#maps.read(reader), high = colors >> 8, low = colors & 0xff;
        // 16칸을 줄 순서로 채운다.
        for (let index = 0; index < 16; index += 1) pixels[origin + (index >> 2) * width + (index & 3)] = (map >> index) & 1 ? high : low;
    }

    // 색 값을 직접 읽어 블록 하나를 그린다. mode 0은 칸마다, 1은 2×2칸씩, 2는 두 줄씩 같은 색이다.
    #fullBlock(reader, pixels, origin, width, mode) {
        if (mode === 1) {
            // 위·아래 두 줄 묶음마다 값 하나로 왼쪽·오른쪽 2×2칸을 채운다.
            for (let half = 0; half < 2; half += 1) {
                const value = this.#full.read(reader);
                // 같은 두 줄에 같은 색을 쓴다.
                for (let row = half * 2; row < half * 2 + 2; row += 1) { const at = origin + row * width; pixels[at] = pixels[at + 1] = value & 0xff; pixels[at + 2] = pixels[at + 3] = value >> 8; }
            }
            return;
        }
        // 한 줄(mode 0) 또는 두 줄(mode 2)마다 오른쪽 두 칸, 왼쪽 두 칸 순서로 읽는다.
        for (let row = 0; row < 4; row += mode === 2 ? 2 : 1) {
            const right = this.#full.read(reader), left = this.#full.read(reader);
            // mode 2는 다음 줄에도 같은 색을 쓴다.
            for (let copy = 0; copy < (mode === 2 ? 2 : 1); copy += 1) { const at = origin + (row + copy) * width; pixels[at] = left & 0xff; pixels[at + 1] = left >> 8; pixels[at + 2] = right & 0xff; pixels[at + 3] = right >> 8; }
        }
    }

    // 압축 소리 조각 하나를 푼다. 첫 표본은 그대로, 이후는 앞 표본과의 차이를 나무로 읽는다.
    #unpackAudio(start, end) {
        const length = this.#uint32(start, end), reader = new BitReader(this.#bytes, start + 4, end);
        if (length > 64 * 1024 * 1024) throw new RangeError('Smacker 소리 조각이 너무 큽니다.');
        const output = new Uint8Array(length);
        if (!reader.bit()) return output.subarray(0, 0); // 자료 없음 표시다.
        const stereo = reader.bit(), wide = reader.bit(), channels = stereo + 1, trees = [];
        // 채널마다 8비트는 나무 하나, 16비트는 아래·위 바이트 나무 두 개다.
        for (let index = 0; index < channels << wide; index += 1) trees.push(new SmallTree(reader));
        const levels = new Int32Array(2); // 왼쪽·오른쪽의 현재 표본 값이다.
        // 처음 값은 오른쪽부터 적혀 있고 16비트는 위 바이트가 먼저다.
        for (let channel = stereo; channel >= 0; channel -= 1) levels[channel] = wide ? (reader.bits(8) << 8) | reader.bits(8) : reader.bits(8);
        const samples = length >> wide;
        // 왼쪽·오른쪽을 번갈아 쓴다. 채널의 첫 표본은 처음 값 그대로다.
        for (let index = 0; index < samples; index += 1) {
            const channel = index & stereo;
            if (index >= channels) levels[channel] += wide ? trees[channel * 2].read(reader) | (trees[channel * 2 + 1].read(reader) << 8) : trees[channel].read(reader);
            if (wide) { output[index * 2] = levels[channel]; output[index * 2 + 1] = levels[channel] >> 8; }
            else output[index] = levels[channel];
        }
        return output;
    }
}
