// 실제 Storage 공개 Graph/Neighbors의 현재 물리·타입과 대여 전후 수명을 관측한다.
#include "client/RawSurfaceWorld.h"
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 실제 제품 본문과 독립 원시 입력만 사용한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 공개 형식 별칭이다.
// 원문 오류/효과의 UTF-8 BYTE다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char value:text)out<<std::setw(2)<<unsigned(value);return out.str();}
// 첫 예외 뒤 실제 앞선 효과는 남긴다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& error){return error.what();}}
// 현재 raw DWORD 입력을 little endian으로 쓴다.
void Put(std::span<std::uint8_t> raw,std::size_t at,std::uint32_t value){for(unsigned i=0;i<4;++i)raw[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 같은 실제 Storage를 Source/World 없이 만든다.
std::shared_ptr<c::RawSurfaceStorage> Storage(bool changeInput=false){std::vector<o::RiftTypeRecord> types(188);types[70].flags1=o::TypeFlag1::kSurface;types[70].footX=types[70].footY=1;std::vector<o::RiftTypeFrames> frames;for(unsigned i=0;i<188;++i)frames.emplace_back(std::vector<o::FrameCode>{{'H','A',0,0}});auto result=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,std::vector<o::SquidDisplayShape>(188));if(changeInput)frames[70]=o::RiftTypeFrames(std::vector<o::FrameCode>{{'G','A',0,0}});return result;}
// 지정 입력의 실제 자산 슬롯이다.
void Object(c::RawSurfaceStorage& s,o::Sid sid){auto raw=s.pool.AllocatedBytes(sid);Put(raw,0,0x501dd0);raw[10]=70;raw[11]=0;Put(raw,14,std::bit_cast<std::uint32_t>(20.0f));Put(raw,18,std::bit_cast<std::uint32_t>(21.0f));}
// 실제 두 배열과 상태를 순서대로 값 기록한다.
std::string Snapshot(c::RawSurfaceStorage& s){std::ostringstream out;for(const auto& row:s.graph.records)out<<row.surfaces<<','<<row.inUse<<','<<row.reserved<<';';out<<'|';for(auto value:s.graph.stack)out<<value<<',';out<<'|'<<s.deletionState.selected.value<<','<<s.deletionState.rebuildGraph<<','<<std::bit_cast<std::uint32_t>(s.deletionState.LostX())<<','<<std::bit_cast<std::uint32_t>(s.deletionState.LostY())<<','<<s.postPopState.graphsEnabled;return out.str();}
}
// 공개 getter만으로 실제 owner 정체성과 현재 조회를 대조한다.
int main(){try{
 for(const auto name:{"normal","typeBefore","typeAfter","framesBefore","framesAfter","codesBefore","codesAfter","prepared","general","generalSecond","disabled","enabled","rebuild","clockChanges","clockFirstThrows","clockSecondThrows","lostOverridePrepared","lostOverrideGeneral","inputFramesAfter"}){ // 매 입력은 새 실제 장기 owner를 사용한다.
  const std::string mode=name;auto s=Storage(mode=="inputFramesAfter");std::string trace;s->graph.records[0]={5,1,9};s->graph.records[254]={0x7dfd,0x7dfd,13};s->graph.stack[1]=0x12345678U;s->deletionState.selected=o::Sid{0x1234};s->deletionState.rebuildGraph=true;s->GameAux()->LostX()=1.25f;s->GameAux()->LostY()=2.5f;auto sid=s->pool.Allocate();Object(*s,sid);if(mode=="typeBefore")s->types[70].footX=s->types[70].footY=3;if(mode=="framesBefore")s->frames[70]=o::RiftTypeFrames(std::vector<o::FrameCode>{{'G','A',0,0}});if(mode=="codesBefore")s->codes[70][0].side='W';float alternateX=3.75f,alternateY=4.5f;if(mode=="lostOverridePrepared"||mode=="lostOverrideGeneral"){s->deletionState.sharedLostX=&alternateX;s->deletionState.sharedLostY=&alternateY;}const auto before=Snapshot(*s);auto& graph=s->Graph();auto& neighbors=s->Neighbors();const auto after=Snapshot(*s);
  if(mode=="typeAfter")s->types[70].footX=s->types[70].footY=5;if(mode=="framesAfter")s->frames[70]=o::RiftTypeFrames(std::vector<o::FrameCode>{{'G','A',0,0}});if(mode=="codesAfter")s->codes[70][0].side='W';
  if(mode=="prepared"||mode=="lostOverridePrepared"){auto use=s->AcquirePrepared();}if(mode=="general"||mode=="generalSecond"||mode=="lostOverrideGeneral"){auto use=s->Acquire();if(mode=="generalSecond"){use.reset();use=s->Acquire();sid=s->pool.Allocate();Object(*s,sid);}}
  const auto typesError=Capture([&]{graph.ValidateTypes(s->types);});const auto foot=neighbors.Footprint(sid);const auto center=neighbors.Center(sid);const auto frame=graph.Frame(sid);const auto neighborFrame=neighbors.Frames(70).Codes().front();unsigned clocks{};s->BindGraphClock([&]{trace+="clock:"+std::to_string(++clocks)+";";if(mode=="clockChanges")s->deletionState.rebuildGraph=true;if((mode=="clockFirstThrows"&&clocks==1)||(mode=="clockSecondThrows"&&clocks==2))throw std::runtime_error("clock stopped");return 17.5;});s->BindGraphTrace([&](auto level,auto text){trace+="trace:"+std::to_string(level)+":"+std::string(text)+";";});std::string operation;
  if(mode=="disabled"||mode=="enabled"||mode=="rebuild"||mode=="clockChanges"||mode=="clockFirstThrows"||mode=="clockSecondThrows"){s->postPopState.graphsEnabled=mode!="disabled";s->deletionState.rebuildGraph=mode=="rebuild";s->hash.Cell(0,20,21)=sid.value;s->pool.AllocatedBytes(sid)[11]|=2;operation=Capture([&]{graph.Detach(sid,false,1);});}
  std::cout<<mode<<'\t'<<(before==after)<<'\t'<<(&graph==&s->Graph())<<'\t'<<(&neighbors==&s->Neighbors())<<'\t'<<(&graph.Pool()==&s->pool)<<'\t'<<(&neighbors.Pool()==&s->pool)<<'\t'<<(&neighbors.Hash()==&s->hash)<<'\t'<<(graph.Records().data()==s->graph.records.data())<<'\t'<<(graph.FloodStack().data()==s->graph.stack.data())<<'\t'<<(neighbors.Types().data()==s->types.data())<<'\t'<<Hex(typesError)<<'\t'<<std::bit_cast<std::uint32_t>(foot.left)<<','<<std::bit_cast<std::uint32_t>(foot.top)<<','<<std::bit_cast<std::uint32_t>(foot.right)<<','<<std::bit_cast<std::uint32_t>(foot.bottom)<<','<<std::bit_cast<std::uint32_t>(center[0])<<','<<std::bit_cast<std::uint32_t>(center[1])<<'\t'<<unsigned(frame.side)<<','<<unsigned(neighborFrame.side)<<'\t'<<Hex(operation)<<'\t'<<Hex(trace)<<'\t'<<Snapshot(*s)<<'\t'<<s->Generation()<<','<<s->Borrowed()<<','<<s->pool.FreeCount()<<'\n';
 }
 return 0;
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}}
