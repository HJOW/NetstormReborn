// 현재 Template State 통지를 실제 이미지/저장 정책과 고정 manager의 파일 writer에 연결한다.
import {makeNativeFortTemplateState} from './native-fort-snapshot-streams.js';
import {saveTemplateFile} from '../../../webpj/www/editor/template-file-save.js';
import {FORT_IMAGE_ASSERTION} from '../../../webpj/www/core/raw-fort-image.js';

// Native 이미지의 세 진단을 같은 현재 표시 장치에 전달한다.
function report(storage,reason) {
    if(reason===FORT_IMAGE_ASSERTION.typeCount)storage.assertDisplay('numTypes < 256','\\Ns\\O\\Template.cpp',0xda);
    else if(reason===FORT_IMAGE_ASSERTION.sectionCapacity)storage.assertDisplay('destStream.pos + s->end < destStream.alloc','\\Ns\\O\\Datamanager.cpp',0xbe);
    else if(reason===FORT_IMAGE_ASSERTION.streamCapacity)storage.assertDisplay('pos+length <= alloc','c:\\ns\\o\\memstream.h',0x24);
    else throw new Error('Native Fort 이미지의 미등록 진단');
}

// 전체 Native 호출도 같은 순수 State view와 실제 파일 callback을 제공할 수 있다.
export class NativeFortNotify {
    #client;#templates;#options;#file;#state;#storage;#game; // 같은 실제 소유자/87BYTE 옵션과 통지가 선택할 현재 장기 자료다.
    // 연결만 수행하며 파일/이미지·World·성공 상태를 생성하거나 변경하지 않는다.
    constructor(client,templates,options,file,{state=null}={}) {
        if(!(options instanceof Uint8Array)||options.length!==87)throw new TypeError('Native Fort 통지의 같은87BYTE 옵션 필요');this.#client=client;this.#templates=templates;this.#options=options;this.#file=file;this.#storage=client.surfaceStorage();this.#game=client.gameplayGlobals();this.#state=state??makeNativeFortTemplateState(client,templates);this.#state.bindFileSave((slot)=>this.save(slot));
    }
    // 현재 헤더/이름/미션 관문과 진단은 기존 순수 State 부모가 수행한다.
    changed(slot) { this.#state.changed(slot>>>0); }
    // 저장이 선택된 시점에만 실제 이미지와 같은 현재 정책/숨김 표를 파일 부모에 빌린다.
    save(slot) {
        slot>>>=0;const client=this.#client,game=this.#game,state={get readOnlyForts(){return client.readOnlyForts()>>>0;},get localOwner(){return game.player.battleOwner>>>0;},hiddenPlayers:this.#options.subarray(0x3e,0x3e+9)},image={typeCount:()=>this.#storage.types.length>>>0,assertion:(reason)=>report(this.#storage,reason)},file={...this.#file};
        saveTemplateFile(this.#templates,slot,state,image,file);
    }
}
