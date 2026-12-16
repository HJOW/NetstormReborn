// 실제 Rig의 0x5c 물리와 현재 시각·속도 옵션을 빌려 이동 목표를 설정한다.
const HORIZONTAL_DONE=0x40000000,HEIGHT_DONE=0x20000000; // 원문 두 축의 독립 완료 비트다.

// 별도 좌표/시간 사본을 만들지 않고 선택한 실제 바이트만 읽고 쓴다.
export class NativeSpring3d {
 // 같은 물리의 비정렬 뷰와 Client 전역 조회기다.
 #data;#globals;
 // 생성 자체는 원본 필드를 수정하지 않는다.
 constructor(fields,globals){if(!(fields instanceof Uint8Array)||fields.length<0x5c||typeof globals?.now!=='function'||typeof globals?.fast!=='function'||typeof globals?.cameraHeight!=='function')throw new TypeError('메타 spring의 실제 물리·전역 필요');this.#data=new DataView(fields.buffer,fields.byteOffset,fields.byteLength);this.#globals=globals;}
 // DWORD를 같은 비정렬 little endian 필드에서 읽는다.
 #read(at){return this.#data.getUint32(at,true);}
 // 선택한 DWORD만 쓰고 인접 패딩을 보존한다.
 #put(at,value){this.#data.setUint32(at,value>>>0,true);}
 // 현재 float32 필드를 읽는다.
 #float(at){return this.#data.getFloat32(at,true);}
 // 원문 FSTP 위치에 float32를 기록한다.
 #writeFloat(at,value){this.#data.setFloat32(at,value,true);}
 // 같은 비정렬 QWORD 시간에 double을 저장한다.
 #time(value){this.#data.setFloat64(0x50,value,true);}
 // 원문 생성자의 필드 순서와 쓰지 않는 패딩을 보존한다.
 initialize(){
  this.#time(0);this.#writeFloat(0x2c,8);this.#writeFloat(0x20,8);this.#put(0xc,0);this.#put(0,0);this.#writeFloat(0x48,0.5);this.#writeFloat(0x1c,16);this.#writeFloat(0x24,4);
  this.#put(0x10,0);this.#put(4,0);this.#put(0x14,0);this.#put(8,0);this.#time(this.#globals.now());this.#put(0x18,HORIZONTAL_DONE|HEIGHT_DONE);
  this.#put(0x44,0);this.#put(0x40,0);this.#put(0x3c,0);this.#put(0x38,0);this.#put(0x34,0);this.#put(0x30,0);this.#put(0x28,0);this.#put(0x58,0);
 }
 // 두 완료 비트만 이전 물리에서 가져오며 선택한 축의 목표와 속도만 바꾼다.
 target(x,y,z,flags){
  x=Math.fround(x);y=Math.fround(y);z=Math.fround(z);flags=(((this.#read(0x18)^flags)&(HORIZONTAL_DONE|HEIGHT_DONE))^flags)>>>0;this.#put(0x18,flags);
  if(flags&4){this.#writeFloat(0,x);this.#writeFloat(4,y);this.#put(0x18,flags&~HORIZONTAL_DONE);}
  if(this.#read(0x18)&8){this.#writeFloat(8,z);this.#writeFloat(0x48,this.#globals.fast()?12:0.5);if(z<this.#float(0x14))this.#writeFloat(0x48,-this.#float(0x48));this.#put(0x18,this.#read(0x18)&~HEIGHT_DONE);}
  this.#time(this.#globals.now());
 }
 // 엄격히 1/30초를 초과한 구간만 현재 속도와 가속을 원문 저장 순서로 진행한다.
 advance(){
  const step=1/30,near=Math.fround(0.1818181872367859);let y=this.#float(0x10),z=this.#float(0x14);this.#put(0x58,this.#read(0x58)+1);let remaining=this.#globals.now()-this.#data.getFloat64(0x50,true),x=this.#float(0xc),advanced=false;
  while(step<remaining){ // 원문에는 별도 반복 상한이나 시간 보정이 없다.
   advanced=true;const flags=this.#read(0x18);
   if(!(flags&HEIGHT_DONE))this.#put(0x38,this.#read(0x48));else{this.#put(0x38,0);this.#put(0x44,0);}
   if(flags&HORIZONTAL_DONE){this.#put(0x40,0);this.#put(0x3c,0);this.#put(0x34,0);this.#put(0x30,0);}
   x=Math.fround(this.#float(0x3c)*step+x);y=Math.fround(this.#float(0x40)*step+y);z=Math.fround(this.#float(0x44)*step+z);if(flags&0x10)z=Math.fround(this.#globals.cameraHeight());
   const dx0=x-this.#float(0),dy0=y-this.#float(4),distance=Math.fround(Math.sqrt(dx0*dx0+dy0*dy0));
   if(!(this.#read(0x18)&HORIZONTAL_DONE)&&distance<near){x=this.#float(0);y=this.#float(4);this.#put(0x18,this.#read(0x18)|HORIZONTAL_DONE);}
   if(!(this.#read(0x18)&HEIGHT_DONE)&&((this.#float(0x38)<0&&z<=this.#float(8))||(this.#float(0x38)>0&&z>=this.#float(8))||this.#float(0x38)===0)){z=this.#float(8);this.#put(0x18,this.#read(0x18)|HEIGHT_DONE);}
   if(!(this.#read(0x18)&HORIZONTAL_DONE)){
    const vx=this.#float(0x30)*step+this.#float(0x3c),vy=this.#float(0x34)*step+this.#float(0x40);this.#writeFloat(0x3c,vx);this.#writeFloat(0x40,vy);
    if(this.#float(0x20)<Math.hypot(vx,vy)){let nx=this.#float(0x3c),ny=this.#float(0x40);const length=Math.sqrt(nx*nx+ny*ny);if(length!==0){const inverse=1/length;nx=Math.fround(nx*inverse);ny=Math.fround(ny*inverse);}this.#writeFloat(0x3c,this.#float(0x20)*nx);this.#writeFloat(0x40,this.#float(0x20)*ny);}
    const inverse=1/distance,dx=Math.fround((this.#float(0)-x)*inverse),dy=Math.fround((this.#float(4)-y)*inverse);let nx=this.#float(0x3c),ny=this.#float(0x40);this.#writeFloat(0x28,this.#float(0x1c));const pull=this.#float(0x1c)/this.#float(0x24),ax=Math.fround(dx*pull),ay=Math.fround(dy*pull);
    const length=Math.sqrt(nx*nx+ny*ny);let normalizedY=ny;if(length!==0){const scale=1/length;nx=Math.fround(nx*scale);normalizedY=ny*scale;}const damping=this.#float(0x2c)/this.#float(0x24);nx=Math.fround(-(nx*damping));ny=-Math.fround(normalizedY*damping);this.#writeFloat(0x30,nx+ax);this.#writeFloat(0x34,ny+ay);
   }
   if(!(this.#read(0x18)&HEIGHT_DONE))this.#writeFloat(0x44,this.#float(0x38)*step+this.#float(0x44));remaining-=step;this.#time(this.#data.getFloat64(0x50,true)+step);
  }
  this.#writeFloat(0xc,x);this.#writeFloat(0x10,y);this.#writeFloat(0x14,z);return advanced;
 }
}
