// AMD FSR 1.0 EASU와 RCAS를 Electron WebGL2에서 실행하는 독립 출력 장치다.
// 사용: createFsrUpscaler(document)의 render(원본 Canvas, 출력 폭, 출력 높이)와 dispose()를 호출한다.
import { FSR_COMMON, FSR_CORE } from './fsr-headers.generated.js';

// 버퍼 없이 전체 화면 삼각형을 그리는 정점 셰이더다.
const VERTEX_SHADER = `#version 300 es
precision highp float;
void main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));gl_Position=vec4(p*2.0-1.0,0.0,1.0);}`;

// WebGL2의 네 texelFetch로 Direct3D gather의 위쪽 행 기준 순서를 재현한다.
function gather(name, channel) {
    return `AF4 ${name}(AF2 p){ivec2 s=textureSize(image,0);ivec2 q=ivec2(floor(p*vec2(s)-0.5));return vec4(fetchTop(q+ivec2(0,1)).${channel},fetchTop(q+ivec2(1,1)).${channel},fetchTop(q+ivec2(1,0)).${channel},fetchTop(q).${channel});}\n`;
}

// 원본 헤더와 WebGL2 호환 콜백을 두 패스가 공유한다.
const PREFIX = `#version 300 es
precision highp float;
precision highp int;
#define A_GPU 1
#define A_GLSL 1
#define A_SKIP_EXT 1
#define FSR_EASU_F 1
#define FSR_RCAS_F 1
` + FSR_COMMON + `
uniform sampler2D image;
vec4 fetchTop(ivec2 p){ivec2 s=textureSize(image,0);p=clamp(p,ivec2(0),s-1);return texelFetch(image,ivec2(p.x,s.y-1-p.y),0);}
` + gather('FsrEasuRF', 'r') + gather('FsrEasuGF', 'g') + gather('FsrEasuBF', 'b') + `
AF4 FsrRcasLoadF(ASU2 p){return fetchTop(p);}
void FsrRcasInputF(inout AF1 r,inout AF1 g,inout AF1 b){}
` + FSR_CORE;

// C++ 출력기와 같은 EASU 확대와 RCAS 선명도 0.2 패스다.
const EXPAND_SHADER = PREFIX + `
uniform vec2 sourceSize; uniform vec2 outputSize; out vec4 color;
void main(){uvec4 a,b,c,d;FsrEasuCon(a,b,c,d,sourceSize.x,sourceSize.y,sourceSize.x,sourceSize.y,outputSize.x,outputSize.y);vec3 result;FsrEasuF(result,uvec2(uint(gl_FragCoord.x),uint(outputSize.y-gl_FragCoord.y)),a,b,c,d);color=vec4(result,1.0);}`;
const SHARPEN_SHADER = PREFIX + `
uniform vec2 outputSize; out vec4 color;
void main(){uvec4 c;FsrRcasCon(c,0.2);vec3 result;FsrRcasF(result.r,result.g,result.b,uvec2(uint(gl_FragCoord.x),uint(outputSize.y-gl_FragCoord.y)),c);color=vec4(result,1.0);}`;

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
export class FsrUpscaler {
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
        gl.bindVertexArray(this.#vao); gl.disable(gl.BLEND); gl.disable(gl.DEPTH_TEST); gl.disable(gl.DITHER); gl.viewport(0, 0, width, height);
        gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.#source); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, true);
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, source);
        gl.bindTexture(gl.TEXTURE_2D, this.#middle);
        if (resized) gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, width, height, 0, gl.RGBA, gl.UNSIGNED_BYTE, null);
        gl.bindFramebuffer(gl.FRAMEBUFFER, this.#framebuffer); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, this.#middle, 0);
        if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) throw new Error('업스케일 프레임 버퍼가 불완전합니다.');
        if (resized) { this.#width = width; this.#height = height; }
        gl.useProgram(this.#expand); gl.bindTexture(gl.TEXTURE_2D, this.#source); gl.uniform1i(gl.getUniformLocation(this.#expand, 'image'), 0); gl.uniform2f(gl.getUniformLocation(this.#expand, 'sourceSize'), source.width, source.height); gl.uniform2f(gl.getUniformLocation(this.#expand, 'outputSize'), width, height); gl.drawArrays(gl.TRIANGLES, 0, 3);
        gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.useProgram(this.#sharpen); gl.bindTexture(gl.TEXTURE_2D, this.#middle); gl.uniform1i(gl.getUniformLocation(this.#sharpen, 'image'), 0); gl.uniform2f(gl.getUniformLocation(this.#sharpen, 'outputSize'), width, height); gl.drawArrays(gl.TRIANGLES, 0, 3);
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
export function createFsrUpscaler(document) {
    if (!document || typeof document.createElement !== 'function') throw new TypeError('업스케일에 사용할 문서가 필요합니다.');
    const canvas = document.createElement('canvas'), gl = canvas.getContext('webgl2', { alpha: false, antialias: false, depth: false, stencil: false, preserveDrawingBuffer: true });
    return gl ? new FsrUpscaler(canvas, gl) : null;
}
