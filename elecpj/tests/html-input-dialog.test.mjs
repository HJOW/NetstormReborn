// 기존 원본 PE 동결20행으로 HTML 입력 생성의 전체 float/필드·후속 섹션·경계 순서를 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {HtmlInputDialog} from '../../webpj/www/editor/html-input-dialog.js';
import {SaveFortNameDialogNode} from '../../webpj/www/ui/save-fort-name-dialog.js';
import {GumpCreateNode} from '../../webpj/www/ui/gump-create.js';
// 원문 DWORD와 float를 별도 반올림 없이 같은4BYTE로 재해석한다.
function bits(value,float=false){const bytes=new DataView(new ArrayBuffer(4));if(float){bytes.setUint32(0,value,true);return bytes.getFloat32(0,true);}bytes.setFloat32(0,value,true);return bytes.getUint32(0,true);}
// fixture의 좁은 원문 문자열을 표시 문자로 재해석하지 않고 읽는다.
const decode=(hex)=>hex==='-'?'':Buffer.from(hex,'hex').toString('latin1');
const hex=(text)=>Buffer.from(text,'latin1').toString('hex'); // 독립 원본 trace의 BYTE 표기다.

test('HTML 입력 생성 원본20행의 전체 필드와 float 비트·선택/호출 순서가 같다',()=>{
    const rows=fs.readFileSync(new URL('../../cpppj/tests/fixtures/html-input-dialog-x86.tsv',import.meta.url),'utf8').split(/\r?\n/u).filter((line)=>line.startsWith('C\t')).map((line)=>line.split('\t'));assert.equal(rows.length,20);
    for(const row of rows){ // 같은 원본20입력만 제품 부모에 넣고 기대값을 구현으로 만들지 않는다.
        const nodes=new Map(),trace=[],sizes=[];let next=0,border=0,title=0,titleWidth=0,depth=0,modal=0;
        const base=(token)=>nodes.get(token),hooks={allocate:(bytes)=>{const token=++next;sizes.push(bytes);nodes.set(token,bytes===0x128?new SaveFortNameDialogNode():new GumpCreateNode());if(bytes===0xb8)border=token;return token;},node:base,base,entry:base,
            decoration:(token,width,height)=>Object.assign(base(token),{baseWidth:width,width,baseHeight:height,height,depth:12,scale:1}),textEntry:(token,width,height,text)=>{Object.assign(base(token),{baseWidth:width,baseHeight:height});trace.push('entry:'+hex(text));},background:(token,width,height)=>Object.assign(base(token),{baseWidth:width,baseHeight:height}),translate:(text)=>{if(text==='Prompt')trace.push('translate:'+hex(text));return text;},inputTitle:(token,width,text)=>{title=token;titleWidth=width>>>0;Object.assign(base(token),{baseWidth:titleWidth,baseHeight:12});trace.push('title:'+titleWidth+':'+hex(text));},fitTitle:(token)=>{base(token).baseWidth=bits(Number(row[2]),true);},push:()=>{},stone:(token)=>Object.assign(base(token),{baseWidth:70,baseHeight:18}),fitStone:()=>{},attach:(token,x,y)=>Object.assign(base(token),{x,y}),depth:(_token,value)=>{depth=value>>>0;},modal:()=>{modal=1;}};
        const dialog=new HtmlInputDialog({screenWidth:Number(row[3]),screenHeight:Number(row[4]),entries:[99]},hooks),token=dialog.showInput(Number(row[1]),decode(row[6]),decode(row[5])),root=base(token),entry=base(root.entry),edge=base(border),text=base(title);
        const snapshot=[root.vtable,root.command,root.fortMode,...[root.baseWidth,root.baseHeight,root.width,root.height,root.x,root.y,entry.baseWidth,entry.baseHeight].map((value)=>bits(value)),entry.maxLength,entry.multiline,...[entry.x,entry.y,edge.baseWidth,edge.baseHeight,edge.x,edge.y,text.baseWidth,text.baseHeight,text.x,text.y].map((value)=>bits(value)),text.alignFlags,titleWidth,depth,modal];
        assert.deepEqual(sizes,[0x128,0x110,0xb8,0xa4,0x170,0x170]);assert.deepEqual(snapshot,row[9].split(',').map(Number),row.join('\t'));assert.equal(trace.join(';'),row[10]);assert.equal(Buffer.from(root.inputSection).toString('latin1').split('\0')[0],decode(row[5]));
    }
});
