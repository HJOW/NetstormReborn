// R의 현재 옵션/들여쓰기/1024BYTE 버퍼·진단 재진입을 같은 실제 출력 장치에 연결한다. 근거: cpppj/src/root/ProcessTrace.cpp/.h.

// 실제 선택된 출력/OS 장치만 요구한다. 생성이나 억제된 로그에서 출력 대상을 열지 않는다.
function need(device, name) { if (typeof device !== 'function') throw new Error('R 프로세스 진단의 실제 장치 미연결:' + name); return device; }
// 원문 C문자열의 첫 NUL까지 raw BYTE를 빌리고 문자열만 UTF-8로 인코딩한다.
function bytes(text) { if(text instanceof Uint8Array){const end=text.indexOf(0);return text.subarray(0,end<0?text.length:end);}return new TextEncoder().encode(String(text).split('\0', 1)[0]); }
// 표현식/추가정보는 첫 NUL 뒤를 보고서나 대화상자에 붙이지 않는다.
function cstring(text) { return String(text).split('\0', 1)[0]; }

// 서버 전용 옵션과 연결 모드를 빌리며 파일/창/OS 시각은 실제 호출 위치에서만 선택한다.
export class RootProcessTrace {
    // 같은 실제 옵션/모드와 stdout/stderr·현지시각/진단 파일/실제 스택/동기 경고 장치다.
    #connections; #options; #devices; #buffer = new Uint8Array(1024); #output = false; #asserting = 0;
    // 원문 signed 들여쓰기와 NULL/소유 추가정보다. 음수 들여쓰기는0칸이다.
    indentation = 0; extraInformation = null;
    // 생성 시 파일/출력/시각/경고를 실행하지 않는다.
    constructor(connections, options, devices = {}) { this.#connections = connections; this.#options = options; this.#devices = devices; }
    // 같은 현재 traceLevel로 거른 뒤 선두 색상코드/공백/개행·현재 모드·OS 시각·선택 stderr/flush를 적용한다.
    log(level, message) {
        const options = this.#options, devices = this.#devices;
        if (level < 0 || level > options.traceLevel) return;
        const source = bytes(message); let codes = 0;
        // 첫 연속 ~두BYTE 코드만 들여쓰기 앞에 둔다. UTF-8 문자열의 문자 수로 물리 폭을 바꾸지 않는다.
        while (codes < source.length && source[codes] === 0x7e) { if (source.length - codes < 2) throw new RangeError('R 로그의 불완전한 선두 색상 코드'); codes += 2; }
        const spaces = this.indentation > 0 ? this.indentation : 0;
        if (source.length >= this.#buffer.length || spaces >= this.#buffer.length - source.length) throw new RangeError('R 로그의 실제1024BYTE 물리 범위');
        this.#buffer.set(source.subarray(0, codes)); this.#buffer.fill(32, codes, codes + spaces); this.#buffer.set(source.subarray(codes), codes + spaces);
        let length = source.length + spaces, newline = false; this.#buffer[length] = 0;
        // 끝 CR/LF를 전부 제거하고 원문 LF 하나만 복구한다.
        while (length && (this.#buffer[length - 1] === 13 || this.#buffer[length - 1] === 10)) { this.#buffer[--length] = 0; newline = true; }
        if (newline) { this.#buffer[length++] = 10; this.#buffer[length] = 0; }
        this.#output = true;
        const mode = this.#connections.modeFlags, prefix = ((mode & 0x11) ? 'diag' : '') + ' ' + ((mode & 2) ? 'root' : '') + ' ' + ((mode & 4) ? 'chal' : '') + ' ';
        need(devices.output, 'output')(bytes(prefix));
        const time = bytes(need(devices.timestamp, 'timestamp')()).subarray(0, 19), timePrefix = new Uint8Array(time.length + 2); timePrefix.set(time); timePrefix.set([58,32], time.length); need(devices.output, 'output')(timePrefix);
        if (this.#output && options.traceToStdErr) need(devices.stderr, 'stderr')(this.#body());
        need(devices.output, 'output')(this.#body()); if (options.flushAfterTrace) need(devices.flush, 'flush')();
    }
    // 각 fprintf 위치에서 현재 공유 버퍼의 NUL까지 다시 읽는다. 비동기 OS writer에 넘긴 바이트는 이후 로그와 별개로 소유한다.
    #body() { const nul = this.#buffer.indexOf(0); return this.#buffer.slice(0, nul < 0 ? this.#buffer.length : nul); }
    // 아직 출력 대상이 선택되지 않았으면 아무것도 열지 않는다.
    flush() { if (this.#output) need(this.#devices.flush, 'flush')(); }
    // 같은 사용자 Diagnostics/assert.html 장치에 원문의 HTML 본문을 UTF-8로 넘긴다. 자동 브라우저 열기는 하지 않는다.
    #report(diagnostic) { need(this.#devices.report, 'report')(bytes('<html>\n<title>Netstorm Crash</title>\n<body>\n<h2>Crash Results</h2>\n' + diagnostic + '</body></html>\n')); }
    // 실제 동기 경고가 정상 복귀한 뒤에만 guard/추가정보를 놓는다. 옵션 throwOnAssert의 별도 예외는 합성하지 않는다.
    assertion(expression, file, line) {
        if (this.#asserting) { this.extraInformation = null; return; }
        this.#asserting = 1;
        const condition = cstring(expression), source = cstring(file), number = String(line | 0), diagnostic = 'ZAssertion failed (' + condition + ') at ' + source + ' line ' + number + '\n';
        need(this.#devices.stderr, 'stderr')(bytes(diagnostic)); this.#report(diagnostic); this.flush(); const stack = need(this.#devices.stack, 'stack')();
        const message = "An assertion has failed:\n'" + condition + "' in file " + source + ', line ' + number + ' version 11.01.\nExtra info: ' + (this.extraInformation === null ? '' : cstring(this.extraInformation)) + '\nStack:\r\n' + stack + '\n진단 보고서는 사용자 Netstorm/Diagnostics/assert.html에 저장됩니다.';
        const result = need(this.#devices.warning, 'warning')({ title: 'Assertion failed.', message });
        if (result && typeof result.then === 'function') throw new Error('R 진단 경고는 실제 동기 복귀 장치가 필요합니다');
        this.#asserting = 0; this.extraInformation = null;
    }
    // 같은 현재 옵션/버퍼를 빌린 callback만 제공하며 아직 출력하지 않는다.
    logDevice() { return (level, message) => this.log(level, message); }
    // 같은 진단 guard와 사용자 파일 장치를 빌린 callback만 제공한다.
    assertionDevice() { return (expression, file, line) => this.assertion(expression, file, line); }
}
