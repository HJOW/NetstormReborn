// 소켓·프레임·시각·입력·전체 Session이 같은 실제 C++ 실행에 속하는지 읽기만 한다.
import fs from 'node:fs';
import path from 'node:path';
import {gunzipSync} from 'node:zlib';
import {readCppLanReplayInput,replayInputHash} from './cpp-lan-replay-input.mjs';
import {parseCppLanActions} from './cpp-lan-action-input.mjs';
import {parseCppSocketTable} from './cpp-socket-table.mjs';
import {parseCppCrtClockTable} from './cpp-crt-clock-table.mjs'; // CRT 반환은 게임 시각/IO와 별도 입력으로 검증한다.
import {parseCppStateAllocationTable} from './cpp-state-allocation-table.mjs'; // 빈 State 할당 입력은 결과 이미지와 구분한다.
import {parseCppStartupConfig} from './cpp-startup-config.mjs'; // 새 관측만 부팅 전 실제 입력을 독립 검증한다.
import {parseCppClientGlobals} from './cpp-client-globals.mjs'; // 같은 요청의 장기 지형/SP는 Session 결과와 별도로 읽는다.
import { parseCppChunkMap } from './cpp-chunk-map.mjs';
import { parseCppProductionDeck } from './cpp-production-deck.mjs'; // 같은 요청 끝의 생산 Deck이다.
import {parseCppSurfaceLists} from './cpp-surface-lists.mjs'; // 같은 요청의 정적 목록과 섬 기록이다.
import {parseCppConnectionRegistry} from './cpp-connection-registry.mjs'; // 같은 요청의 실제 연결 Registry다.
import {parseCppLocalState} from './cpp-local-state.mjs'; // 같은 요청의 실제 상태 원문이다.
import {parseCppSurfaceSpatial} from './cpp-surface-spatial.mjs'; // 같은 실제 요청의 전체 풀·해시다.
import {parseCppSurfaceTypes} from './cpp-surface-types.mjs'; // 같은 실제 응답의 마지막 TYPE 표다.
import {parseCppGameplayOwners} from './cpp-gameplay-owners.mjs'; // 같은 응답의 실제 하위 owner만 읽는다.
import {parseCppGameplayGlobals} from './cpp-gameplay-globals.mjs'; // 같은 응답 끝의 Gameplay 원시 비트를 별도로 읽는다.
import {parseCppFrameDeadlines} from './cpp-frame-deadlines.mjs'; // 선택한 실제 프레임 기한을 같은 시각 경계와 대조한다.
import {parseCppSpAllocation} from './cpp-sp-allocation-table.mjs'; // 최초 SP 할당은 결과 관측과 구별한다.
import {parseCppIncomeAllocationTable} from './cpp-income-allocation-table.mjs'; // 수입 할당도 같은 실행의 최초 입력만 읽는다.

// 새 관측의 실제 IO를 이전 Canonical 입력과 혼합하지 않고 독립 실행으로 반환한다.
export function readCppLanSocketInput(folder){
    const replay=readCppLanReplayInput(folder),manifest=replay.manifest;if((manifest.capture!=='E2226'&&manifest.kind!=='cpp-lan-sockets')||!replay.clockTapeAvailable||!replay.frameScheduleAvailable)throw new Error('C++ 소켓 입력의 같은 실행/시각/프레임 선언 오류');
    if(manifest.gameAux===true&&manifest.clientGlobals!==true)throw new Error('C++ GameAux의 같은 Client 전역 선언 누락');
    if(manifest.gameAuxArrays===true&&manifest.gameAux!==true)throw new Error('C++ GameAux 배열의 필드 선언 누락');
    if(manifest.gameAuxWire===true&&manifest.gameAuxArrays!==true)throw new Error('C++ GameAux 송신의 배열 선언 누락');
    if(manifest.gameAuxOwners===true&&manifest.gameAuxWire!==true)throw new Error('C++ 별도 소유자의 송신 선언 누락');
    if(manifest.sessionEvent===true&&manifest.gameAuxOwners!==true)throw new Error('C++ Session 사건의 별도 소유자 선언 누락');
    if(manifest.gameplayGlobals===true&&manifest.clientGlobals!==true)throw new Error('C++ Gameplay의 같은 Client 전역 선언 누락');
    if(manifest.chunkMap===true&&manifest.surfaceLists!==true)throw new Error('C++ 청크의 같은 표면 목록 선언 누락');
    if(manifest.productionDeck===true&&manifest.chunkMap!==true)throw new Error('C++ 생산 Deck의 같은 청크 선언 누락');
    if(manifest.surfaceLists===true&&manifest.connectionRegistry!==true)throw new Error('C++ 표면 목록의 같은 Registry 선언 누락');
    if(manifest.connectionRegistry===true&&manifest.localState!==true)throw new Error('C++ 연결 Registry의 같은 State 선언 누락');
    if(manifest.localState===true&&manifest.surfaceSpatial!==true)throw new Error('C++ State의 같은 공간 선언 누락');
    if(manifest.surfaceSpatial===true&&manifest.surfaceTypes!==true)throw new Error('C++ 공간의 같은 TYPE 선언 누락');
    if(manifest.surfaceTypes===true&&manifest.gameplayOwners!==true)throw new Error('C++ TYPE의 같은 Gameplay 하위 owner 선언 누락');
    if(manifest.gameplayOwners===true&&manifest.gameplayGlobals!==true)throw new Error('C++ Gameplay 하위 owner의 같은 Gameplay 선언 누락');
    const read=name=>{const bytes=fs.readFileSync(path.join(folder,name));if(replayInputHash(bytes)!==manifest.files[name])throw new Error('C++ 소켓 입력 파일 해시 불일치:'+name);return bytes;}; // 내부에서 정한 단일 파일명만 열고 해시부터 검증한다.
    const actions=JSON.parse(read('actions.json').toString('utf8'));
    const clients=replay.clients.map(client=>{ // 각 역할의 전체 입력과 소켓 기록을 같은 실제 프레임에 묶는다.
        const {role,timeTape,frameTable}=client,bytes=gunzipSync(read(role+'.sockets.tsv.gz')),raw=manifest.raw?.[role]?.['sockets.tsv'],origin=manifest.origins?.[role];
        if(!raw||bytes.length!==raw.bytes||replayInputHash(bytes)!==raw.sha256||!origin||!Number.isSafeInteger(origin.bytes)||origin.bytes<1||!/^[0-9a-f]{64}$/u.test(origin.sha256))throw new Error('C++ 소켓 입력 원시 출처/해시 불일치');
        for(const [name,data] of [['time.dat',timeTape],['frames.tsv',Buffer.from(gunzipSync(read(role+'.frames.tsv.gz')))]] ){const expected=manifest.raw[role][name];if(data.length!==expected?.bytes||replayInputHash(data)!==expected.sha256)throw new Error('C++ 소켓 입력 시각/프레임 원시 해시 불일치');} // 압축 앞 원문도 독립 검증한다.
        const startupFortName=role+'.startup.fort',startupFort=Object.hasOwn(manifest.files,startupFortName)?read(startupFortName):null; const startupOptionsName=role+'.startup.options.cfg',startupOptions=Object.hasOwn(manifest.files,startupOptionsName)?read(startupOptionsName):null; // 두 번째 실행의 시작 Fort 원문이며 없으면 첫 실행(빈 사용자 폴더)이다.
        // 재접속의 두 번째 프로세스는 앞선 원격이 남긴 복구 저장으로 시작한다. 다른 역할에는 이 원문이 없다. (2026-12-23 EL-9-85)
        const startupState=['state.dat','state.dat.lan'].map(name=>Object.hasOwn(manifest.files,role+'.startup.'+name)?read(role+'.startup.'+name):null);
        if(startupState.some(Boolean)!==(role==='remote2')||Boolean(startupState[0])!==Boolean(startupState[1]))throw new Error('C++ 재접속 시작 복구 저장 원문 오류');
        const startupName=role+'.startup.json',startup=Object.hasOwn(manifest.files,startupName)?parseCppStartupConfig(read(startupName).toString('utf8'),name=>read(role+'.'+name)):null;
        if(manifest.capture!=='E2226'&&!startup)throw new Error('C++ 새 소켓 입력의 부팅 원문 누락');
        if(startup&&(Number(startup.values.registeredSubId)!==0x610001+client.owner-1||Number(startup.values.lanLobbyPort)!==replay.result.ports[0]||Number(startup.values.gameServerPort)!==replay.result.ports[client.owner]||startup.values.lastMultiplayerFort!==['SceneHost','ScenePeer','SceneRemote'][client.owner-1]))throw new Error('C++ 부팅 입력과 같은 역할/포트 불일치');
        if(Object.hasOwn(manifest.files,role+'.crt-clock.tsv.gz')!==(manifest.crtClock===true))throw new Error('C++ CRT clock 선언/원문 존재 불일치');
        let crtClock=null; // 기존 실행에 없는 외부 값을 새로 합성하지 않는다.
        if(manifest.crtClock===true){const raw=gunzipSync(read(role+'.crt-clock.tsv.gz')),expected=manifest.raw[role]['crt-clock.tsv'];if(raw.length!==expected?.bytes||replayInputHash(raw)!==expected.sha256)throw new Error('C++ CRT clock 원시 해시 불일치');crtClock=parseCppCrtClockTable(raw,{timeTape,frameTable});}
        // 재접속의 두 번째 원격(remote2)은 새 State를 할당하지 않아 원문이 없다. 선언한 그 역할만 부재를 허용한다. (2026-12-23 WB04-E2945, EL-9-81)
        const absent=manifest.stateAllocationAbsent??[];
        if(!Array.isArray(absent)||absent.some(name=>name!=='remote2')||absent.length&&(manifest.stateAllocation!==true||manifest.reconnect!==true))throw new Error('C++ State 할당 부재 선언 오류');
        const recorded=manifest.stateAllocation===true&&!absent.includes(role); // 이 역할에 원문이 있어야 하는지다.
        if(Object.hasOwn(manifest.files,role+'.state-allocation.tsv.gz')!==recorded||manifest.stateAllocation===true&&manifest.crtClock!==true)throw new Error('C++ State 할당 선언/원문 존재 불일치');
        let stateAllocation=null; // 옛 실행에 없는 할당 입력을 결과 파일에서 생성하지 않는다.
        if(recorded){const raw=gunzipSync(read(role+'.state-allocation.tsv.gz')),expected=manifest.raw[role]['state-allocation.tsv'];if(raw.length!==expected?.bytes||replayInputHash(raw)!==expected.sha256)throw new Error('C++ State 할당 원시 해시 불일치');stateAllocation=parseCppStateAllocationTable(raw,{timeTape,frameTable});}
        if(Object.hasOwn(manifest.files,role+'.sp-allocation.tsv.gz')!==(manifest.spAllocation===true))throw new Error('C++ SP 할당 선언/원문 존재 불일치');
        let spAllocation=null; // 실제 관측하지 않은 옛 실행에는 할당 입력을 합성하지 않는다.
        if(manifest.spAllocation===true){const raw=gunzipSync(read(role+'.sp-allocation.tsv.gz')),expected=manifest.raw[role]['sp-allocation.tsv'];if(raw.length!==expected?.bytes||replayInputHash(raw)!==expected.sha256)throw new Error('C++ SP 할당 원시 해시 불일치');spAllocation=parseCppSpAllocation(raw.toString('utf8'),timeTape);}
        if(Object.hasOwn(manifest.files,role+'.income-allocation.tsv.gz')!==(manifest.incomeAllocation===true))throw new Error('C++ 수입 할당 선언/원문 존재 불일치');
        let incomeAllocation=null; // 관측이 없었던 실행은 호출 0과 구별한다.
        if(manifest.incomeAllocation===true){const raw=gunzipSync(read(role+'.income-allocation.tsv.gz')),expected=manifest.raw[role]['income-allocation.tsv'];if(raw.length!==expected?.bytes||replayInputHash(raw)!==expected.sha256)throw new Error('C++ 수입 할당 원시 해시 불일치');incomeAllocation=parseCppIncomeAllocationTable(raw,{timeTape,frameTable});}
        if(Object.hasOwn(manifest.files,role+'.deadlines.tsv.gz')!==(manifest.deadlines===true))throw new Error('C++ 기한 관측 선언/원문 존재 불일치');
        let deadlines=null; // 실제 관측이 없는 옛 실행에 새 기한을 합성하지 않는다.
        if(manifest.deadlines===true){const raw=gunzipSync(read(role+'.deadlines.tsv.gz')),expected=manifest.raw[role]['deadlines.tsv'];if(raw.length!==expected?.bytes||replayInputHash(raw)!==expected.sha256)throw new Error('C++ 기한 관측 원시 해시 불일치');deadlines=parseCppFrameDeadlines(raw.toString('utf8'),frameTable);}
        let clientGlobals=null,gameplayGlobals=null,gameplayOwners=null,surfaceTypes=null,surfaceSpatial=null,localState=null,connectionRegistry=null,surfaceLists=null,chunkMap=null,productionDeck=null; // 옛 실행에 없는 전역을 다른 실행에서 가져오지 않는다.
        // 두 Session 시점마다 실제 파일과 같은 응답에서 기록한 해시 선언을 함께 검증한다.
        for(const label of client.labels){
            const chunkName=role+'.'+label+'.chunk-map.tsv.gz',chunkExpected=replay.result.clients.find(value=>value.role===role)[label].chunkMap; // 같은 요청의 청크다.
            if(Object.hasOwn(manifest.files,chunkName)!==(manifest.chunkMap===true)||Boolean(chunkExpected)!==(manifest.chunkMap===true))throw new Error('C++ 청크 선언/원문 존재 불일치');
            let chunkRaw=Buffer.alloc(0); // 기존 실행은 새 자료를 합성하지 않는다.
            if(manifest.chunkMap===true){
                chunkRaw=gunzipSync(read(chunkName));
                if(chunkRaw.length!==chunkExpected.bytes||replayInputHash(chunkRaw)!==chunkExpected.sha256)throw new Error('C++ 청크 원시 해시 불일치');
                const text=chunkRaw.toString('utf8');chunkMap??={};chunkMap[label]={text,data:parseCppChunkMap(text)};
            }
            const deckName=role+'.'+label+'.production-deck.tsv.gz',deckExpected=replay.result.clients.find(value=>value.role===role)[label].productionDeck; // 같은 요청 끝의 생산 Deck이다.
            if(Object.hasOwn(manifest.files,deckName)!==(manifest.productionDeck===true)||Boolean(deckExpected)!==(manifest.productionDeck===true))throw new Error('C++ 생산 Deck 선언/원문 존재 불일치');
            let deckRaw=Buffer.alloc(0); // 기존 실행은 새 자료를 합성하지 않는다.
            if(manifest.productionDeck===true){
                deckRaw=gunzipSync(read(deckName));
                if(deckRaw.length!==deckExpected.bytes||replayInputHash(deckRaw)!==deckExpected.sha256)throw new Error('C++ 생산 Deck 원시 해시 불일치');
                const text=deckRaw.toString('utf8');productionDeck??={};productionDeck[label]={text,data:parseCppProductionDeck(text)};
            }
            const listsName=role+'.'+label+'.surface-lists.tsv.gz',listsExpected=replay.result.clients.find(value=>value.role===role)[label].surfaceLists; // 같은 요청의 실제 목록이다.
            if(Object.hasOwn(manifest.files,listsName)!==(manifest.surfaceLists===true)||Boolean(listsExpected)!==(manifest.surfaceLists===true))throw new Error('C++ 표면 목록 선언/원문 존재 불일치');
            let listsRaw=Buffer.alloc(0); // 관측하지 않은 이전 수집에 원문을 만들지 않는다.
            if(manifest.surfaceLists===true){
                listsRaw=gunzipSync(read(listsName));
                if(listsRaw.length!==listsExpected.bytes||replayInputHash(listsRaw)!==listsExpected.sha256)throw new Error('C++ 표면 목록 원시 해시 불일치');
                const text=listsRaw.toString('utf8');surfaceLists??={};surfaceLists[label]={text,data:parseCppSurfaceLists(text)};
            }
            const registryName=role+'.'+label+'.connection-registry.tsv.gz',registryExpected=replay.result.clients.find(value=>value.role===role)[label].connectionRegistry; // 같은 요청의 실제 Registry다.
            if(Object.hasOwn(manifest.files,registryName)!==(manifest.connectionRegistry===true)||Boolean(registryExpected)!==(manifest.connectionRegistry===true))throw new Error('C++ 연결 Registry 선언/원문 존재 불일치');
            let registryRaw=Buffer.alloc(0),registryRows=null; // 관측하지 않은 과거 실행에 합성하지 않는다.
            if(manifest.connectionRegistry===true){
                registryRaw=gunzipSync(read(registryName));
                if(registryRaw.length!==registryExpected.bytes||replayInputHash(registryRaw)!==registryExpected.sha256)throw new Error('C++ 연결 Registry 원시 해시 불일치');
                registryRows=parseCppConnectionRegistry(registryRaw.toString('utf8'));connectionRegistry??={};connectionRegistry[label]={text:registryRaw.toString('utf8'),data:registryRows};
            }
            const localName=role+'.'+label+'.local-state.tsv.gz',localExpected=replay.result.clients.find(value=>value.role===role)[label].localState; // 같은 요청의 실제 State다.
            if(Object.hasOwn(manifest.files,localName)!==(manifest.localState===true)||Boolean(localExpected)!==(manifest.localState===true))throw new Error('C++ State 선언/원문 존재 불일치');
            let localRaw=Buffer.alloc(0); // 기존 수집에 State를 합성하지 않는다.
            if(manifest.localState===true){
                localRaw=gunzipSync(read(localName));
                if(localRaw.length!==localExpected.bytes||replayInputHash(localRaw)!==localExpected.sha256)throw new Error('C++ State 원시 해시 불일치');
                const localRows=parseCppLocalState(localRaw.toString('utf8'));
                if(registryRows&&localRows[11][31]!==registryRows[4][2])throw new Error('C++ 같은 요청 State/Registry 동기화 토큰 불일치');
                localState??={};localState[label]={text:localRaw.toString('utf8'),data:localRows};
            }
            const spatialName=role+'.'+label+'.surface-spatial.tsv.gz',spatialExpected=replay.result.clients.find(value=>value.role===role)[label].surfaceSpatial; // 같은 요청 끝의 실제 공간 물리다.
            if(Object.hasOwn(manifest.files,spatialName)!==(manifest.surfaceSpatial===true)||Boolean(spatialExpected)!==(manifest.surfaceSpatial===true))throw new Error('C++ 공간 선언/원문 존재 불일치');
            let spatialRaw=Buffer.alloc(0); // 이전 수집에는 공간 관측을 합성하지 않는다.
            if(manifest.surfaceSpatial===true){
                spatialRaw=gunzipSync(read(spatialName));
                if(spatialRaw.length!==spatialExpected.bytes||replayInputHash(spatialRaw)!==spatialExpected.sha256)throw new Error('C++ 공간 원시 해시 불일치');
                const spatialText=spatialRaw.toString('utf8'); // 큰 ASCII 원문은 한 번만 문자열로 만든다.
                surfaceSpatial??={};surfaceSpatial[label]={text:spatialText,data:parseCppSurfaceSpatial(spatialText)};
            }
            const surfaceName=role+'.'+label+'.surface-types.tsv.gz',surfaceExpected=replay.result.clients.find(value=>value.role===role)[label].surfaceTypes; // 같은 요청 끝의 실제 TYPE 표다.
            if(Object.hasOwn(manifest.files,surfaceName)!==(manifest.surfaceTypes===true)||Boolean(surfaceExpected)!==(manifest.surfaceTypes===true))throw new Error('C++ TYPE 선언/원문 존재 불일치');
            let surfaceRaw=Buffer.alloc(0); // 이전 수집에는 TYPE을 합성하지 않는다.
            if(manifest.surfaceTypes===true){
                surfaceRaw=gunzipSync(read(surfaceName));
                if(surfaceRaw.length!==surfaceExpected.bytes||replayInputHash(surfaceRaw)!==surfaceExpected.sha256)throw new Error('C++ TYPE 원시 해시 불일치');
                surfaceTypes??={};surfaceTypes[label]={text:surfaceRaw.toString('utf8'),data:parseCppSurfaceTypes(surfaceRaw.toString('utf8'))};
            }
            const ownersName=role+'.'+label+'.gameplay-owners.tsv.gz',ownersExpected=replay.result.clients.find(value=>value.role===role)[label].gameplayOwners; // 같은 요청에서 분리한 실제 하위 owner 꼬리다.
            if(Object.hasOwn(manifest.files,ownersName)!==(manifest.gameplayOwners===true)||Boolean(ownersExpected)!==(manifest.gameplayOwners===true))throw new Error('C++ Gameplay 하위 owner 선언/원문 존재 불일치');
            let gameplayOwnersRaw=Buffer.alloc(0); // 이전 실행에 없는 하위 전역은 합성하지 않는다.
            if(manifest.gameplayOwners===true){
                gameplayOwnersRaw=gunzipSync(read(ownersName));
                if(gameplayOwnersRaw.length!==ownersExpected.bytes||replayInputHash(gameplayOwnersRaw)!==ownersExpected.sha256)throw new Error('C++ Gameplay 하위 owner 원시 해시 불일치');
                gameplayOwners??={};gameplayOwners[label]={text:gameplayOwnersRaw.toString('utf8'),data:parseCppGameplayOwners(gameplayOwnersRaw.toString('utf8'))};
            }
            const gameplayName=role+'.'+label+'.gameplay.tsv.gz',gameplayExpected=replay.result.clients.find(value=>value.role===role)[label].gameplayGlobals; // 같은 역할/요청의 새 sidecar 출처다.
            if(Object.hasOwn(manifest.files,gameplayName)!==(manifest.gameplayGlobals===true)||Boolean(gameplayExpected)!==(manifest.gameplayGlobals===true))throw new Error('C++ Gameplay 선언/원문 존재 불일치');
            let gameplayRaw=Buffer.alloc(0); // 관측하지 않은 실행은 기존 결합 해시를 그대로 검사한다.
            if(manifest.gameplayGlobals===true){
                gameplayRaw=gunzipSync(read(gameplayName));
                if(gameplayRaw.length!==gameplayExpected.bytes||replayInputHash(gameplayRaw)!==gameplayExpected.sha256)throw new Error('C++ Gameplay 원시 해시 불일치');
                gameplayGlobals??={};gameplayGlobals[label]={text:gameplayRaw.toString('utf8'),data:parseCppGameplayGlobals(gameplayRaw.toString('utf8'))};
            }
            const name=role+'.'+label+'.globals.tsv.gz',expected=replay.result.clients.find(value=>value.role===role)[label].clientGlobals; // 같은 역할/시점의 출처다.
            if(Object.hasOwn(manifest.files,name)!==(manifest.clientGlobals===true)||Boolean(expected)!==(manifest.clientGlobals===true))throw new Error('C++ Client 전역 선언/원문 존재 불일치');
            if(manifest.clientGlobals===true){
                const raw=gunzipSync(read(name)); // 압축 파일 해시와 원문 해시를 모두 검사한다.
                if(raw.length!==expected.bytes||replayInputHash(raw)!==expected.sha256)throw new Error('C++ Client 전역 원시 해시 불일치');
                const request=manifest.clientGlobalsRequests?.[role]?.[label]; // 패커가 원래 MCP 응답과 대조한 결합 해시다.
                if(!Number.isSafeInteger(request?.requestId)||request.requestId<1||replayInputHash(Buffer.concat([Buffer.from(client.snapshots[label].text,'utf8'),raw,gameplayRaw,gameplayOwnersRaw,surfaceRaw,spatialRaw,localRaw,registryRaw,listsRaw,chunkRaw,deckRaw]))!==request.sha256)throw new Error('C++ Client 전역의 동일 MCP 응답 불일치');
                const data=parseCppClientGlobals(raw.toString('utf8'));if(Object.hasOwn(data,'gameAux')!==(manifest.gameAux===true)||Object.hasOwn(data,'missionSettings')!==(manifest.gameAuxArrays===true)||Object.hasOwn(data,'transmissionBuffer')!==(manifest.gameAuxWire===true)||Object.hasOwn(data,'ownerValues')!==(manifest.gameAuxOwners===true))throw new Error('C++ GameAux 선언/원문 존재 불일치'); // 같은 실제 요청의 판번호를 선언과 함께 검증한다.
                if(Object.hasOwn(data,'sessionEvent')!==(manifest.sessionEvent===true))throw new Error('C++ Session 사건 선언/원문 존재 불일치');
                clientGlobals??={};clientGlobals[label]={text:raw.toString('utf8'),data};
            }
        }
        return{...client,startupFort,startupOptions,startupState,crtClock,stateAllocation,spAllocation,incomeAllocation,deadlines,clientGlobals,gameplayGlobals,gameplayOwners,surfaceTypes,surfaceSpatial,localState,connectionRegistry,surfaceLists,chunkMap,productionDeck,socketTable:parseCppSocketTable(bytes.toString('utf8'),{frames:frameTable,time:timeTape}),actions:parseCppLanActions(JSON.stringify(actions[role]),role),startup};
    });
    return{...replay,clients};
}
