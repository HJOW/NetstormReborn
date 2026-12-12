// Electron 표시 단계에서 사용할 WebGL2 기반 가장자리 적응 확대·대비 적응 선명화 장치다.
// 사용: createAdaptiveUpscaler(document)가 null이 아니면 render(원본 Canvas, 출력 폭, 출력 높이)로 결과 Canvas를 받고 dispose()로 반납한다.
// 이 방식은 자체 구현한 대체 업스케일이며 AMD FSR 1.0 셰이더와 비트 단위로 같다고 주장하지 않는다.

// 화면 전체를 한 삼각형으로 그리며 정점 버퍼를 별도 할당하지 않는다.
const VERTEX_SHADER = `#version 300 es
precision highp float;
out vec2 uv;
void main() {
    vec2 p = vec2(float((gl_VertexID << 1) & 2), float(gl_VertexID & 2));
    uv = p;
    gl_Position = vec4(p * 2.0 - 1.0, 0.0, 1.0);
}`;

// 네 원본 픽셀의 명암 대각선 차이에 따라 보간 방향을 조정한다.
const EXPAND_SHADER = `#version 300 es
precision highp float;
precision highp int;
uniform sampler2D image;
in vec2 uv;
out vec4 color;
vec3 sampleAt(ivec2 p, ivec2 size) { return texelFetch(image, clamp(p, ivec2(0), size - 1), 0).rgb; }
float luminance(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
void main() {
    ivec2 size = textureSize(image, 0);
    vec2 p = uv * vec2(size) - 0.5;
    ivec2 base = ivec2(floor(p));
    vec2 f = fract(p);
    vec3 a = sampleAt(base, size);
    vec3 b = sampleAt(base + ivec2(1, 0), size);
    vec3 c = sampleAt(base + ivec2(0, 1), size);
    vec3 d = sampleAt(base + ivec2(1, 1), size);
    vec3 linearColor = mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
    float first = abs(luminance(a) - luminance(d));
    float second = abs(luminance(b) - luminance(c));
    float edge = clamp(abs(first - second) / (first + second + 0.0001), 0.0, 1.0);
    vec3 diagonal = first <= second ? mix(a, d, (f.x + f.y) * 0.5) : mix(b, c, (1.0 - f.x + f.y) * 0.5);
    float center = 4.0 * f.x * (1.0 - f.x) * f.y * (1.0 - f.y);
    vec3 lower = min(min(a, b), min(c, d));
    vec3 upper = max(max(a, b), max(c, d));
    color = vec4(clamp(mix(linearColor, diagonal, edge * center * 0.35), lower, upper), 1.0);
}`;

// 출력 화소의 네 이웃과 국소 대비를 사용해 과도한 고리 없이 선명도를 조절한다.
const SHARPEN_SHADER = `#version 300 es
precision highp float;
precision highp int;
uniform sampler2D image;
out vec4 color;
vec3 sampleAt(ivec2 p, ivec2 size) { return texelFetch(image, clamp(p, ivec2(0), size - 1), 0).rgb; }
void main() {
    ivec2 size = textureSize(image, 0);
    ivec2 p = ivec2(gl_FragCoord.xy);
    vec3 center = sampleAt(p, size);
    vec3 n = sampleAt(p + ivec2(0, 1), size);
    vec3 s = sampleAt(p + ivec2(0, -1), size);
    vec3 e = sampleAt(p + ivec2(1, 0), size);
    vec3 w = sampleAt(p + ivec2(-1, 0), size);
    vec3 low = min(center, min(min(n, s), min(e, w)));
    vec3 high = max(center, max(max(n, s), max(e, w)));
    float contrast = max(max(high.r - low.r, high.g - low.g), high.b - low.b);
    float strength = 0.24 * (1.0 - clamp(contrast, 0.0, 1.0));
    vec3 sharpened = center + (center - (n + s + e + w) * 0.25) * strength;
    color = vec4(clamp(sharpened, low, high), 1.0);
}`;

// 셰이더 컴파일 실패를 지원 불가로 숨기지 않고 진단과 함께 전달한다.
function compile(gl, kind, source) {
    const shader = gl.createShader(kind); if (!shader) throw new Error('업스케일 셰이더를 만들 수 없습니다.');
    gl.shaderSource(shader, source); gl.compileShader(shader);
    if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) { const message = gl.getShaderInfoLog(shader) || '컴파일 실패'; gl.deleteShader(shader); throw new Error('업스케일 셰이더: ' + message); }
    return shader;
}

// 두 셰이더를 연결하고 사용이 끝난 셰이더 객체는 프로그램과 별도로 반납한다.
function makeProgram(gl, fragment) {
    let vertex, pixel, program;
    try {
        vertex = compile(gl, gl.VERTEX_SHADER, VERTEX_SHADER); pixel = compile(gl, gl.FRAGMENT_SHADER, fragment); program = gl.createProgram();
        if (!program) throw new Error('업스케일 프로그램을 만들 수 없습니다.');
        gl.attachShader(program, vertex); gl.attachShader(program, pixel); gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error('업스케일 프로그램: ' + (gl.getProgramInfoLog(program) || '연결 실패'));
        return program;
    } catch (error) { if (program) gl.deleteProgram(program); throw error; }
    finally { if (vertex) gl.deleteShader(vertex); if (pixel) gl.deleteShader(pixel); }
}

// 정확한 원본 픽셀을 읽고 테두리 밖은 가장자리 색으로 제한하는 2D 텍스처를 만든다.
function makeTexture(gl) {
    const texture = gl.createTexture(); if (!texture) throw new Error('업스케일 텍스처를 만들 수 없습니다.');
    gl.bindTexture(gl.TEXTURE_2D, texture);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
    return texture;
}

// 입력 Canvas와 두 단계 GPU 자원을 소유하며 Node API나 게임 상태를 읽지 않는다.
export class AdaptiveUpscaler {
    // 출력 Canvas·GL 장치와 각 단계의 프로그램·텍스처·대상 수명이다.
    #canvas; #gl; #expand = null; #sharpen = null; #source = null; #middle = null; #framebuffer = null; #vao = null; #width = 0; #height = 0; #disposed = false;
    // 지원 확인을 마친 동일 Canvas와 WebGL2 컨텍스트를 받는다.
    constructor(canvas, gl) {
        this.#canvas = canvas; this.#gl = gl;
        try {
            this.#expand = makeProgram(gl, EXPAND_SHADER); this.#sharpen = makeProgram(gl, SHARPEN_SHADER);
            this.#source = makeTexture(gl); this.#middle = makeTexture(gl); this.#framebuffer = gl.createFramebuffer(); this.#vao = gl.createVertexArray();
            if (!this.#framebuffer || !this.#vao) throw new Error('업스케일 프레임 버퍼를 만들 수 없습니다.');
        } catch (error) { this.dispose(); throw error; }
    }
    // 출력 크기가 GPU의 텍스처·뷰포트 한도에 드는지 조회한다. 실제 메모리 할당 성공까지 보장하지는 않는다.
    supportsOutput(width, height) {
        if (this.#disposed) throw new Error('반납한 업스케일 장치입니다.');
        const gl = this.#gl; if (gl.isContextLost()) throw new Error('업스케일 그래픽 컨텍스트가 손실됐습니다.');
        if (!Number.isSafeInteger(width) || !Number.isSafeInteger(height) || width < 1 || height < 1) return false;
        const maximum = gl.getParameter(gl.MAX_TEXTURE_SIZE), viewport = gl.getParameter(gl.MAX_VIEWPORT_DIMS);
        return width <= maximum && height <= maximum && width <= viewport[0] && height <= viewport[1];
    }
    // 현재 입력을 목표 크기로 확대한 뒤 같은 크기의 선명화 결과 Canvas를 돌려준다.
    render(source, width, height) {
        if (this.#disposed) throw new Error('반납한 업스케일 장치입니다.');
        const gl = this.#gl; if (gl.isContextLost()) throw new Error('업스케일 그래픽 컨텍스트가 손실됐습니다.');
        const maximum = gl.getParameter(gl.MAX_TEXTURE_SIZE), viewport = gl.getParameter(gl.MAX_VIEWPORT_DIMS);
        if (!source || !Number.isInteger(source.width) || !Number.isInteger(source.height) || source.width < 1 || source.height < 1 || !Number.isInteger(width) || !Number.isInteger(height) || width < source.width || height < source.height || Math.max(source.width, source.height, width, height) > maximum || width > viewport[0] || height > viewport[1]) throw new RangeError('업스케일 입력 또는 출력 크기가 지원 범위를 벗어났습니다.');
        const resized = this.#width !== width || this.#height !== height;
        if (resized) { this.#canvas.width = width; this.#canvas.height = height; }
        if (gl.drawingBufferWidth !== width || gl.drawingBufferHeight !== height) throw new Error('업스케일 출력 버퍼의 실제 크기가 다릅니다.');
        gl.bindVertexArray(this.#vao); gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.viewport(0, 0, width, height);
        gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.#source); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, source);
        gl.bindTexture(gl.TEXTURE_2D, this.#middle);
        if (resized) gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, width, height, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
        gl.bindFramebuffer(gl.FRAMEBUFFER, this.#framebuffer); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, this.#middle, 0);
        if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) throw new Error('업스케일 프레임 버퍼가 불완전합니다.');
        if (resized) { this.#width = width; this.#height = height; }
        gl.useProgram(this.#expand); gl.bindTexture(gl.TEXTURE_2D, this.#source); gl.uniform1i(gl.getUniformLocation(this.#expand, 'image'), 0); gl.drawArrays(gl.TRIANGLES, 0, 3);
        gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.useProgram(this.#sharpen); gl.bindTexture(gl.TEXTURE_2D, this.#middle); gl.uniform1i(gl.getUniformLocation(this.#sharpen, 'image'), 0); gl.drawArrays(gl.TRIANGLES, 0, 3);
        const error = gl.getError(); if (error !== gl.NO_ERROR) throw new Error('업스케일 그래픽 처리 오류: ' + error);
        return this.#canvas;
    }
    // 생성된 GL 자원만 한 번 반납하며 이전 입력 Canvas는 변경하지 않는다.
    dispose() {
        if (this.#disposed) return; this.#disposed = true; const gl = this.#gl;
        if (this.#vao) gl.deleteVertexArray(this.#vao); if (this.#framebuffer) gl.deleteFramebuffer(this.#framebuffer);
        if (this.#source) gl.deleteTexture(this.#source); if (this.#middle) gl.deleteTexture(this.#middle);
        if (this.#expand) gl.deleteProgram(this.#expand); if (this.#sharpen) gl.deleteProgram(this.#sharpen);
    }
}

// WebGL2가 없는 환경은 null이며, 성공한 장치는 생성 실패를 오류로 전달한다.
export function createAdaptiveUpscaler(document) {
    if (!document || typeof document.createElement !== 'function') throw new TypeError('업스케일에 사용할 문서가 필요합니다.');
    const canvas = document.createElement('canvas'), gl = canvas.getContext('webgl2', { alpha: false, antialias: false, depth: false, stencil: false, preserveDrawingBuffer: true });
    return gl ? new AdaptiveUpscaler(canvas, gl) : null;
}
