// 창 없는 C++ 상태 프로브와 같은 명시 입력을 실제 JS owner에 쓴다.
export function applyLocalStateInput(local,activity,random) {
    const blocks=local.blocks();
    for(let i=0;i<blocks.length;i+=1) for(let j=0;j<blocks[i].length;j+=1) blocks[i][j]=(0xa5000000+i*36+j)>>>0; // 모든 블록의 물리값을 구별한다.
    const packets=local.zonePackets(),first=packets.adopt(Uint8Array.from([0,9,255,10])),empty=packets.adopt(new Uint8Array()),stale=packets.adopt(Uint8Array.from([7]));packets.release(stale);
    blocks[0][32]=first;blocks[1][32]=first;blocks[2][32]=empty;blocks[3][32]=stale;blocks[4][32]=0; // 동일·빈 소유·해제·NULL 관계다.
    local.debugBurst().value=0x87000000; // 같은 현재 DWORD의 고유 입력이다.
    local.joinTestBattleCommand().value=0x87000001; // 같은 현재 DWORD의 고유 입력이다.
    local.viewMetaCommand().value=0x87000002; // 같은 현재 DWORD의 고유 입력이다.
    local.invalidTerritory().value=0x87000003|0; // 같은 현재 DWORD의 고유 입력이다.
    local.firstMenuPending().value=0x87000004; // 같은 현재 DWORD의 고유 입력이다.
    local.userUpdated().value=0x87000005; // 같은 현재 DWORD의 고유 입력이다.
    local.tellTips().value=0x87000006; // 같은 현재 DWORD의 고유 입력이다.
    local.tipNumber().value=0x87000007; // 같은 현재 DWORD의 고유 입력이다.
    local.introAvailable().value=0x87000008; // 같은 현재 DWORD의 고유 입력이다.
    local.autoDemo().value=0x87000009; // 같은 현재 DWORD의 고유 입력이다.
    local.zonePending().value=0x8700000a; // 같은 현재 DWORD의 고유 입력이다.
    local.sourceType().value=0x8700000b; // 같은 현재 DWORD의 고유 입력이다.
    local.begin().value=0x8700000c; // 같은 현재 DWORD의 고유 입력이다.
    local.centralCreated().value=0x8700000d; // 같은 현재 DWORD의 고유 입력이다.
    local.loginProgressSerial().value=0x8700000e; // 같은 현재 DWORD의 고유 입력이다.
    local.restoreOwner().value=0x8700000f; // 같은 현재 DWORD의 고유 입력이다.
    local.restoreSubscriber().value=0x87000010; // 같은 현재 DWORD의 고유 입력이다.
    local.noRestartSerial().value=0x87000011; // 같은 현재 DWORD의 고유 입력이다.
    local.scriptBreak().value=0x87000012; // 같은 현재 DWORD의 고유 입력이다.
    local.abortPending().value=0x87000013; // 같은 현재 DWORD의 고유 입력이다.
    local.stateAuxCC().value=0x87000014; // 같은 현재 DWORD의 고유 입력이다.
    local.metadataMode().value=0x87000015; // 같은 현재 DWORD의 고유 입력이다.
    local.metaConnected().value=0x87000016; // 같은 현재 DWORD의 고유 입력이다.
    local.connectionNotified().value=0x87000017; // 같은 현재 DWORD의 고유 입력이다.
    local.cachedPeerIndex().value=0x87000018; // 같은 현재 DWORD의 고유 입력이다.
    local.cachedPeerValue().value=0x87000019; // 같은 현재 DWORD의 고유 입력이다.
    local.cachedPeerFieldA4().value=0x8700001a; // 같은 현재 DWORD의 고유 입력이다.
    local.cachedPeerFieldA8().value=0x8700001b; // 같은 현재 DWORD의 고유 입력이다.
    local.hudModeCommand().value=0x8700001c; // 같은 현재 DWORD의 고유 입력이다.
    local.addIslandCommand().value=0x8700001d; // 같은 현재 DWORD의 고유 입력이다.
    local.synchronizationConnection().value=0x8700001e; // 같은 현재 DWORD의 고유 입력이다.
    local.synchronizationReplyMode().value=0x8700001f; // 같은 현재 DWORD의 고유 입력이다.
    local.gameTicks().value=0x87000020; // 같은 현재 DWORD의 고유 입력이다.
    local.cdPresent().value=0x87000021; // 같은 현재 DWORD의 고유 입력이다.
    local.metaRefresh().value=0x87000022; // 같은 현재 DWORD의 고유 입력이다.
    local.metaRebuild().value=0x87000023; // 같은 현재 DWORD의 고유 입력이다.
    local.metaCdPresent().value=0x87000024; // 같은 현재 DWORD의 고유 입력이다.
    local.metaPending().value=0x87000025; // 같은 현재 DWORD의 고유 입력이다.
    local.localServerToken().value=0x87000026; // 같은 현재 DWORD의 고유 입력이다.
    local.battleTerritory().value=0x87000027; // 같은 현재 DWORD의 고유 입력이다.
    local.metaFirstReset().value=0x87000028; // 같은 현재 DWORD의 고유 입력이다.
    local.savedGame().value=true;local.simulconnect().value=true;
    local.activityEnd().value=1.25;local.captureEnd().value=-2.5;local.connectEnd().value=3.75;local.loginEnd().value=-4.125;local.reconnectSaveEnd().value=5.5;local.localServerSearchEnd().value=6.25;local.localServerRetryEnd().value=-7.75;
    const monitor=local.monitorTime();monitor.initialized=0x87654321;monitor.deadline=-0;monitor.monitor=-12;monitor.alert=34;
    const ambient=local.ambientSound();ambient.kind=-56;ambient.forced=78;
    const clock=local.clockSamples();clock.latencyMilliseconds=0x80000001;clock.sent=0x80000002;clock.received=0x80000003;clock.next=12.25;
    for(let i=0;i<clock.samples.length;i+=1) for(let j=0;j<clock.samples[i].length;j+=1) clock.samples[i][j]=i*13+j*7; // 70개 실제 표본의 모든 BYTE를 채운다.
    local.zoneWords().set([0x12345678,0xabcdef01]);for(let i=0;i<local.playerNoMakeWarnings().length;i+=1) local.playerNoMakeWarnings()[i]=(0xf0000000+i)>>>0; // 255개 경고 값을 쓴다.
    for(let i=0;i<local.previousHandle().length;i+=1) local.previousHandle()[i]=i*3; // 64BYTE 이름 물리다.
    for(let i=0;i<local.testBattleAddress().length;i+=1) local.testBattleAddress()[i]=i*5; // 별도의 주소 물리다.
    for(let i=0;i<local.metaZoneRecords().length;i+=1) local.metaZoneRecords()[i]=i*11; // 51개 메타 기록을 보존한다.
    for(let i=0;i<activity.frames().length;i+=1) {activity.frames()[i]=(0x90000000+i)>>>0;activity.wallSeconds()[i]=(0xa0000000+i)>>>0;} // 서로 다른 활동 표다.
    activity.activeStamp().value=0xb0000001;activity.activeZoneWord().value=0xb0000002;activity.autoRestart().value=0xb0000003;activity.heartbeatEnd().value=-0;
    random.gameMode=0xc0000001;random.fortCoreSeed=0xc0000002;random.subscriberIdInitialized=0xc0000003;
}
