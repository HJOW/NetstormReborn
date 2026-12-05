// CPP와 같은 외곽 입력만 실제 Template에 제공한다.
import {CampaignTemplateStorage} from '../../webpj/www/core/campaign-template-storage.js';
import {SECTION_NAMES} from '../../webpj/www/assets/fort.js';
import {makeNativeFortTemplateState,NativeFortSnapshotStreams} from '../src/network/native-fort-snapshot-streams.js';
// 원문이 쓰지 않는 미정 바이트만 관측에서 제외한다.
export function definedState(bytes,initialized) { const output=Uint8Array.from(bytes);if(!initialized)return output;for(let at=0;at<output.length;at++){if(at>=28)continue;if(at===0)output[at]&=7;else if(!((at>=4&&at<10)||(at>=12&&at<18)||(at>=22&&at<26)))output[at]=0;}return output; }
// 두 실제 manager에 슬롯별로 구별되는 State 입력을 설치한다.
function install(templates,slot,length) { const sections=SECTION_NAMES.map(()=>new Uint8Array());sections[SECTION_NAMES.indexOf('State')]=Uint8Array.from({length},(_value,byte)=>slot*32+byte);templates.install(slot,{sections},slot===1?'first.fort':'second.fort'); }
// 한 외곽 입력의 실제 Get 또는 고정 stream writer를 실행한다.
export function nativeFortStateStreamCase(name) {
    const templates=new CampaignTemplateStorage(),blank=name==='empty',length=name==='short1'?1:name==='short27'?27:name==='empty'?0:name==='long40'?40:28;install(templates,1,length);install(templates,2,name==='borrow-short'?27:28);templates.state(1).position=13;if(name==='end-zero')templates.state(1).end=0;if(name==='borrowed'||name==='borrow-short')templates.borrow(1,2);if(['manager-zero','repair-manager','assert-throw'].includes(name))new DataView(templates.headers().buffer).setUint32(20,0,true);
    let trace='',failed=false,result=new Uint8Array();const storage={links:{mission:false},assertDisplay:(expression,file,line)=>{trace+=expression+':'+file+':'+line+';';if(name==='repair-manager')templates.borrow(1,2);if(name==='assert-throw')throw new Error('선택 진단 실패');}},client={surfaceStorage:()=>storage},streams=new NativeFortSnapshotStreams(templates);
    try {
        if(name.startsWith('stream-')){const stream=streams.create(1,streams.manager(1),'State');streams.write(stream,Uint8Array.of(0x11,0x22));if(name==='stream-current')streams.create(1,streams.manager(1),'Temp');if(name==='stream-recreate')streams.create(1,streams.manager(1),'State');if(name==='stream-borrow-clear'){templates.borrow(2,1);templates.clear(2);}if(name==='stream-owner-clear')templates.clear(1);streams.write(stream,Uint8Array.of(0x33,0x44));}
        else result=definedState(makeNativeFortTemplateState(client,name==='no-templates'?null:templates).get(name==='slot-nine'?9:name==='slot-negative'?0xffffffff:1),blank);
    }catch{failed=true;}
    return{templates,blank,failed,result,trace};
}
