// 실제 Client와 공통 Native writer로 검증된 이미지 적용 및 Legacy 디스크 읽기를 대조한다.
#include "SavedStateWriteFixture.h"
#include "client/SavedStateFileRead.h"
#include "client/ClientCoreDataGlobals.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientSpGlobals.h"
#include "client/LanRecoveryStore.h"
#include <algorithm>
#include <bit>
#include <limits>

namespace { // 테스트 사용자 루트 밖의 게임/설치 파일을 읽거나 쓰지 않는다.
// 이미지와 현재 출력의 비정렬 DWORD를 같은 little endian 순서로 읽는다.
std::uint32_t ImageNumber(std::span<const std::uint8_t> bytes,std::size_t offset) {
    std::uint32_t value{}; // 네 BYTE만 조합할 현재 출력이다.
    for(std::size_t index=0;index<4;++index) value|=std::uint32_t(bytes[offset+index])<<(index*8); // 인접 필드는 보존한다.
    return value;
}
// 현재 물리뷰의 전체 바이트를 검증 전후 비교용으로 고정한다.
std::vector<std::uint8_t> ImageBytes(std::span<const std::uint8_t> bytes) { return {bytes.begin(),bytes.end()}; }
// reader가 쓰는 실제 장부와 건드리지 않아야 할 SP/난수까지 함께 관측한다.
struct ImageOutputs {
    std::vector<std::uint8_t> players,metadata,pending,previous; // 같은 실제 Player/메타데이터/이름의 읽기 사본이다.
    std::array<std::uint32_t,5> fields{}; // 복구owner/subscriber와 Native 세 꼬리 DWORD다.
    std::array<std::uint32_t,o::ScrambledSpStore::kBits*o::ScrambledSpStore::kOwners> sp{}; // reader가 변경하지 않아야 할 분산 SP의 실제 전체 물리다.
    std::uint32_t random{},offset{}; // 실제 게임 난수와 SP 비트 위치다.
    bool operator==(const ImageOutputs&) const=default; // 필드별 값을 합성하지 않고 전체 결과를 비교한다.
};
// 현재 Client의 Native 출력과 비변경 자료를 파일 I/O 없이 복사한다.
ImageOutputs ObserveImageOutputs(client::Client& client) {
    const auto local=client.LocalStateGlobals();const auto& store=client.SpGlobals()->Store(); // 같은 장기 소유자의 현재 참조를 읽는다.
    return {ImageBytes(client.PlayerRecords()->Records()),ImageBytes(client.CoreDataGlobals()->Records()),ImageBytes(client.FortGlobals()->PendingBytes()),ImageBytes(local->PreviousHandle()),
        {local->RestoreOwner(),local->RestoreSubscriber(),client.GameplayGlobals()->GameAux()->SpellCount(),local->SourceType(),local->GameTicks()},store.Pools(),client.RandomGlobals()->Game().State(),store.Offset()};
}
// 실제 Player 할당을 준비하고 이전 이름/메타데이터 padding/SP를 서로 다른 값으로 채운다.
void PrepareImageTarget(ObservationFixture& fixture) {
    auto& client=*fixture.instance;client.PlayerRecords()->Initialize([](auto,auto) {}); // reader에는 동맹 하위 효과가 없으며 원문 부모가 쓴 현재 행을 그대로 사용한다.
    auto players=client.PlayerRecords()->Records();const std::string previous="Before2",pending="BeforePending"; // owner2의 이름은 새 이름보다 먼저 previousHandle에 복사돼야 한다.
    std::memcpy(players.data()+2*180+12,previous.c_str(),previous.size()+1);std::memcpy(client.FortGlobals()->PendingBytes().data(),pending.c_str(),pending.size()+1);
    auto records=client.CoreDataGlobals()->Records();std::fill(records.begin(),records.end(),std::uint8_t{0x6d});
    auto local=client.LocalStateGlobals();local->RestoreOwner()=7;local->RestoreSubscriber()=0xabcdef12U;std::fill(local->PreviousHandle().begin(),local->PreviousHandle().end(),std::uint8_t{0x55});
    client.GameplayGlobals()->GameAux()->SpellCount()=0x33;local->SourceType()=0x44;local->GameTicks()=0x55;
    client.SpGlobals()->Store().Set(2,std::bit_cast<std::uint32_t>(777.5F)); // 디스크의1234 SP를 reader가 적용하지 않는 원문 계약을 관측한다.
}
// Native 순서의 owner/이전 이름/행/metadata와 미사용 저장 SP를 실제 출력에서 확인한다.
void CheckImageOutputs(ObservationFixture& fixture,std::span<const std::uint8_t> image,const ImageOutputs& before) {
    auto& client=*fixture.instance;const auto local=client.LocalStateGlobals();const auto players=client.PlayerRecords()->Records(),metadata=client.CoreDataGlobals()->Records(); // 같은 실제 출력뷰다.
    CHECK(client.FortGlobals()->Pending()=="ObservationFort" && client.FortGlobals()->Current()=="ObservationFort");
    CHECK(local->RestoreOwner()==2 && local->RestoreSubscriber()==ImageNumber(image,358+4));
    CHECK(std::string(reinterpret_cast<const char*>(local->PreviousHandle().data()))=="Before2");
    CHECK(client.GameplayGlobals()->GameAux()->SpellCount()==ImageNumber(image,960) && local->SourceType()==ImageNumber(image,964) && local->GameTicks()==ImageNumber(image,968));
    for(std::uint32_t owner=1;owner<=8;++owner) { // 같은 고정8행의 실제 Native 출력 폭과 padding 보존을 확인한다.
        const auto at=272+(owner-1)*86,row=owner*180,record=owner*16; // 이미지와 두 실제 장부의 독립 stride다.
        CHECK(ImageNumber(players,row+0x2c)==ImageNumber(image,at+4));
        CHECK(std::equal(image.begin()+at+8,image.begin()+at+15,players.begin()+row+12));
        CHECK(std::string(reinterpret_cast<const char*>(players.data()+row+0x30))=="tcp,127.0.0.1:16899,cn");
        CHECK(ImageNumber(players,row+0x50)==(ImageNumber(image,at+68)&0xffffffbfU) && ImageNumber(players,row+0x58)==ImageNumber(image,at+72));
        CHECK(std::equal(image.begin()+at+76,image.begin()+at+86,players.begin()+row+0x6c));
        CHECK(ImageNumber(metadata,record)==ImageNumber(image,at+4) && std::equal(image.begin()+at+76,image.begin()+at+86,metadata.begin()+record+4));
        CHECK(metadata[record+14]==0x6d && metadata[record+15]==0x6d);
    }
    CHECK(client.SpGlobals()->Store().Pools()==before.sp && client.SpGlobals()->Store().Offset()==before.offset && client.SpGlobals()->Store().Get(2)==std::bit_cast<std::uint32_t>(777.5F));
    CHECK(client.RandomGlobals()->Game().State()==before.random && ImageNumber(image,268)==1234U);
}
} // namespace

// 검증 뒤 같은 파일이 교체되거나 삭제돼도 처음 고정한976BYTE만 적용한다.
TEST_CASE(ClientSavedStateImage_UsesCapturedBytesAfterDiskReplacementAndDeletion) {
    for(int kind=0;kind<2;++kind) { // 교체와 부재를 각각 독립 실제 Client/사용자 루트에서 확인한다.
        ObservationFixture fixture;ObservationPut(fixture.players,180+0x50,0x49U);const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession(); // 실제 Native 파일/digest/세대 완료 기록을 먼저 만든다.
        auto hooks=session->Hooks(*fixture.instance);hooks.diagnose=[] {};hooks.wallSeconds=[] { return 123456.0; };hooks.localSp=[] { return 1234.75F; };fixture.Run(hooks);
        const auto saved=store->Read();CHECK(saved.kind==client::LanRecoveryReadKind::Ordinary && saved.nativeImage.size()==976);if(saved.nativeImage.size()!=976) continue;const auto& image=saved.nativeImage; // 실제 Store가 전체 digest를 대조한 바로 그 사본이다.
        PrepareImageTarget(fixture);const auto before=ObserveImageOutputs(*fixture.instance);
        if(kind) CHECK(std::filesystem::remove(fixture.user.SavedStateFile()));
        else { auto changed=image;ObservationPut(changed,358+4,0x99887766U);std::ofstream file(fixture.user.SavedStateFile(),std::ios::binary|std::ios::trunc);file.write(reinterpret_cast<const char*>(changed.data()),static_cast<std::streamsize>(changed.size()));CHECK(file.good()); }
        CHECK(store->Read().kind==client::LanRecoveryReadKind::Blocked); // 디스크 재조회는 이제 실패해도 이미 검증한 읽기 결과는 그대로 살아 있다.
        const auto ring=fixture.instance->StaticStrings()->FileNames().Index(); // 같은 경로 작성과 open 장치 이름 조회가 고리를 두 칸 소비한다.
        CHECK(client::ReadClientSavedStateImage(*fixture.instance,image)==123456);CheckImageOutputs(fixture,image,before);
        CHECK(fixture.instance->StaticStrings()->FileNames().Index()==(ring+2U)%10U);
        CHECK(kind ? !std::filesystem::exists(fixture.user.SavedStateFile()):ObservationImage(fixture.user.SavedStateFile())!=image);
    }
}

// 전체 구조 오류는 pending/복원 전역/Player/metadata/SP를 한 BYTE도 바꾸기 전에 거부한다.
TEST_CASE(ClientSavedStateImage_InvalidStructureDoesNotMutateClient) {
    ObservationFixture fixture;fixture.Run(fixture.Hooks());const auto image=ObservationImage(fixture.user.SavedStateFile());PrepareImageTarget(fixture);const auto before=ObserveImageOutputs(*fixture.instance);
    std::vector<std::vector<std::uint8_t>> invalid; // 길이/버전/owner/NUL/각 고정행 오류를 독립 입력으로 보관한다.
    invalid.emplace_back();invalid.emplace_back(image.begin(),image.end()-1);invalid.push_back(image);invalid.back().push_back(0);
    invalid.push_back(image);ObservationPut(invalid.back(),0,0xa004dU);
    for(const auto owner:{0U,9U,0xffffffffU}) { auto bad=image;ObservationPut(bad,260,owner);invalid.push_back(std::move(bad)); } // 실제1..8 밖의 restoreOwner를 모두 선행 거부한다.
    invalid.push_back(image);std::fill(invalid.back().begin()+4,invalid.back().begin()+260,std::uint8_t{'A'});
    for(std::uint32_t owner=1;owner<=8;++owner) { auto bad=image;ObservationPut(bad,272+(owner-1)*86,owner==8 ? 7U:owner+1);invalid.push_back(std::move(bad)); } // 범위 안 중복/다른 행 번호도 거부한다.
    const auto ring=fixture.instance->StaticStrings()->FileNames().Index();const auto ringBytes=ImageBytes(fixture.instance->StaticStrings()->FileNames().CurrentBytes()); // 구조 거부에는 파일명 번호/현재 바이트 변경도 없다.
    for(const auto& bad:invalid) { // 어느 구조 검사에서 중단해도 실제 출력은 동일해야 한다.
        bool rejected=false;try { static_cast<void>(client::ReadClientSavedStateImage(*fixture.instance,bad)); }catch(const std::invalid_argument&) { rejected=true; }
        CHECK(rejected && ObserveImageOutputs(*fixture.instance)==before && fixture.instance->StaticStrings()->FileNames().Index()==ring && ImageBytes(fixture.instance->StaticStrings()->FileNames().CurrentBytes())==ringBytes);
    }
    CHECK(ObservationImage(fixture.user.SavedStateFile())==image);
}

// 파일이 없으면 원문 자연0이고, 정상 Legacy 디스크는 같은 Native 출력/SP 계약으로 복원한다.
TEST_CASE(ClientSavedStateImage_LegacyAbsentAndNormalDiskRemainUnchanged) {
    ObservationFixture fixture;PrepareImageTarget(fixture);const auto absent=ObserveImageOutputs(*fixture.instance);
    CHECK(client::ReadClientSavedState(*fixture.instance)==0 && ObserveImageOutputs(*fixture.instance)==absent);
    ObservationPut(fixture.players,180+0x50,0x49U);fixture.Run(fixture.Hooks());const auto image=ObservationImage(fixture.user.SavedStateFile());
    auto& names=fixture.instance->StaticStrings()->FileNames();const auto diskStart=names.Index(); // 실제 Legacy 경로/open의 고리 증분을 기준으로 기록한다.
    CHECK(client::ReadClientSavedState(*fixture.instance)==123456);CheckImageOutputs(fixture,image,absent);
    const auto diskDelta=(names.Index()+10U-diskStart)%10U;const auto diskBytes=ImageBytes(names.CurrentBytes()); // NUL 뒤 남은 실제 경로 BYTE까지 비교한다.
    PrepareImageTarget(fixture);const auto imageBefore=ObserveImageOutputs(*fixture.instance);const auto imageStart=names.Index(); // 같은 경로/입력에서 이미지 reader만 다시 실행한다.
    CHECK(client::ReadClientSavedStateImage(*fixture.instance,image)==123456);CheckImageOutputs(fixture,image,imageBefore);
    CHECK(diskDelta==2U && (names.Index()+10U-imageStart)%10U==diskDelta && ImageBytes(names.CurrentBytes())==diskBytes);
    CHECK(ObservationImage(fixture.user.SavedStateFile())==image);
}

// 원문 참가자/종료DWORD는 반환값만0으로 만들며 이미 수행한 복원 효과를 취소하지 않는다.
TEST_CASE(ClientSavedStateImage_PreservesNativeSignedTimestampAndZeroReturnEffects) {
    for(int kind=0;kind<3;++kind) { // signed 저장시각과 두 정상0 반환 관문을 각각 확인한다.
        ObservationFixture fixture;fixture.Run(fixture.Hooks());auto image=ObservationImage(fixture.user.SavedStateFile());PrepareImageTarget(fixture);const auto before=ObserveImageOutputs(*fixture.instance);
        ObservationPut(image,264,0x80000000U);
        if(kind==1) ObservationPut(image,426,0);else if(kind==2) ObservationPut(image,972,1);
        CHECK(client::ReadClientSavedStateImage(*fixture.instance,image)==(kind ? 0:std::numeric_limits<std::int32_t>::min()));CheckImageOutputs(fixture,image,before);
    }
}

// 안내 조회는 복구 가능/불가 모두 현재 Fort 통계를 보존하고 실제 선택 뒤 반영 계약은 유지한다.
TEST_CASE(ClientSavedStateImage_InspectionKeepsFortAndReconnectStillApplies) {
    for(int disk=0;disk<2;++disk) for(int kind=0;kind<3;++kind) { // 이미지/Legacy 디스크와 정상/참가자 부족/종료 표식을 교차한다.
        ObservationFixture fixture;ObservationPut(fixture.players,180+0x50,0x49U);fixture.Run(fixture.Hooks());
        auto image=ObservationImage(fixture.user.SavedStateFile());
        if(kind==1) ObservationPut(image,426,0);else if(kind==2) ObservationPut(image,972,1);
        if(disk) { std::ofstream file(fixture.user.SavedStateFile(),std::ios::binary|std::ios::trunc);file.write(reinterpret_cast<const char*>(image.data()),static_cast<std::streamsize>(image.size()));CHECK(file.good()); }
        const auto diskBefore=ObservationImage(fixture.user.SavedStateFile()); // 이미지 조회 때도 실제 디스크 내용은 바뀌지 않아야 한다.
        PrepareImageTarget(fixture);auto& client=*fixture.instance;const auto core=client.CoreDataGlobals();
        core->Select(client.GameplayGlobals()->player,0,1,1);const auto current=core->Current();
        const std::array<std::uint8_t,10> fort{11,0,7,0,1,0,0,4,0,0}; // checkpoint의 다른 참가자 Core와 구별할 현재 자기 Fort다.
        std::copy(fort.begin(),fort.end(),current.begin());const auto cached=ImageBytes(core->Cached());const auto active=core->Active();const auto before=ObserveImageOutputs(client);
        const auto saved=disk ? client::ReadClientSavedState(client,client::SavedStateReadPurpose::Inspect):client::ReadClientSavedStateImage(client,image,client::SavedStateReadPurpose::Inspect);
        CHECK(saved==(kind ? 0:123456));CHECK(ObserveImageOutputs(client)==before && core->Current().data()==current.data() && core->Active()==active);
        CHECK(std::equal(fort.begin(),fort.end(),current.begin()) && ImageBytes(core->Cached())==cached);
        const auto applied=disk ? client::ReadClientSavedState(client):client::ReadClientSavedStateImage(client,image);
        CHECK(applied==saved);CheckImageOutputs(fixture,image,before); // 실제 재접속은 원래 전체 Player/메타데이터/복구 번호를 다시 반영한다.
        CHECK(ObservationImage(fixture.user.SavedStateFile())==diskBefore);
    }
}
