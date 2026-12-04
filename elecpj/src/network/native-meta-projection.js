// CPP NativeMetaProjection의 카메라/기준값 초기 물리다. 실제 투영·보정 계산은 EL-9d에서 연결한다.
const ANGLE=(()=>{const bytes=new DataView(new ArrayBuffer(8));bytes.setBigUint64(0,0x3fe921fb60000000n,true);return bytes.getFloat64(0,true);})(); //00501b18의 정확한 double 각도이며 수학 pi/4로 바꾸지 않는다.

// 원문의 세 float32와 애니메이션 DWORD가 같은16BYTE를 사용한다.
export class MetaProjectionCamera {
    #words=new Uint32Array(4);#floats=new Float32Array(this.#words.buffer); // 저장 폭을 지키는 같은 카메라 물리의 두 뷰다.
    // 기본 생성 시 현재 각도의 sin/cos만 저장하고 높이/애니메이션은 BSS0이다.
    constructor() { this.#floats[0]=Math.sin(ANGLE);this.#floats[1]=Math.cos(ANGLE); }
    // 원문 기울기 sine의 실제 float32 필드다.
    get sine() { return this.#floats[0]; }
    set sine(value) { this.#floats[0]=value; }
    // 같은 카메라의 cosine이며 현재 setter가 다른 필드를 바꾸지 않는다.
    get cosine() { return this.#floats[1]; }
    set cosine(value) { this.#floats[1]=value; }
    // 높이 저장은 float32로 축소하며 애니메이션 DWORD를 보존한다.
    get height() { return this.#floats[2]; }
    set height(value) { this.#floats[2]=value; }
    // 같은32비트 CameraRig 개수다.
    get animating() { return this.#words[3]; }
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
    set calibrated(value) { this.#words[0]=value>>>0; }
    // 원문 기준 높이의 같은float32다.
    get referenceHeight() { return this.#floats[1]; }
    set referenceHeight(value) { this.#floats[1]=value; }
    // 기준 배율도 float32로 저장하고 다른 필드와 별도로 보존한다.
    get referenceScale() { return this.#floats[2]; }
    set referenceScale(value) { this.#floats[2]=value; }
}
