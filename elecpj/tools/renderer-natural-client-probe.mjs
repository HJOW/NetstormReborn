// 실제 제품 Netstorm의 Client/프레임만 빌리는 창 검사 어댑터다. 독립 Player/Core/성공 상태를 만들지 않는다.
// 사용: await createNaturalClientProbe(window.netstorm). 메타 장면 UI 본문이 선택되면 실패로 드러낸다.
export async function createNaturalClientProbe(app,{localConnections=false}={}) {
    const owner=app.platform.extensions.invoke('network.client',()=>{throw new Error('실제 제품 Client 준비 전');},app),client=owner.client(),before=app._clientPlayers.records().slice(),known=app._clientGameplay.player.playerKnown,server=app._clientGameplay.server().value,core=app._clientCoreData.current,refresh=app._clientLocal.metaRefresh().value,unsupported=()=>{throw new Error('자연 Client 검사에서 선택하지 않은 실제 메타 UI 본문');},ui=Object.fromEntries(['progress','request','processState','tell','refreshInfo','recreateHud','battleState','chatReceive'].map((name)=>[name,unsupported]));let runtime,firstTen=null;const connectionEvents=[],connectionErrors=[],pendingConnections=new Set(); // 실제 현재 상태가 아닌 검사 기록만 보관한다.
    if(localConnections){ui.progress=(text)=>connectionEvents.push({progress:text});ui.processState=()=>{const selected=app._clientLocal.state().current[0];connectionEvents.push({selected});const task=runtime.runLocalConnectionState(selected);pendingConnections.add(task);task.then(()=>pendingConnections.delete(task),(error)=>{pendingConnections.delete(task);connectionErrors.push(error.message);});return task;};} // 실제66h가 쓴 현재36에서 제품 접속 몸체로 이어간다.
    runtime=await owner.ensureMeta(ui);
    return{owner,runtime,
        // 선택한 실제36/38과 pending/오류만 조회한다. 성공 State를 새로 만들지 않는다.
        localConnectionStatus:()=>({events:connectionEvents.slice(),pending:pendingConnections.size,errors:connectionErrors.slice()}),
        // 같은 현재 앱 프레임을 실제 시각으로 capture하고 네트워크만 진행한다. World/AI를 대신 실행하지 않는다.
        pump:()=>{app._gameClock.captureFrame();runtime.pump();},
        // endpoint 입력만 전달하며 현재 Player/Core/phase/server를 성공 상태로 바꾸지 않는다.
        connect:async(port,challenge=false)=>{const result=await runtime.connect('127.0.0.1',port,challenge?1:0);if(!challenge)firstTen=runtime.sharedNetwork().tcp.connection(10);return result;},
        // 초기화/폐기와 같은 실물 정체성 및 원래 게임 상태의 보존만 조회한다.
        snapshot:()=>{const state=app._clientConnections.executionLedger().read(),ten=runtime.sharedNetwork().tcp.connection(10);return{refresh:(app._clientLocal.metaRefresh().value-refresh)>>>0,ten:runtime.sharedNetwork().tcp.isOpen(10),eleven:runtime.sharedNetwork().tcp.isOpen(11),tenUnreplaced:ten===null||ten===firstTen,connectionsCreated:state.count,connectionsClosed:state.nodes.filter((node)=>node.closed).length,playersSame:app._clientPlayers.records().every((byte,index)=>byte===before[index]),serverSame:app._clientGameplay.server().value===server,known,knownSame:app._clientGameplay.player.playerKnown===known,coreSame:app._clientCoreData.current===core,sameOwners:client.playerRecords()===app._clientPlayers&&client.coreDataGlobals()===app._clientCoreData&&client.localStateGlobals()===app._clientLocal&&client.connectionGlobals()===app._clientConnections&&client.nsInfoGlobals()===app._clientNsInfo&&runtime.options===app._clientGameplay.battleOptionsOwner()};},
    };
}
