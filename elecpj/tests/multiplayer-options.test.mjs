// 실제 CPP 창의 전체 선택 필드/현재 조회·모달 배치를 실제 자산/글꼴로 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {netstormEditorClientScene} from './netstorm-editor-client-support.mjs';
import {multiplayerOptionsCase,multiplayerRoles} from './multiplayer-options-support.mjs';
// 실제 float32 저장 비트만 읽고 기대값은 계산하지 않는다.
function bits(value) { const view=new DataView(new ArrayBuffer(4));view.setFloat32(0,value,true);return view.getUint32(0,true); }
// 같은 창 자식/화면/기타의 링크 의미만 반환한다. 호스트 포인터 숫자는 비교하지 않는다.
function role(s,roles,token) { if(!token)return 'none';if(token===s.root.createState().entries[0])return 'screen';return roles.lookup.get(token)??'other'; }

test('CPP 옵션 창37사례의 전체 자식 필드·float 비트·생성 serial 순서·현재 조회·입력/부분 실패가 같다',(t)=>{
    const {app}=netstormEditorClientScene(t),bytes=fs.readFileSync(new URL('./fixtures/multiplayer-options-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/multiplayer-options-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);let current,roles,name,cases=0;
    try {
        for(const line of bytes.toString('utf8').trimEnd().split('\n')) { // CPP 관측 행의 실제 순서와 부분 생성 상태를 비교한다.
            const row=line.split('\t');
            if(row[0]==='case'){current?.dispose();name=row[1];current=multiplayerOptionsCase(app,name);roles=multiplayerRoles(current);cases++;assert.deepEqual([Number(current.failed),current.handled,current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),Number(row[3]),row[4]],name);}
            else if(row[0]==='node'){const node=current.root.node(roles.tokens[roles.names.indexOf(row[1])]);assert.equal(Number(Boolean(node)),Number(row[2]),name+' '+row[1]);if(node){const origin=current.root.node(current.token),actual=[node.vtable,node.flags,node.depth,node.secondaryDepth,node.alignFlags,node.command,(node.serial-origin.serial)>>>0,...[node.x,node.y,node.width,node.height,node.scale,node.baseWidth,node.baseHeight].map(bits),...[node.parent,node.child,node.previous,node.next].map((value)=>role(current,roles,value)),...node.textContext];assert.deepEqual(actual,[...row.slice(3,17).map(Number),...row.slice(17,21),...row.slice(21).map(Number)],name+' '+row[1]);}}
            else if(row[0]==='entry'){const entry=current.token?current.root.node(current.root.node(current.token).entry):null;assert.equal(Number(Boolean(entry)),Number(row[1]),name+' entry');if(entry){const value=new Uint8Array(256).fill(0xaa);current.window.entries().backend().copyText(current.root.node(current.token).entry,value);assert.deepEqual([entry.maxLength,entry.multiline,Buffer.from(value).toString('hex')],[Number(row[2]),Number(row[3]),row[4]],name+' entry');}}
            else assert.fail('미등록 CPP 관측 행:'+row[0]);
        }
        assert.equal(cases,37);
    }finally{current?.dispose();}
});
