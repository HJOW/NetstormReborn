// 독립 C++ 프로브와 같은 명시 입력이며 관측 결과를 기대값으로 대입하지 않는다.
// 원시 단정도 입력을 JS의 실제 숫자 필드에 넣는다.
function float(bits) { const data=new DataView(new ArrayBuffer(4));data.setUint32(0,bits,true);return data.getFloat32(0,true); }
// 같은 장기 owner의 각 실제 필드만 변경하며 게임 동작은 호출하지 않는다.
export function applyGameplayOwnersInput(g) {
    const d=g.cursor,l=g.cursorGlobals().lifecycle(),p=g.cursorGlobals().placement(),camera=g.camera(); // 실제 데이터 주소다.
    // gameplayPlayer의 같은 논리 필드에 입력을 쓴다.
    g.player.playerKnown=0x45670001;
    g.player.battleOwner=0x45670002;
    g.player.templateOwner=0x45670003;
    g.player.playerType=0x45670004;
    g.player.special=0x45670005;
    g.specialAuxiliary=0x45670006;
    // gameplayPlayerFlags의 같은 논리 필드에 입력을 쓴다.
    g.player.fortMode=true;
    // gameplayCursorDrop의 같은 논리 필드에 입력을 쓴다.
    d.lockDepth=0x45670008;
    d.legal=0x45670009;
    d.type=0x4567000a;
    d.argument=0x4567000b;
    d.direction=0x4567000c;
    d.inputFlags=0x4567000d;
    d.costFlags=0x4567000e;
    d.preview=0x4567000f;
    d.x=float(0x3f800010);
    d.y=float(0x80000000);
    d.recording=0x45670012;
    d.battle=0x45670013;
    d.blocked=0x45670014;
    d.localPlayer=0x45670015;
    d.screenX=0x81230016 | 0;
    d.screenY=0x81230017 | 0;
    d.cursorWidth=0x81230018 | 0;
    // gameplayCursorTokens의 같은 논리 필드에 입력을 쓴다.
    // gameplayCursorLife의 같은 논리 필드에 입력을 쓴다.
    l.abstractType=0x4567001c;
    l.directionArgument=0x4567001d;
    l.previewCount=0x8123001e | 0;
    l.warningFont=0x4567001f;
    l.costFont=0x45670020;
    l.costType=0x45670021;
    l.teleportBlocked=0x45670022;
    l.warningWidth=0x81230023 | 0;
    l.warningHeight=0x81230024 | 0;
    l.costTextWidth=0x81230025 | 0;
    l.costHeight=0x81230026 | 0;
    l.costHotspotX=0x81230027 | 0;
    l.costHotspotY=0x81230028 | 0;
    l.imageHeight=0x81230029 | 0;
    g.cursorGlobals().snapToGrid().value=0x4567002b;
    g.cursorGlobals().rotationMode().value=0x4567002c;
    // gameplayCursorLifeFlags의 같은 논리 필드에 입력을 쓴다.
    // gameplayCursorPreviews의 같은 논리 필드에 입력을 쓴다.
    l.previews[0]=0x45670030;
    l.previews[1]=0x45670031;
    l.previews[2]=0x45670032;
    l.previews[3]=0x45670033;
    l.previews[4]=0x45670034;
    l.previews[5]=0x45670035;
    l.previews[6]=0x45670036;
    l.previews[7]=0x45670037;
    l.previews[8]=0x45670038;
    l.previews[9]=0x45670039;
    l.previews[10]=0x4567003a;
    l.previews[11]=0x4567003b;
    l.previews[12]=0x4567003c;
    l.previews[13]=0x4567003d;
    l.previews[14]=0x4567003e;
    l.previews[15]=0x4567003f;
    l.previews[16]=0x45670040;
    l.previews[17]=0x45670041;
    l.previews[18]=0x45670042;
    l.previews[19]=0x45670043;
    l.previews[20]=0x45670044;
    l.previews[21]=0x45670045;
    l.previews[22]=0x45670046;
    l.previews[23]=0x45670047;
    l.previews[24]=0x45670048;
    l.previews[25]=0x45670049;
    l.previews[26]=0x4567004a;
    l.previews[27]=0x4567004b;
    l.previews[28]=0x4567004c;
    l.previews[29]=0x4567004d;
    // gameplayWarningContext의 같은 논리 필드에 입력을 쓴다.
    l.warningContext[0]=0x4567004e;
    l.warningContext[1]=0x4567004f;
    l.warningContext[2]=0x45670050;
    l.warningContext[3]=0x45670051;
    l.warningContext[4]=0x45670052;
    l.warningContext[5]=0x45670053;
    l.warningContext[6]=0x45670054;
    l.warningContext[7]=0x45670055;
    // gameplayCostContext의 같은 논리 필드에 입력을 쓴다.
    l.costContext[0]=0x45670056;
    l.costContext[1]=0x45670057;
    l.costContext[2]=0x45670058;
    l.costContext[3]=0x45670059;
    l.costContext[4]=0x4567005a;
    l.costContext[5]=0x4567005b;
    l.costContext[6]=0x4567005c;
    l.costContext[7]=0x4567005d;
    // gameplayWarningWidths의 같은 논리 필드에 입력을 쓴다.
    l.warningWidths[0]=0x8123005e | 0;
    l.warningWidths[1]=0x8123005f | 0;
    l.warningWidths[2]=0x81230060 | 0;
    l.warningWidths[3]=0x81230061 | 0;
    l.warningWidths[4]=0x81230062 | 0;
    // gameplayWarningHeights의 같은 논리 필드에 입력을 쓴다.
    l.warningHeights[0]=0x81230063 | 0;
    l.warningHeights[1]=0x81230064 | 0;
    l.warningHeights[2]=0x81230065 | 0;
    l.warningHeights[3]=0x81230066 | 0;
    l.warningHeights[4]=0x81230067 | 0;
    // gameplayCursorPlacement의 같은 논리 필드에 입력을 쓴다.
    p.placementFlags=0x45670068;
    p.placementAllowed=0x45670069;
    p.descriptionAllowed=0x4567006a;
    p.spaceAllowed=0x4567006b;
    p.sourceAllowed=0x4567006c;
    p.obstruction=0x4567006d;
    p.acceptEvent=0x4567006e;
    p.labelSpacing=0x4567006f;
    p.hotspotX=0x81230070 | 0;
    p.hotspotY=0x81230071 | 0;
    p.imageWidth=0x81230072 | 0;
    p.imageHeight=0x81230073 | 0;
    p.screenOrigin.x=0x81230074 | 0;
    p.screenOrigin.y=0x81230075 | 0;
    // gameplayCursorBounds의 같은 논리 필드에 입력을 쓴다.
    p.bounds[0]=0x81230078 | 0;
    p.bounds[1]=0x81230079 | 0;
    p.bounds[2]=0x8123007a | 0;
    p.bounds[3]=0x8123007b | 0;
    // gameplayCursorCameraBinding의 같은 논리 필드에 입력을 쓴다.
    // gameplaySelection의 같은 논리 필드에 입력을 쓴다.
    g.selection.writeDword('Enabled',0x8123007e);
    g.selection.writeDword('Mode',0x8123007f);
    g.selection.writeDword('Selected',0x81230080);
    g.selection.writeDword('MouseType',0x81230081);
    g.selection.writeDword('MouseX',0x81230082);
    g.selection.writeDword('MouseY',0x81230083);
    g.selection.writeDword('RememberedX',0x81230084);
    g.selection.writeDword('RememberedY',0x81230085);
    g.selection.writeDword('MultipleCount',0x81230086);
    g.selection.writeDword('PriestSelections',0x81230087);
    // gameplayFinder의 같은 논리 필드에 입력을 쓴다.
    g.finder.containedType=0x45670088;
    // gameplayFinderAuthority의 같은 논리 필드에 입력을 쓴다.
    g.finder.boss=true;
    // gameplayWorld의 같은 논리 필드에 입력을 쓴다.
    g.world.mySubscriber=0x4567008e;
    g.world.loginSubscriber=0x4567008f;
    g.world.editor=0x45670090;
    // gameplayWorldFlags의 같은 논리 필드에 입력을 쓴다.
    g.world.missionPost=true;
    // gameplayEnergy의 같은 논리 필드에 입력을 쓴다.
    g.energy.radiusSquared=float(0x3f800093);
    g.energy.editor=0x45670094;
    g.energy.special=0x45670095;
    g.energy.mission=0x45670096;
    g.energy.userCheat=0x45670097;
    g.energy.ignore=0x45670098;
    g.energy.allied=0x45670099;
    // gameplayCameraTarget의 같은 논리 필드에 입력을 쓴다.
    camera.target().limits[0]=0x8123009a | 0;
    camera.target().limits[1]=0x8123009b | 0;
    camera.target().pixels[0]=0x8123009c | 0;
    camera.target().pixels[1]=0x8123009d | 0;
    camera.target().zoom=0x8123009e | 0;
    // gameplayCameraDenominator의 같은 논리 필드에 입력을 쓴다.
    camera.denominator().defaultValue=0x8123009f | 0;
    camera.denominator().current=0x812300a0 | 0;
    // gameplayCameraHistory의 같은 논리 필드에 입력을 쓴다.
    camera.constructionHistory().index=0x456700a1;
    camera.constructionHistory().points[0].x=float(0x3f8000a2);
    camera.constructionHistory().points[0].y=float(0x3f8000a3);
    camera.constructionHistory().points[1].x=float(0x3f8000a4);
    camera.constructionHistory().points[1].y=float(0x3f8000a5);
    camera.constructionHistory().points[2].x=float(0x3f8000a6);
    camera.constructionHistory().points[2].y=float(0x3f8000a7);
    camera.constructionHistory().points[3].x=float(0x3f8000a8);
    camera.constructionHistory().points[3].y=float(0x3f8000a9);
    camera.constructionHistory().points[4].x=float(0x3f8000aa);
    camera.constructionHistory().points[4].y=float(0x3f8000ab);
    // gameplaySavedCamera의 같은 논리 필드에 입력을 쓴다.
    camera.savedPositions().bits[0]=0x3f8000ac;
    camera.savedPositions().bits[1]=0x3f8000ad;
    camera.savedPositions().bits[2]=0x3f8000ae;
    camera.savedPositions().bits[3]=0x3f8000af;
    camera.savedPositions().bits[4]=0x3f8000b0;
    camera.savedPositions().bits[5]=0x3f8000b1;
    camera.savedPositions().bits[6]=0x3f8000b2;
    camera.savedPositions().bits[7]=0x3f8000b3;
    camera.savedPositions().bits[8]=0x3f8000b4;
    camera.savedPositions().bits[9]=0x3f8000b5;
    camera.savedPositions().bits[10]=0x3f8000b6;
    camera.savedPositions().bits[11]=0x3f8000b7;
    camera.savedPositions().bits[12]=0x3f8000b8;
    camera.savedPositions().bits[13]=0x3f8000b9;
    camera.savedPositions().bits[14]=0x3f8000ba;
    camera.savedPositions().bits[15]=0x3f8000bb;
    camera.savedPositions().bits[16]=0x3f8000bc;
    camera.savedPositions().bits[17]=0x3f8000bd;
    camera.savedPositions().bits[18]=0x3f8000be;
    camera.savedPositions().bits[19]=0x3f8000bf;
    // gameplaySidDiagnostics의 같은 논리 필드에 입력을 쓴다.
    g.sidRobustDiagnostics().lastRobust=0x456700c0;
    g.sidRobustDiagnostics().type=0x456700c1;
    // gameplayAiDebug의 같은 논리 필드에 입력을 쓴다.
    g.aiDebug().checking().value=0x812300c2 | 0;
    g.aiDebug().word(0x52f3cc).value=0x456700c3;
    g.aiDebug().word(0x52f3d0).value=0x456700c4;
    g.aiDebug().word(0x52f3d4).value=0x456700c5;
    g.aiDebug().word(0x52f3d8).value=0x456700c6;
    g.aiDebug().word(0x52f3dc).value=0x456700c7;
    g.aiDebug().word(0x52f3e0).value=0x456700c8;
    g.aiDebug().word(0x52f3e4).value=0x456700c9;
    g.authority().boss=false;p.sharedScreenOrigin=new Int32Array(camera.snapshot().bytes.buffer,camera.snapshot().bytes.byteOffset+28,2);l.checking=null; // 실제 카메라/권한과 독립 진단 fallback이다.
    for(let index=0;index<16;index+=1) { // snapshot/Renderer는 별도 원시 저장소다.
        const value=0x81230100+index;camera.snapshot().data.setUint32(index*4,value,true);camera.rendererView().data.setUint32(index*4,value^0x12345678,true);
    }
    g.selection.writeDword('MultipleCount',2);for(let index=0;index<g.selection.multiple.length;index+=1) g.selection.multiple[index]=0x81230200+index; // 유효 count 밖 꼬리도 입력한다.
    l.costText='cost\t12\0tail\n';p.description='설명\t값\0끝\n';g.aiDebug().assertionDetail().value='상세\t\0끝\n'; // 원래 UTF-8 문자열의 입력이다.
}
