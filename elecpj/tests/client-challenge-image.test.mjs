// 실제 CPP35사례의 이미지 헤더/버퍼와 부분 실패 상태를 비교한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ClientChallengeGlobals} from '../src/network/client-challenge-globals.js';
import {clientChallengeImageCase} from './client-challenge-image-support.mjs';
// 빈 실제 바이트의 존재/길이는 각 행에서 별도로 비교한다.
function hex(bytes) { return bytes?.length?Buffer.from(bytes).toString('hex'):'-'; }

test('CPP 이미지35사례의 헤더·배열 전체·진단/할당 순서와 crop/RLE·자기 복사·실패 상태가 같다',()=>{
    const bytes=fs.readFileSync(new URL('./fixtures/client-challenge-image-cpp-20261205.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/client-challenge-image-cpp-20261205.tsv.json',import.meta.url),'utf8'));assert.equal(createHash('sha256').update(bytes).digest('hex'),metadata.sha256);let current,name,cases=0;
    try {
        for(const line of bytes.toString('utf8').trimEnd().split('\n')) { // CPP가 실제 작성한 행과 등록 여부를 순서대로 비교한다.
            const row=line.split('\t');
            if(row[0]==='case'){current?.owner.dispose();name=row[1];current=clientChallengeImageCase(name);cases++;assert.deepEqual([Number(current.failed),current.allocation,current.owner.islandAnimatorType,current.owner.cameraAnimatorType,current.trace?Buffer.from(current.trace).toString('hex'):'-'],[Number(row[2]),Number(row[3]),Number(row[4]),Number(row[5]),row[6]],name);}
            else if(row[0]==='array'){let present=0,size=0,value='-';try{const array=current.owner.arrayBytes(Number(row[1]));present=1;size=array.length;value=hex(array);}catch{/* 실제 미등록은 부재값 그대로 비교한다. */}assert.deepEqual([present,size,value],[Number(row[2]),Number(row[3]),row[4]],name+' '+row[1]);}
            else assert.equal(hex(current[row[0]]),row[1],name+' '+row[0]);
        }
        assert.equal(cases,35);
    }finally{current?.owner.dispose();}
});

test('CS 이미지의 복사 shape는 독립 할당이며 Animator 현재 DWORD와 함께 Reset에서 보존되고 최종 반납에서 닫힌다',()=>{
    const owner=new ClientChallengeGlobals(),source=new Uint8Array(20),target=new Uint8Array(20);owner.convertImage(source,{width:2,height:2,pixels:Uint8Array.of(0,1,2,0)},true);owner.copyImage(target,source);
    const sourceToken=new DataView(source.buffer).getUint32(4,true),targetToken=new DataView(target.buffer).getUint32(4,true),shape=owner.arrayBytes(targetToken);assert.notEqual(sourceToken,targetToken);assert.deepEqual(shape,owner.arrayBytes(sourceToken));assert.notEqual(shape.buffer,owner.arrayBytes(sourceToken).buffer);
    owner.arrayBytes(sourceToken)[0]=77;assert.notEqual(shape[0],77);owner.islandAnimatorType=-1;owner.cameraAnimatorType=0x100000001;owner.prepare();owner.prepare();assert.equal(owner.arrayBytes(targetToken),shape);assert.equal(owner.islandAnimatorType,0xffffffff);assert.equal(owner.cameraAnimatorType,1);
    owner.clearArray(target);assert.throws(()=>owner.arrayBytes(targetToken),/미등록/u);assert.equal(new DataView(target.buffer).getUint32(16,true),shape.length);owner.dispose();assert.throws(()=>owner.islandAnimatorType,/반납/u);assert.throws(()=>owner.copyImage(target,source),/반납/u);assert.throws(()=>owner.convertImage(target,{width:1,height:1,pixels:Uint8Array.of(1)},false),/반납/u);
});
