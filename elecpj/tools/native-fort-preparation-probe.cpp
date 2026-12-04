// 실제 Client/Template/지도와 제품 PrepareNativeFortDescend의 부분 상태를 창 없이 관측한다.
#include "client/NativeFortPreparation.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientDiagnostics.h"
#include "client/CampaignTemplateStorage.h"
#include "client/RawButtonControls.h"
#include "client/RawSurfaceWorld.h"
#include <algorithm>
#include <filesystem>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 초기 입력만 작성하며 제품의 조건/쓰기/반환은 대체하지 않는다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 두 제품 이름공간의 별칭이다.
// 지정 비정렬 DWORD만 입력한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 낮은 BYTE부터 기록한다.
// 미선택/빈 바이트는 '-'이며 실제 모든 BYTE를 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // NUL/꼬리도 유지한다.
// trace에는 원문 문자열의 UTF-8 BYTE를 보존한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 로그의 현재 공유 버퍼만 읽고 출력 장치/필터는 바꾸지 않는다.
std::string Log(c::Client& client) { return std::string(client.DiagnosticGlobals().log.buffer.data()); }
// 고정 두 슬롯의 독립120BYTE 입력을 실제 Template manager에 설치한다.
void Install(c::CampaignTemplateStorage& templates,unsigned slot,bool shortInput) {
    o::FortTemplate fort;fort.sections.resize(o::FortTemplate::SectionNames().size());fort.territory.resize(shortInput?119:120);
    for(unsigned byte=0;byte<fort.territory.size();++byte)fort.territory[byte]=static_cast<std::uint8_t>((slot==1?0x80:0x40)+byte); // 두 owner의 원래 Territory를 구별한다.
    const auto names=o::FortTemplate::SectionNames();for(unsigned section=0;section<names.size();++section)if(names[section]=="Territory")fort.sections[section]=fort.territory; // 입력 섹션과 typed cursor는 같은 내용이다.
    templates.Install(slot,std::move(fort),slot==1?"first.fort":"second.fort");
}
// 예외/진단 뒤 같은 장기 owner의 전체 기록과 현재 cursor를 관측한다.
void Run(const std::string& name) {
    c::ClientOptions options;options.gameDirectory=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"originals";options.noAudio=true;c::Client client(std::move(options));
    auto game=client.GameplayGlobals();auto local=client.LocalStateGlobals();
    auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,std::span<const o::RiftTypeRecord>{},std::span<const o::RiftTypeFrames>{},std::span<const o::SquidDisplayShape>{},nullptr,game->Authority(),game->GameAux());
    const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage; // 비const Client의 공개 순수 조회가 빌린 실제 필드에 검사 입력만 설치한다. Run/창/자산 초기화는 호출하지 않는다.
    c::CampaignTemplateStorage templates;Install(templates,1,name=="read-short");Install(templates,2,false);c::RawButtonControls controls(o::OriginalEdition::Patch1078);
    game->player.templateOwner=1;game->player.battleOwner=1;local->BattleTerritory()=0x12345678;storage->ownerMode.fort=true;storage->chunks=o::ChunkMap(3,2);
    std::fill(storage->islands.records.begin(),storage->islands.records.end(),std::uint8_t{0xa5});Put(storage->islands.records,0,3);
    for(unsigned island=0;island<3;++island){const auto at=4+island*32;Put(storage->islands.records,at+4,island?1:0);Put(storage->islands.records,at+8,island==1?0:2);storage->islands.records[at+12]=0;storage->islands.records[at+13]=1;} // 중립/적 소유와 첫 존재 일치를 구별한다.
    for(unsigned index=0;index<6;++index){auto& chunk=storage->chunks.At(index%3,index/3);chunk.island=static_cast<std::uint8_t>(index%3==0?1:index==2?127:2);for(unsigned byte=0;byte<6;++byte)chunk.record[byte]=static_cast<std::uint8_t>(20+index*6+byte);} // 선택 섬 밖의 기록도 서로 다르다.
    std::string trace;std::optional<std::string> detail;bool failed=false;std::array<std::uint8_t,6> result{};bool returned=false;
    // 진단 당시 로그와 현재 owner를 관측하고 선택한 외곽 입력만 바꾼다.
    storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+="A"+std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+":"+Hex(Log(client))+";";if(name=="assert-failure")throw 1;if(name=="assert-owner"&&line==0x91b)game->player.templateOwner=2;if(name=="read-end-switch"&&line==0x2e)game->player.templateOwner=2;if(name=="mode-fix"&&line==0xb7)storage->chunks.Mode()=1;if(name=="write-manager-zero"&&line==0x139)game->player.templateOwner=0;});
    std::int32_t territory=name=="last"?19:name=="negative"?-1:name=="twenty"?20:name=="invalid"?127:0;
    if(name=="last")storage->islands.records[4+32+12]=19;
    if(name=="read-only")Put(templates.Headers(),28,1);
    if(name=="not-fort"||name=="assert-failure"||name=="assert-owner")storage->ownerMode.fort=false;
    if(name=="owner-nine")game->player.templateOwner=9;
    if(name=="manager-zero")Put(templates.Headers(),20,0);
    if(name=="read-end"||name=="read-end-switch")templates.Territory(1).end=1;
    if(name=="no-island"||name=="write-manager-zero")Put(storage->islands.records,0,0);
    if(name=="negative-count")Put(storage->islands.records,0,0xffffffffU);
    if(name=="large-count"){Put(storage->islands.records,0,101);storage->islands.records[4+32+12]=1;storage->islands.records[4+64+12]=1;}
    if(name=="mode-zero"||name=="mode-fix")storage->chunks.Mode()=0;
    // snapshot은 실제 제품이 요구하는 최종 동기 경계만 관측한다. 전체 저장 본문은 대체/합성하지 않는다.
    std::function<void(std::uint32_t)> snapshot=[&](auto slot){trace+="S"+std::to_string(slot)+":"+Hex(Log(client))+";";if(name=="snapshot-failure")throw 1;if(name=="snapshot-owner")game->player.templateOwner=2;};if(name=="snapshot-missing")snapshot={};
    try{result=c::PrepareNativeFortDescend(client,templates,controls,territory,snapshot);returned=true;}catch(...){failed=true;}
    std::cout<<"case\t"<<name<<'\t'<<failed<<'\t'<<game->player.templateOwner<<'\t'<<local->BattleTerritory()<<'\t'<<(trace.empty()?"-":Hex(trace))<<'\n';
    std::cout<<"globals\t"<<storage->ownerMode.fort<<'\t'<<game->player.battleOwner<<'\t'<<storage->chunks.Mode()<<'\t'<<local->InvalidTerritory()<<'\n';
    std::cout<<"result\t"<<(returned?Hex(result):"-")<<"\nwarning\t"<<(Log(client).empty()?"-":Hex(Log(client)))<<"\nheaders\t"<<Hex(templates.Headers())<<"\nislands\t"<<Hex(storage->islands.records)<<'\n';
    for(unsigned index=0;index<6;++index){const auto& chunk=storage->chunks.At(index%3,index/3);std::cout<<"chunk\t"<<index<<'\t'<<unsigned(chunk.island)<<'\t'<<Hex(chunk.record)<<'\n';} // 같은 지도에서 각 셀의 실제 갱신 뒤 값을 읽는다.
    for(unsigned slot=1;slot<=2;++slot){try{const auto& stream=templates.Territory(slot);std::cout<<"territory\t"<<slot<<"\t1\t"<<stream.position<<'\t'<<stream.end<<'\t'<<Hex(stream.bytes)<<'\n';}catch(...){std::cout<<"territory\t"<<slot<<"\t0\t0\t0\t-\n";}} // 미등록을 빈 성공으로 바꾸지 않는다.
}
}
// 독립23입력으로 실제 준비 본문만 호출하고 Client.Run은 호출하지 않는다.
int main() { try{for(const auto name:{"normal","last","read-only","not-fort","negative","twenty","invalid","owner-nine","manager-zero","read-short","read-end","read-end-switch","assert-failure","assert-owner","no-island","negative-count","large-count","mode-zero","mode-fix","write-manager-zero","snapshot-missing","snapshot-failure","snapshot-owner"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
