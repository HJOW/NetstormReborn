// CPP NativeMetaProjection의 카메라/기준값과 원근 좌표 계산이다.
import {cameraFtolLow} from '../../../webpj/www/render/camera-view.js';
const ANGLE=(()=>{const bytes=new DataView(new ArrayBuffer(8));bytes.setBigUint64(0,0x3fe921fb60000000n,true);return bytes.getFloat64(0,true);})(); //00501b18의 정확한 double 각도이며 수학 pi/4로 바꾸지 않는다.

// 원문의 세 float32와 애니메이션 DWORD가 같은16BYTE를 사용한다.
export class MetaProjectionCamera {
    #words=new Uint32Array(4);#floats=new Float32Array(this.#words.buffer); // 저장 폭을 지키는 같은 카메라 물리의 두 뷰다.
    // 기본 생성 시 현재 각도의 sin/cos만 저장하고 높이/애니메이션은 BSS0이다.
    constructor() { this.#floats[0]=Math.sin(ANGLE);this.#floats[1]=Math.cos(ANGLE); }
    // 원문 기울기 sine의 실제 float32 필드다.
    get sine() { return this.#floats[0]; }
    // 카메라 기울기의 sine 값을 저장한다.
    set sine(value) { this.#floats[0]=value; }
    // 같은 카메라의 cosine이며 현재 setter가 다른 필드를 바꾸지 않는다.
    get cosine() { return this.#floats[1]; }
    // 카메라 기울기의 cosine 값을 저장한다.
    set cosine(value) { this.#floats[1]=value; }
    // 높이 저장은 float32로 축소하며 애니메이션 DWORD를 보존한다.
    get height() { return this.#floats[2]; }
    // 카메라 높이를 float32로 저장한다.
    set height(value) { this.#floats[2]=value; }
    // 같은32비트 CameraRig 개수다.
    get animating() { return this.#words[3]; }
    // 카메라 애니메이션 상태 DWORD를 저장한다.
    set animating(value) { this.#words[3]=value>>>0; }
}

// CS 기록의 Reset과 독립인 Client 수명의 투영 기준 BSS다.
export class MetaProjectionState {
    #camera=new MetaProjectionCamera();#words=new Uint32Array(3);#floats=new Float32Array(this.#words.buffer); // 장기 카메라·보정DWORD·두float 기준값이다.
    // Native 초기 기준 높이22/배율1을 같은float32에 보관한다.
    constructor() { this.#floats[1]=22;this.#floats[2]=1; }
    // 매조회 같은 실제 카메라를 빌리며 사본을 만들지 않는다.
    get camera() { return this.#camera; }
    // 최초 보정이 끝난 뒤에만 바뀌는 현재DWORD다.
    get calibrated() { return this.#words[0]; }
    // 투영 기준 보정 완료 여부를 저장한다.
    set calibrated(value) { this.#words[0]=value>>>0; }
    // 원문 기준 높이의 같은float32다.
    get referenceHeight() { return this.#floats[1]; }
    // 보정 기준 높이를 float32로 저장한다.
    set referenceHeight(value) { this.#floats[1]=value; }
    // 기준 배율도 float32로 저장하고 다른 필드와 별도로 보존한다.
    get referenceScale() { return this.#floats[2]; }
    // 보정 기준 배율을 float32로 저장한다.
    set referenceScale(value) { this.#floats[2]=value; }
}

// 높이 20 미만에서만 원문의 double 계산과 signed64 절삭 하위 DWORD를 사용한다.
export function metaProjectionDenominator(camera) {
    return camera.height<20 ? cameraFtolLow((20-camera.height)*camera.sine+1) : 1;
}

// 현재 Renderer의 정수 원점과 float32 칸 크기로 중심을 월드 좌표로 바꾼다.
function center(view,x,y) {
    const data=view?.renderer?.data;if(!(data instanceof DataView)||data.byteLength<64)throw new TypeError('메타 투영의 현재 Renderer 필요');
    return [Math.fround(((x+data.getInt32(28,true))|0)/data.getFloat32(36,true)),Math.fround(((y+data.getInt32(32,true))|0)/data.getFloat32(40,true))];
}

// viewport 경계의 DWORD 감김과 signed 나눗셈을 현재 Renderer에 적용한다.
export function metaViewportCenter(view) {
    const rect=view.viewport;return center(view,Math.trunc(((rect.left+rect.right)|0)/2),Math.trunc(((rect.top+rect.bottom)|0)/2));
}

// 화면 전체의 중심은 viewport 중심과 독립으로 계산한다.
export function metaScreenCenter(view) {
    return center(view,Math.trunc((view.width|0)/2),Math.trunc((view.height|0)/2));
}

// 입력은 float32로 받고 원문 저장 지점에서만 float32로 축소한다.
export function projectMetaCoordinates(camera,view,x,y,z) {
    x=Math.fround(x);y=Math.fround(y);z=Math.fround(z);
    const viewport=metaViewportCenter(view),screen=metaScreenCenter(view),dx=x-viewport[0],dz=z-camera.height,dy=Math.fround((y-screen[1])+dz*camera.cosine),depth=dz*camera.sine;
    if(depth<=-1)return {position:[Math.fround(viewport[0]+dx),Math.fround(dy+screen[1])],clipped:1,scale:0};
    const divisor=depth+1;return {position:[Math.fround(dx/divisor+viewport[0]),Math.fround(dy/divisor+screen[1])],clipped:0,scale:Math.fround(1/divisor)};
}

// 최초 기준 투영이 완료된 뒤에만 배율·기준 높이·완료 플래그를 순서대로 쓴다.
export function calibrateMetaProjection(state,view,assertion) {
    if(state.calibrated)return;
    const projected=projectMetaCoordinates(new MetaProjectionCamera(),view,0,0,4);
    if(projected.clipped){if(typeof assertion!=='function')throw new Error('메타 기준 투영의 실제 clipped 진단 미연결');assertion('!clipped',0x439);}
    state.referenceScale=projected.scale;state.referenceHeight=60;state.calibrated=1;
}

// 원문의 선택된 폭만 낮은 바이트부터 쓰고 범위 오류 전에 주변 필드를 건드리지 않는다.
function put(raw,at,value,width){if(!(raw instanceof Uint8Array)||at>raw.length||width>raw.length-at)throw new RangeError('메타 투영의 실제 raw 저장 범위 부족');for(let i=0;i<width;i++)raw[at+i]=value>>>(8*i);} // 같은 값의 각 바이트를 원래 순서대로 쓴다.

// 실제 객체의 배율 필드를 먼저 쓰고 후행 UI 배율 제한은 반환 클리핑에만 반영한다.
export function projectMetaObject(raw,state,view,screenFlags,x,y,z,normalize) {
    const result=projectMetaCoordinates(state.camera,view,x,y,z);
    if(normalize&&(screenFlags&0x10))result.scale=Math.fround(result.scale/state.referenceScale);
    const fixed=cameraFtolLow(result.scale*65536)>>>0;
    put(raw,8,fixed,2);put(raw,0x1a,((fixed>>>16)&0x3fff)|(result.clipped?0x4000:0),4);
    if((result.scale<0.9||result.scale>1.1)&&result.scale!==0)result.clipped=1;
    return result;
}
