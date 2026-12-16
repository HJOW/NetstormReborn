// 실제 Kernel ProcessForm에 부착되는 원문 메타 카메라 높이 Rig다.
import {SquidProcess} from '../../../webpj/www/core/squid-process.js';
import {NativeSpring3d} from './native-spring-3d.js';
import {metaProjectionDenominator} from './native-meta-projection.js';

// 선택한 원본 효과에 도달했을 때만 현재 장치를 요구한다.
function need(h,name){if(typeof h?.[name]!=='function')throw new Error('CameraRig 실제 장치 미연결');return h[name];}

// 같은 카메라·시각·메타 갱신 상자를 Process 수명 동안 빌린다.
export class NativeCameraRig extends SquidProcess {
 // 원문 0x70 물리와 현재 장기 전역·효과를 보유한다.
 #fields=new Uint8Array(0x70);#data=new DataView(this.#fields.buffer);#globals;#hooks;#spring;#destroyed=false;
 // 원문 생성 순서로 내장 spring·목표를 만들고 현재 카메라 개수를 늘린다.
 constructor(initial,target,globals,hooks){
  super();if(!globals?.camera||!globals?.spring||!globals?.refresh||!globals?.rebuild)throw new TypeError('CameraRig 실제 전역 필요');this.#globals=globals;this.#hooks=hooks;this.#data.setUint32(0,0x501ae8,true);this.#spring=new NativeSpring3d(this.#fields.subarray(0x10,0x6c),globals.spring);this.#spring.initialize();
  this.#data.setUint32(0x1c,0,true);this.#data.setUint32(0x10,0,true);this.#data.setUint32(0x20,0,true);this.#data.setUint32(0x14,0,true);this.#data.setFloat32(0x24,initial,true);this.#data.setFloat32(0x18,initial,true);this.#spring.target(0,0,target,8);
  globals.camera.animating=(globals.camera.animating+1)>>>0;if(!globals.camera.animating)need(hooks,'assertion')('animating != 0','.\\Animator3d.cpp',0x17f);
 }
 // 실제 ProcessForm 부착 뒤 같은 원문 필드에 토큰을 기록한다.
 onAttached(){this.#data.setUint32(4,this.form,true);this.#data.setUint32(8,this.parent,true);}
 // 원문의 빈 가상 통지이며 별도 상태를 만들지 않는다.
 notify(_event,_info,_value){}
 // 기존 Rig 목표만 바꾸고 현재 카메라 높이나 개수를 다시 초기화하지 않는다.
 target(value){this.#spring.target(0,0,value,8);}
 // 완료 여부를 먼저 검사하고 이전 높이의 분모 뒤 새 높이를 기록한다.
 runFrame(){
  if((this.#data.getUint32(0x28,true)&0x60000000)===0x60000000){this.#globals.refresh.value=(this.#globals.refresh.value+1)>>>0;if(!this.host)throw new Error('CameraRig 실제 Host 미연결');this.host.kill(this,0);return;}
  if(this.#spring.advance())this.#globals.rebuild.value=(this.#globals.rebuild.value+1)>>>0;need(this.#hooks,'denominator')(metaProjectionDenominator(this.#globals.camera));this.#globals.camera.height=this.#data.getFloat32(0x24,true);
 }
 // Kernel의 실제 소멸 경계에서 같은 카메라 개수를 낮춘다.
 destroy(){if(this.#destroyed)throw new Error('CameraRig 중복 반납');this.#destroyed=true;const camera=this.#globals.camera;camera.animating=(camera.animating-1)>>>0;if(camera.animating===0xffffffff)need(this.#hooks,'assertion')('animating != 0xFFFFFFFF','.\\Animator3d.cpp',0x185);}
 // 진단은 물리 사본만 제공하고 프레임을 진행하지 않는다.
 fields(){return this.#fields.slice();}
}

// 현재 부모의 같은 TYPE Rig를 재사용하거나 두 번째 부모 조회 뒤 새 프로세스를 부착한다.
export function retargetNativeCameraRig(initial,target,globals,hooks){
 const owner=need(hooks,'currentObject')()>>>0;if(!owner)return;
 const kernel=need(hooks,'kernel')();
 // 현재 Kernel 슬롯과 Form TYPE을 매번 조회해 첫 같은 부모만 선택한다.
 for(let pid=0;pid<=kernel.capacity;pid+=1){
  const process=kernel.get(pid);if(!(process instanceof SquidProcess))continue;
  const raw=need(hooks,'raw')(process.form);if(raw.length<11)throw new RangeError('CameraRig 현재 ProcessForm 물리 부족');
  if(raw[10]!==globals.type())continue;
  const selected=kernel.get(pid);if(!selected)need(hooks,'assertion')('p != NULL','.\\Animator3d.cpp',0x344);
  if(!(selected instanceof NativeCameraRig))throw new Error('현재 CameraAnimator TYPE의 실제 클래스 미연결');
  if(selected.parent===owner){selected.target(target);return;}
 }
 const rig=new NativeCameraRig(initial,target,globals,hooks);
 try{
  const current=need(hooks,'currentObject')()>>>0;if(!current)return;
  if(current>65535)throw new RangeError('CameraRig 현재 DWORD owner의 WORD 물리 범위');
  need(hooks,'host')().attach(rig,globals.type(),current,0x10);
 }finally{
  // 등록 전에 실패한 객체만 반환한다. 등록 후 오류는 실제 Kernel이 소유한다.
  if(!kernel.find(rig)&&kernel.get(0)!==rig)rig.destroy();
 }
}
