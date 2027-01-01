// 같은 CPP 공개 API 관측으로 Client 연결 owner/Composite 경로를 비교한다. OS 소켓/World는 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {createHash} from 'node:crypto';
import {ClientLanConnectionGlobals} from '../src/network/client-lan-connection-globals.js';
import {ElectronCompositeMissionTransport} from '../src/network/composite-mission-transport.js';
import {WeakNativeBattleSource} from '../../webpj/www/editor/client-packet-sources.js';

test('CPP 실제 연결 owner5관측의 같은 장부/분포·공개·weak 배송·최종 Node 정리가 같다',async(t)=>{
    const raw=fs.readFileSync(new URL('./fixtures/client-connection-owner-cpp-20261204.tsv',import.meta.url)),metadata=JSON.parse(fs.readFileSync(new URL('./fixtures/client-connection-owner-cpp-20261204.tsv.json',import.meta.url),'utf8')),owner=new ClientLanConnectionGlobals(),other=new ClientLanConnectionGlobals(),ledger=owner.executionLedger(),delay=owner.packetDelays(),sources=owner.packetSources(),rows=[];assert.equal(createHash('sha256').update(raw).digest('hex'),metadata.sha256);
    rows.push(['identity',+(ledger===owner.executionLedger()),+(delay===owner.packetDelays()),+(sources===owner.packetSources()),ledger.read().count]);ledger.open(3,'meta');delay.selectLag(2);rows.push(['lag',delay.distribution.join(',')+',',+(other.executionLedger()!==ledger)]);
    const hooks={now:()=>1,record:()=>{},terminate:(node)=>{node.flags|=0x40;},close:()=>{},release:()=>{}},source=new ElectronCompositeMissionTransport('InternalMission',new Uint8Array(1620),true,hooks,owner,{});t.after(()=>source.dispose());source.dispatch.version(0x27,1,0);source.dispatch.register(0x27,()=>{});source.serve(6799);source.connect(new Uint8Array(20),0);const node=source.connection(9);assert.ok(node);rows.push(['source-before',+Boolean(sources.resolve(node))]);sources.publishComposite(source);const selected=sources.resolve(node),pending=new WeakNativeBattleSource(selected);rows.push(['source-published',+(selected.device===source),+(selected.network.composite===source),+!selected.meta,+(pending.lock().device===source)]);
    owner.shutdownDevices();const table=owner.cleanup();rows.push(['shutdown',+[table.transceivers,table.buffers,table.pending].every((values)=>values.every((token)=>token===0)),ledger.read().count,+(owner.packetDelays()===delay)]);assert.equal(rows.map((row)=>row.join('\t')).join('\n')+'\n',raw.toString('utf8'));
});
