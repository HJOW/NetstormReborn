// R의20BYTE 주소/80BYTE 지역 문법·5×30BYTE 서식 고리와 명시 LAN 장치를 연결한다. 근거: cpppj/src/root/AddressCodec.cpp·LocalAddressDevice.cpp.
import { configParseLong } from '../../../webpj/www/assets/config.js';
import { readRootField as read, writeRootField as put } from './byte-fields.js';
import { parseRootInetAddress, isRootLanIpv4 } from './inet-address.js';

// 원문의 고정 주소·서식 고리·지역 문자열 바이트 폭이다.
const ADDRESS_BYTES = 20, RING_COUNT = 5, RING_BYTES = 30, PARSE_BYTES = 80;
// 실제 선택된 로컬 장치만 요구하며 생성은 OS/WSA/DNS/소켓을 실행하지 않는다.
function need(device, name) { if (typeof device !== 'function') throw new Error('R 주소의 실제 LAN 장치 미연결:' + name); return device; }
// 호출자의20BYTE 실제 주소를 확인한다. 장기 객체나 OS 핸들을 주소로 가장하지 않는다.
function addressBytes(value) { if (!(value instanceof Uint8Array) || value.length !== ADDRESS_BYTES) throw new RangeError('R 주소의 실제20BYTE 필요'); return value; }
// 현재 BYTE에서 첫 NUL까지 C문자열을 읽는다. UTF-8 지역 버퍼도 문자 수로 늘리지 않는다.
function textAt(bytes, from = 0) { let end = from; while (end < bytes.length && bytes[end]) end++; return String.fromCharCode(...bytes.subarray(from, end)); }
// 원문의 strchr 시작/첫 NUL과80BYTE 물리 경계다.
function find(bytes, from, needle) {
    if (from >= bytes.length) throw new RangeError('R 주소 strchr의 실제80BYTE 지역 범위');
    // 첫 NUL 전에만 해당 BYTE를 찾는다.
    for (let index = from; index < bytes.length; index++) { if (bytes[index] === needle) return index; if (!bytes[index]) return null; }
    throw new RangeError('R 주소 문자열의 실제 NUL 없음');
}
// 잘못된 nibble의 -1도 최종 BYTE 절삭에 그대로 사용한다.
function hex(value) { return value >= 48 && value <= 57 ? value - 48 : value >= 65 && value <= 70 ? value - 55 : value >= 97 && value <= 102 ? value - 87 : -1; }
// 현재 family에 따라 network endian 포트의 실제 두BYTE만 쓴다.
function port(address, value) { const offset = read(address, 0, 2) === 6 ? 12 : 2; put(address, offset, value >>> 8, 1); put(address, offset + 1, value, 1); }

// source string_view처럼 다음 같은 고리 칸 사용에 따라 내용이 변하는 빌린 문자열이다.
class RootAddressView {
    // 빌린 실제 칸과 반환 당시 길이다. 고리 전체를 복제하지 않는다.
    #buffer; #length;
    // formatter가 기록한 칸만 보관한다.
    constructor(buffer, length) { this.#buffer = buffer; this.#length = length; }
    // 반환 당시 폭의 현재 바이트를 읽는다. 짧은 문자열로 덮인 뒤의 NUL/잔여도 원문 뷰처럼 남는다.
    get text() { return String.fromCharCode(...this.#buffer.subarray(0, this.#length)); }
    // 즉시 소유 복사가 필요한 caller가 String(view)로 사용한다.
    toString() { return this.text; }
}

// 같은 서식 고리와 실제 로컬/명시 이름 장치의 수명을 소유한다. Host callback은 이 객체보다 오래 살아야 한다.
export class RootAddressCodec {
    // 최초 BSS0의5개 고리·다음 칸0과 명시 로컬 장치다.
    #buffers = Array.from({ length: RING_COUNT }, () => new Uint8Array(RING_BYTES)); #next = 0; #devices;
    // 장치 참조만 보관한다. OS 조회/소켓/이름 해석을 시작하지 않는다.
    constructor(devices = {}) { this.#devices = devices; }
    // 원문 프로토콜/주소/포트/flags 순서를5칸 고리에 쓰고 현재 빌린 뷰를 반환한다.
    format(input, withPort, protocol = false, flags = false) {
        const address = addressBytes(input), buffer = this.#buffers[this.#next]; buffer[0] = 0; this.#next = (this.#next + 1) % RING_COUNT;
        const mode = read(address, 16); let text = '';
        if (protocol) text = mode & 0x10 ? 'tcp,' : mode & 0x20 ? 'udp,' : mode & 0x400 ? 'spx,' : mode & 0x200 ? 'ipx,' : mode & 8 ? 'zlocal,' : '';
        if (read(address, 0, 2) === 6) text += read(address, 2).toString(16).toUpperCase() + '.' + Array.from(address.subarray(6, 12), (value) => value.toString(16).toUpperCase().padStart(2, '0')).join('');
        else text += read(address, 4) ? Array.from(address.subarray(4, 8)).join('.') : '*';
        if (withPort) { const offset = read(address, 0, 2) === 6 ? 12 : 2; text += ':' + ((address[offset] << 8) | address[offset + 1]); }
        if (flags && mode) text += ',' + ((mode & 4) ? 'c' : '') + ((mode & 2) ? 's' : '') + ((mode & 0x100) ? 'n' : '') + ((mode & 1) ? 'b' : '') + ((mode & 0x800) ? 'r' : '');
        if (text.length + 1 > RING_BYTES) throw new RangeError('R 주소 서식의 실제30BYTE 고리 범위');
        buffer.set(new TextEncoder().encode(text)); buffer[text.length] = 0; return new RootAddressView(buffer, text.length);
    }
    // 79BYTE 복사/원문 포인터 시작 위치·프로토콜/flags·family/숫자/선택 로컬 이름 순서를 보존한다.
    parse(input, selectedPort = 0) {
        if (input === null || input === undefined) throw new RangeError('R 주소 strncpy의 원문 NULL 읽기 거부');
        selectedPort |= 0; // 실제 인자의 signed DWORD 절삭 뒤에만0/기존 포트 관문을 적용한다.
        const bytes = new Uint8Array(PARSE_BYTES), source = new TextEncoder().encode(String(input).split('\0', 1)[0]); bytes.set(source.subarray(0, PARSE_BYTES - 1));
        const result = new Uint8Array(ADDRESS_BYTES); let host = 0, extra = '';
        let comma = find(bytes, 0, 44); if (comma !== null) { bytes[comma] = 0; host = comma + 1; }
        comma = find(bytes, host + 1, 44); if (comma !== null) { bytes[comma] = 0; extra = textAt(bytes, comma + 1); }
        const protocol = textAt(bytes); let mode = protocol === 'tcp' ? 0x10 : protocol === 'udp' ? 0x20 : protocol === 'spx' ? 0x400 : protocol === 'ipx' ? 0x200 : protocol === 'zlocal' ? 8 : 0;
        if (extra.includes('c')) mode |= 4; if (extra.includes('s')) mode |= 0x82; if (extra.includes('n')) mode |= 0x100; if (extra.includes('b')) mode |= 1; if (extra.includes('r')) mode |= 0x800; put(result, 16, mode);
        let parsedPort = 0; const colon = find(bytes, host, 58); if (colon !== null) { bytes[colon] = 0; parsedPort = configParseLong(textAt(bytes, colon + 1)); } if (!selectedPort) selectedPort = parsedPort;
        if (mode & 0x30) put(result, 0, 2, 2); else if (mode & 0x600) put(result, 0, 6, 2); else if (textAt(bytes) === 'zlocal') put(result, 0, 20, 2);
        if (bytes[host] === 42) { if (!read(result, 0, 2)) { put(result, 0, 20, 2); put(result, 16, mode | 8); } port(result, selectedPort); return result; }
        const address = textAt(bytes, host);
        if (address.split('.').length === 2) {
            put(result, 0, 6, 2); const dot = find(bytes, host, 46), node = dot + 1; // 원문의 strtol 시작은 '.' 자체라 network DWORD는0이다.
            if (node + 12 > bytes.length) throw new RangeError('R IPX node의 실제80BYTE 지역 범위');
            // node 여섯BYTE는 잘못된 -1 nibble도 모듈러 절삭해 쓴다.
            for (let index = 0; index < 6; index++) result[6 + index] = hex(bytes[node + index * 2]) * 16 + hex(bytes[node + index * 2 + 1]);
        } else {
            let ip = parseRootInetAddress(address);
            if (ip === 0xffffffff) {
                const resolved = address ? need(this.#devices.resolveLocalName, 'resolveLocalName')(address) : null; // 빈 이름은 원문 OS wrapper도 조회 전에 거부한다.
                if (resolved !== null && resolved !== undefined && (!(resolved instanceof Uint8Array) || resolved.length !== 4)) throw new TypeError('R 이름 조회의 실제 동기 IPv4 네BYTE 필요');
                ip = resolved && isRootLanIpv4(resolved) ? read(resolved, 0) : 0;
            }
            put(result, 0, 2, 2); put(result, 4, ip);
        }
        port(result, selectedPort); return result;
    }
    // 실제 Up 어댑터의 첫 LAN IPv4만 선택한다. 실패는 family WORD만0이며 이전 tail/flags를 보존한다.
    local(input) {
        const address = addressBytes(input), adapters = need(this.#devices.adapters, 'adapters')();
        // 실제 호스트 반환 순서를 바꾸거나 임의 loopback을 추가하지 않는다.
        for (const adapter of adapters) {
            if (!adapter.up) continue;
            // 현재 어댑터의 유효 IPv4/로컬 범위만 같은 순서로 선택한다.
            for (const entry of adapter.addresses) if (entry.family === 4 && isRootLanIpv4(entry.bytes) && entry.bytes.some((value) => value !== 0)) { address.fill(0); put(address, 0, 2, 2); address.set(entry.bytes, 4); return true; }
        }
        put(address, 0, 0, 2); return false;
    }
    // 각 실제 caller에 같은 장기 고리를 연결하고 반환 전에만 문자열을 소유 복사한다.
    bind(login, challenge) {
        login.localAddress = () => { const address = new Uint8Array(ADDRESS_BYTES); this.local(address); return address; };
        challenge.localAddress = (address) => { this.local(address); }; challenge.addressText = (address, withPort) => String(this.format(address, withPort)); challenge.parseAddress = (text) => this.parse(text);
    }
}
