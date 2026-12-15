// 실제 Gameplay 하위 owner만 만들며 게임/창/네트워크는 실행하지 않는다.
#include "client/ClientGameplayGlobals.h"
#include "lan-scene-oracle/observed-gameplay-owners.h"
#include <bit>
#include <iostream>
#include <type_traits>
namespace client=netstorm::client; // 프로브가 원문 공개 필드 열거형을 지칭하는 이름이다.
// UTF-8/NUL/개행을 포함한 입력 리터럴의 전체 바이트를 문자열에 보존한다.
template<std::size_t N> std::string Bytes(const char (&text)[N]) { return {text,N-1}; }
// 초기 물리 뒤 같은 실제 owner에 구별되는 명시 입력을 쓰며 기대 결과는 계산하지 않는다.
int main() {
    netstorm::client::ClientGameplayGlobals g; // 실제 장기 데이터만 소유한다.
    std::cout<<netstorm::observation::DumpObservedGameplayOwners(g);
    auto& d=g.cursor;auto& l=g.CursorGlobals().Lifecycle();auto& p=g.CursorGlobals().Placement();auto& camera=g.Camera(); // 같은 실제 쓰기 대상이다.
    // gameplayPlayer의 실제 저장소에 명시 입력을 쓴다.
    g.player.playerKnown=static_cast<std::remove_cvref_t<decltype(g.player.playerKnown)>>(0x45670001U);
    g.player.battleOwner=static_cast<std::remove_cvref_t<decltype(g.player.battleOwner)>>(0x45670002U);
    g.player.templateOwner=static_cast<std::remove_cvref_t<decltype(g.player.templateOwner)>>(0x45670003U);
    g.player.playerType=static_cast<std::remove_cvref_t<decltype(g.player.playerType)>>(0x45670004U);
    g.player.special=static_cast<std::remove_cvref_t<decltype(g.player.special)>>(0x45670005U);
    g.specialAuxiliary=static_cast<std::remove_cvref_t<decltype(g.specialAuxiliary)>>(0x45670006U);
    // gameplayPlayerFlags의 실제 저장소에 명시 입력을 쓴다.
    g.player.fortMode=true;
    // gameplayCursorDrop의 실제 저장소에 명시 입력을 쓴다.
    d.lockDepth=static_cast<std::remove_cvref_t<decltype(d.lockDepth)>>(0x45670008U);
    d.legal=static_cast<std::remove_cvref_t<decltype(d.legal)>>(0x45670009U);
    d.type=static_cast<std::remove_cvref_t<decltype(d.type)>>(0x4567000aU);
    d.argument=static_cast<std::remove_cvref_t<decltype(d.argument)>>(0x4567000bU);
    d.direction=static_cast<std::remove_cvref_t<decltype(d.direction)>>(0x4567000cU);
    d.inputFlags=static_cast<std::remove_cvref_t<decltype(d.inputFlags)>>(0x4567000dU);
    d.costFlags=static_cast<std::remove_cvref_t<decltype(d.costFlags)>>(0x4567000eU);
    d.preview=static_cast<std::remove_cvref_t<decltype(d.preview)>>(0x4567000fU);
    d.x=std::bit_cast<float>(0x3f800010U);
    d.y=std::bit_cast<float>(0x80000000U);
    d.recording=static_cast<std::remove_cvref_t<decltype(d.recording)>>(0x45670012U);
    d.battle=static_cast<std::remove_cvref_t<decltype(d.battle)>>(0x45670013U);
    d.blocked=static_cast<std::remove_cvref_t<decltype(d.blocked)>>(0x45670014U);
    d.localPlayer=static_cast<std::remove_cvref_t<decltype(d.localPlayer)>>(0x45670015U);
    d.screenX=static_cast<std::remove_cvref_t<decltype(d.screenX)>>(0x81230016U);
    d.screenY=static_cast<std::remove_cvref_t<decltype(d.screenY)>>(0x81230017U);
    d.cursorWidth=static_cast<std::remove_cvref_t<decltype(d.cursorWidth)>>(0x81230018U);
    // gameplayCursorTokens의 실제 저장소에 명시 입력을 쓴다.
    // gameplayCursorLife의 실제 저장소에 명시 입력을 쓴다.
    l.abstractType=static_cast<std::remove_cvref_t<decltype(l.abstractType)>>(0x4567001cU);
    l.directionArgument=static_cast<std::remove_cvref_t<decltype(l.directionArgument)>>(0x4567001dU);
    l.previewCount=static_cast<std::remove_cvref_t<decltype(l.previewCount)>>(0x8123001eU);
    l.warningFont=static_cast<std::remove_cvref_t<decltype(l.warningFont)>>(0x4567001fU);
    l.costFont=static_cast<std::remove_cvref_t<decltype(l.costFont)>>(0x45670020U);
    l.costType=static_cast<std::remove_cvref_t<decltype(l.costType)>>(0x45670021U);
    l.teleportBlocked=static_cast<std::remove_cvref_t<decltype(l.teleportBlocked)>>(0x45670022U);
    l.warningWidth=static_cast<std::remove_cvref_t<decltype(l.warningWidth)>>(0x81230023U);
    l.warningHeight=static_cast<std::remove_cvref_t<decltype(l.warningHeight)>>(0x81230024U);
    l.costTextWidth=static_cast<std::remove_cvref_t<decltype(l.costTextWidth)>>(0x81230025U);
    l.costHeight=static_cast<std::remove_cvref_t<decltype(l.costHeight)>>(0x81230026U);
    l.costHotspotX=static_cast<std::remove_cvref_t<decltype(l.costHotspotX)>>(0x81230027U);
    l.costHotspotY=static_cast<std::remove_cvref_t<decltype(l.costHotspotY)>>(0x81230028U);
    l.imageHeight=static_cast<std::remove_cvref_t<decltype(l.imageHeight)>>(0x81230029U);
    g.CursorGlobals().SnapToGrid()=static_cast<std::remove_cvref_t<decltype(g.CursorGlobals().SnapToGrid())>>(0x4567002bU);
    g.CursorGlobals().RotationMode()=static_cast<std::remove_cvref_t<decltype(g.CursorGlobals().RotationMode())>>(0x4567002cU);
    // gameplayCursorLifeFlags의 실제 저장소에 명시 입력을 쓴다.
    // gameplayCursorPreviews의 실제 저장소에 명시 입력을 쓴다.
    l.previews[0]=static_cast<std::remove_cvref_t<decltype(l.previews[0])>>(0x45670030U);
    l.previews[1]=static_cast<std::remove_cvref_t<decltype(l.previews[1])>>(0x45670031U);
    l.previews[2]=static_cast<std::remove_cvref_t<decltype(l.previews[2])>>(0x45670032U);
    l.previews[3]=static_cast<std::remove_cvref_t<decltype(l.previews[3])>>(0x45670033U);
    l.previews[4]=static_cast<std::remove_cvref_t<decltype(l.previews[4])>>(0x45670034U);
    l.previews[5]=static_cast<std::remove_cvref_t<decltype(l.previews[5])>>(0x45670035U);
    l.previews[6]=static_cast<std::remove_cvref_t<decltype(l.previews[6])>>(0x45670036U);
    l.previews[7]=static_cast<std::remove_cvref_t<decltype(l.previews[7])>>(0x45670037U);
    l.previews[8]=static_cast<std::remove_cvref_t<decltype(l.previews[8])>>(0x45670038U);
    l.previews[9]=static_cast<std::remove_cvref_t<decltype(l.previews[9])>>(0x45670039U);
    l.previews[10]=static_cast<std::remove_cvref_t<decltype(l.previews[10])>>(0x4567003aU);
    l.previews[11]=static_cast<std::remove_cvref_t<decltype(l.previews[11])>>(0x4567003bU);
    l.previews[12]=static_cast<std::remove_cvref_t<decltype(l.previews[12])>>(0x4567003cU);
    l.previews[13]=static_cast<std::remove_cvref_t<decltype(l.previews[13])>>(0x4567003dU);
    l.previews[14]=static_cast<std::remove_cvref_t<decltype(l.previews[14])>>(0x4567003eU);
    l.previews[15]=static_cast<std::remove_cvref_t<decltype(l.previews[15])>>(0x4567003fU);
    l.previews[16]=static_cast<std::remove_cvref_t<decltype(l.previews[16])>>(0x45670040U);
    l.previews[17]=static_cast<std::remove_cvref_t<decltype(l.previews[17])>>(0x45670041U);
    l.previews[18]=static_cast<std::remove_cvref_t<decltype(l.previews[18])>>(0x45670042U);
    l.previews[19]=static_cast<std::remove_cvref_t<decltype(l.previews[19])>>(0x45670043U);
    l.previews[20]=static_cast<std::remove_cvref_t<decltype(l.previews[20])>>(0x45670044U);
    l.previews[21]=static_cast<std::remove_cvref_t<decltype(l.previews[21])>>(0x45670045U);
    l.previews[22]=static_cast<std::remove_cvref_t<decltype(l.previews[22])>>(0x45670046U);
    l.previews[23]=static_cast<std::remove_cvref_t<decltype(l.previews[23])>>(0x45670047U);
    l.previews[24]=static_cast<std::remove_cvref_t<decltype(l.previews[24])>>(0x45670048U);
    l.previews[25]=static_cast<std::remove_cvref_t<decltype(l.previews[25])>>(0x45670049U);
    l.previews[26]=static_cast<std::remove_cvref_t<decltype(l.previews[26])>>(0x4567004aU);
    l.previews[27]=static_cast<std::remove_cvref_t<decltype(l.previews[27])>>(0x4567004bU);
    l.previews[28]=static_cast<std::remove_cvref_t<decltype(l.previews[28])>>(0x4567004cU);
    l.previews[29]=static_cast<std::remove_cvref_t<decltype(l.previews[29])>>(0x4567004dU);
    // gameplayWarningContext의 실제 저장소에 명시 입력을 쓴다.
    l.warningContext[0]=static_cast<std::remove_cvref_t<decltype(l.warningContext[0])>>(0x4567004eU);
    l.warningContext[1]=static_cast<std::remove_cvref_t<decltype(l.warningContext[1])>>(0x4567004fU);
    l.warningContext[2]=static_cast<std::remove_cvref_t<decltype(l.warningContext[2])>>(0x45670050U);
    l.warningContext[3]=static_cast<std::remove_cvref_t<decltype(l.warningContext[3])>>(0x45670051U);
    l.warningContext[4]=static_cast<std::remove_cvref_t<decltype(l.warningContext[4])>>(0x45670052U);
    l.warningContext[5]=static_cast<std::remove_cvref_t<decltype(l.warningContext[5])>>(0x45670053U);
    l.warningContext[6]=static_cast<std::remove_cvref_t<decltype(l.warningContext[6])>>(0x45670054U);
    l.warningContext[7]=static_cast<std::remove_cvref_t<decltype(l.warningContext[7])>>(0x45670055U);
    // gameplayCostContext의 실제 저장소에 명시 입력을 쓴다.
    l.costContext[0]=static_cast<std::remove_cvref_t<decltype(l.costContext[0])>>(0x45670056U);
    l.costContext[1]=static_cast<std::remove_cvref_t<decltype(l.costContext[1])>>(0x45670057U);
    l.costContext[2]=static_cast<std::remove_cvref_t<decltype(l.costContext[2])>>(0x45670058U);
    l.costContext[3]=static_cast<std::remove_cvref_t<decltype(l.costContext[3])>>(0x45670059U);
    l.costContext[4]=static_cast<std::remove_cvref_t<decltype(l.costContext[4])>>(0x4567005aU);
    l.costContext[5]=static_cast<std::remove_cvref_t<decltype(l.costContext[5])>>(0x4567005bU);
    l.costContext[6]=static_cast<std::remove_cvref_t<decltype(l.costContext[6])>>(0x4567005cU);
    l.costContext[7]=static_cast<std::remove_cvref_t<decltype(l.costContext[7])>>(0x4567005dU);
    // gameplayWarningWidths의 실제 저장소에 명시 입력을 쓴다.
    l.warningWidths[0]=static_cast<std::remove_cvref_t<decltype(l.warningWidths[0])>>(0x8123005eU);
    l.warningWidths[1]=static_cast<std::remove_cvref_t<decltype(l.warningWidths[1])>>(0x8123005fU);
    l.warningWidths[2]=static_cast<std::remove_cvref_t<decltype(l.warningWidths[2])>>(0x81230060U);
    l.warningWidths[3]=static_cast<std::remove_cvref_t<decltype(l.warningWidths[3])>>(0x81230061U);
    l.warningWidths[4]=static_cast<std::remove_cvref_t<decltype(l.warningWidths[4])>>(0x81230062U);
    // gameplayWarningHeights의 실제 저장소에 명시 입력을 쓴다.
    l.warningHeights[0]=static_cast<std::remove_cvref_t<decltype(l.warningHeights[0])>>(0x81230063U);
    l.warningHeights[1]=static_cast<std::remove_cvref_t<decltype(l.warningHeights[1])>>(0x81230064U);
    l.warningHeights[2]=static_cast<std::remove_cvref_t<decltype(l.warningHeights[2])>>(0x81230065U);
    l.warningHeights[3]=static_cast<std::remove_cvref_t<decltype(l.warningHeights[3])>>(0x81230066U);
    l.warningHeights[4]=static_cast<std::remove_cvref_t<decltype(l.warningHeights[4])>>(0x81230067U);
    // gameplayCursorPlacement의 실제 저장소에 명시 입력을 쓴다.
    p.placementFlags=static_cast<std::remove_cvref_t<decltype(p.placementFlags)>>(0x45670068U);
    p.placementAllowed=static_cast<std::remove_cvref_t<decltype(p.placementAllowed)>>(0x45670069U);
    p.descriptionAllowed=static_cast<std::remove_cvref_t<decltype(p.descriptionAllowed)>>(0x4567006aU);
    p.spaceAllowed=static_cast<std::remove_cvref_t<decltype(p.spaceAllowed)>>(0x4567006bU);
    p.sourceAllowed=static_cast<std::remove_cvref_t<decltype(p.sourceAllowed)>>(0x4567006cU);
    p.obstruction=static_cast<std::remove_cvref_t<decltype(p.obstruction)>>(0x4567006dU);
    p.acceptEvent=static_cast<std::remove_cvref_t<decltype(p.acceptEvent)>>(0x4567006eU);
    p.labelSpacing=static_cast<std::remove_cvref_t<decltype(p.labelSpacing)>>(0x4567006fU);
    p.hotspotX=static_cast<std::remove_cvref_t<decltype(p.hotspotX)>>(0x81230070U);
    p.hotspotY=static_cast<std::remove_cvref_t<decltype(p.hotspotY)>>(0x81230071U);
    p.imageWidth=static_cast<std::remove_cvref_t<decltype(p.imageWidth)>>(0x81230072U);
    p.imageHeight=static_cast<std::remove_cvref_t<decltype(p.imageHeight)>>(0x81230073U);
    p.screenOrigin.x=static_cast<std::remove_cvref_t<decltype(p.screenOrigin.x)>>(0x81230074U);
    p.screenOrigin.y=static_cast<std::remove_cvref_t<decltype(p.screenOrigin.y)>>(0x81230075U);
    // gameplayCursorBounds의 실제 저장소에 명시 입력을 쓴다.
    p.bounds[0]=static_cast<std::remove_cvref_t<decltype(p.bounds[0])>>(0x81230078U);
    p.bounds[1]=static_cast<std::remove_cvref_t<decltype(p.bounds[1])>>(0x81230079U);
    p.bounds[2]=static_cast<std::remove_cvref_t<decltype(p.bounds[2])>>(0x8123007aU);
    p.bounds[3]=static_cast<std::remove_cvref_t<decltype(p.bounds[3])>>(0x8123007bU);
    // gameplayCursorCameraBinding의 실제 저장소에 명시 입력을 쓴다.
    // gameplaySelection의 실제 저장소에 명시 입력을 쓴다.
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::Enabled,0x8123007eU);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::Mode,0x8123007fU);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::Selected,0x81230080U);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::MouseType,0x81230081U);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::MouseX,0x81230082U);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::MouseY,0x81230083U);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::RememberedX,0x81230084U);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::RememberedY,0x81230085U);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::MultipleCount,0x81230086U);
    g.selection.WriteDword(client::ClientUserSelectionGlobals::Field::PriestSelections,0x81230087U);
    // gameplayFinder의 실제 저장소에 명시 입력을 쓴다.
    g.finder.containedType=static_cast<std::remove_cvref_t<decltype(g.finder.containedType)>>(0x45670088U);
    // gameplayFinderAuthority의 실제 저장소에 명시 입력을 쓴다.
    g.finder.boss=true;
    // gameplayWorld의 실제 저장소에 명시 입력을 쓴다.
    g.world.mySubscriber=static_cast<std::remove_cvref_t<decltype(g.world.mySubscriber)>>(0x4567008eU);
    g.world.loginSubscriber=static_cast<std::remove_cvref_t<decltype(g.world.loginSubscriber)>>(0x4567008fU);
    g.world.editor=static_cast<std::remove_cvref_t<decltype(g.world.editor)>>(0x45670090U);
    // gameplayWorldFlags의 실제 저장소에 명시 입력을 쓴다.
    g.world.missionPost=true;
    // gameplayEnergy의 실제 저장소에 명시 입력을 쓴다.
    g.energy.radiusSquared=std::bit_cast<float>(0x3f800093U);
    g.energy.editor=static_cast<std::remove_cvref_t<decltype(g.energy.editor)>>(0x45670094U);
    g.energy.special=static_cast<std::remove_cvref_t<decltype(g.energy.special)>>(0x45670095U);
    g.energy.mission=static_cast<std::remove_cvref_t<decltype(g.energy.mission)>>(0x45670096U);
    g.energy.userCheat=static_cast<std::remove_cvref_t<decltype(g.energy.userCheat)>>(0x45670097U);
    g.energy.ignore=static_cast<std::remove_cvref_t<decltype(g.energy.ignore)>>(0x45670098U);
    g.energy.allied=static_cast<std::remove_cvref_t<decltype(g.energy.allied)>>(0x45670099U);
    // gameplayCameraTarget의 실제 저장소에 명시 입력을 쓴다.
    camera.Target().limits[0]=static_cast<std::remove_cvref_t<decltype(camera.Target().limits[0])>>(0x8123009aU);
    camera.Target().limits[1]=static_cast<std::remove_cvref_t<decltype(camera.Target().limits[1])>>(0x8123009bU);
    camera.Target().pixels[0]=static_cast<std::remove_cvref_t<decltype(camera.Target().pixels[0])>>(0x8123009cU);
    camera.Target().pixels[1]=static_cast<std::remove_cvref_t<decltype(camera.Target().pixels[1])>>(0x8123009dU);
    camera.Target().zoom=static_cast<std::remove_cvref_t<decltype(camera.Target().zoom)>>(0x8123009eU);
    // gameplayCameraDenominator의 실제 저장소에 명시 입력을 쓴다.
    camera.Denominator().defaultValue=static_cast<std::remove_cvref_t<decltype(camera.Denominator().defaultValue)>>(0x8123009fU);
    camera.Denominator().current=static_cast<std::remove_cvref_t<decltype(camera.Denominator().current)>>(0x812300a0U);
    // gameplayCameraHistory의 실제 저장소에 명시 입력을 쓴다.
    camera.ConstructionHistory().index=static_cast<std::remove_cvref_t<decltype(camera.ConstructionHistory().index)>>(0x456700a1U);
    camera.ConstructionHistory().points[0].x=std::bit_cast<float>(0x3f8000a2U);
    camera.ConstructionHistory().points[0].y=std::bit_cast<float>(0x3f8000a3U);
    camera.ConstructionHistory().points[1].x=std::bit_cast<float>(0x3f8000a4U);
    camera.ConstructionHistory().points[1].y=std::bit_cast<float>(0x3f8000a5U);
    camera.ConstructionHistory().points[2].x=std::bit_cast<float>(0x3f8000a6U);
    camera.ConstructionHistory().points[2].y=std::bit_cast<float>(0x3f8000a7U);
    camera.ConstructionHistory().points[3].x=std::bit_cast<float>(0x3f8000a8U);
    camera.ConstructionHistory().points[3].y=std::bit_cast<float>(0x3f8000a9U);
    camera.ConstructionHistory().points[4].x=std::bit_cast<float>(0x3f8000aaU);
    camera.ConstructionHistory().points[4].y=std::bit_cast<float>(0x3f8000abU);
    // gameplaySavedCamera의 실제 저장소에 명시 입력을 쓴다.
    camera.SavedPositions().points[0].x=std::bit_cast<float>(0x3f8000acU);
    camera.SavedPositions().points[0].y=std::bit_cast<float>(0x3f8000adU);
    camera.SavedPositions().points[1].x=std::bit_cast<float>(0x3f8000aeU);
    camera.SavedPositions().points[1].y=std::bit_cast<float>(0x3f8000afU);
    camera.SavedPositions().points[2].x=std::bit_cast<float>(0x3f8000b0U);
    camera.SavedPositions().points[2].y=std::bit_cast<float>(0x3f8000b1U);
    camera.SavedPositions().points[3].x=std::bit_cast<float>(0x3f8000b2U);
    camera.SavedPositions().points[3].y=std::bit_cast<float>(0x3f8000b3U);
    camera.SavedPositions().points[4].x=std::bit_cast<float>(0x3f8000b4U);
    camera.SavedPositions().points[4].y=std::bit_cast<float>(0x3f8000b5U);
    camera.SavedPositions().points[5].x=std::bit_cast<float>(0x3f8000b6U);
    camera.SavedPositions().points[5].y=std::bit_cast<float>(0x3f8000b7U);
    camera.SavedPositions().points[6].x=std::bit_cast<float>(0x3f8000b8U);
    camera.SavedPositions().points[6].y=std::bit_cast<float>(0x3f8000b9U);
    camera.SavedPositions().points[7].x=std::bit_cast<float>(0x3f8000baU);
    camera.SavedPositions().points[7].y=std::bit_cast<float>(0x3f8000bbU);
    camera.SavedPositions().points[8].x=std::bit_cast<float>(0x3f8000bcU);
    camera.SavedPositions().points[8].y=std::bit_cast<float>(0x3f8000bdU);
    camera.SavedPositions().points[9].x=std::bit_cast<float>(0x3f8000beU);
    camera.SavedPositions().points[9].y=std::bit_cast<float>(0x3f8000bfU);
    // gameplaySidDiagnostics의 실제 저장소에 명시 입력을 쓴다.
    g.SidRobustDiagnostics().lastRobust=static_cast<std::remove_cvref_t<decltype(g.SidRobustDiagnostics().lastRobust)>>(0x456700c0U);
    g.SidRobustDiagnostics().type=static_cast<std::remove_cvref_t<decltype(g.SidRobustDiagnostics().type)>>(0x456700c1U);
    // gameplayAiDebug의 실제 저장소에 명시 입력을 쓴다.
    g.AiDebug().Checking()=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Checking())>>(0x812300c2U);
    g.AiDebug().Word(0x52f3ccU)=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Word(0x52f3ccU))>>(0x456700c3U);
    g.AiDebug().Word(0x52f3d0U)=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Word(0x52f3d0U))>>(0x456700c4U);
    g.AiDebug().Word(0x52f3d4U)=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Word(0x52f3d4U))>>(0x456700c5U);
    g.AiDebug().Word(0x52f3d8U)=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Word(0x52f3d8U))>>(0x456700c6U);
    g.AiDebug().Word(0x52f3dcU)=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Word(0x52f3dcU))>>(0x456700c7U);
    g.AiDebug().Word(0x52f3e0U)=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Word(0x52f3e0U))>>(0x456700c8U);
    g.AiDebug().Word(0x52f3e4U)=static_cast<std::remove_cvref_t<decltype(g.AiDebug().Word(0x52f3e4U))>>(0x456700c9U);
    g.Boss()=false;p.sharedScreenOrigin=&camera.Snapshot().pixels;l.checking.reset(); // 같은 owner 관계와 독립 진단 fallback을 구별한다.
    std::array<std::uint32_t,16> words{}; // 두 카메라의 서로 다른 원시 입력이다.
    for(std::size_t index=0;index<words.size();++index) words[index]=0x81230100U+static_cast<std::uint32_t>(index); // snapshot 모든 DWORD다.
    camera.Snapshot()=std::bit_cast<netstorm::client::RawCameraViewState>(words);
    for(auto& value:words) value^=0x12345678U; // Renderer는 snapshot과 다른 값을 보관한다.
    camera.RendererView()=std::bit_cast<netstorm::client::RawCameraViewState>(words);
    g.selection.multipleCount=2;for(std::size_t index=0;index<g.selection.multiple.size();++index) g.selection.multiple[index]=0x81230200U+static_cast<std::uint32_t>(index); // 유효 count 밖 꼬리도 남긴다.
    l.costText=Bytes("cost\t12\0tail\n");p.description=Bytes("설명\t값\0끝\n");g.AiDebug().AssertionDetail()=Bytes("상세\t\0끝\n"); // 탭/NUL/UTF-8을 나눠 보존한다.
    std::cout<<netstorm::observation::DumpObservedGameplayOwners(g);
}
