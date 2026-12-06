// 공개 Form 장치/약한 대여 등록과 같은 Content 전역의 현재 주소를 관측한다.
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 실제 공개 API에 독립 장치만 공급한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 제품 형식의 별칭이다.
// 원문 문자열을 UTF-8 BYTE로 보존한다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char b:text)out<<std::setw(2)<<unsigned(b);return out.str();}
// 첫 오류만 기록하고 선행 연결을 되돌리지 않는다.
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& e){return e.what();}}
// 같은188TYPE/빈 코드/셰이프 물리이며 게임/World를 만들지 않는다.
std::shared_ptr<c::RawSurfaceStorage> Storage(){std::vector<o::RiftTypeRecord> types(188);std::vector<o::RiftTypeFrames> frames;for(unsigned i=0;i<188;++i)frames.emplace_back(std::vector<o::FrameCode>{});return std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,std::vector<o::SquidDisplayShape>(188));}
// Native 장치는 등록만 하며 관측 중 선택되면 오류다.
void Native(c::RawSurfaceStorage& s){s.BindTransmissionDevices({[](auto){throw std::runtime_error("unexpected transport");},[](auto)->bool{throw std::runtime_error("unexpected connected");},[](auto,auto){throw std::runtime_error("unexpected send");}});}
// 동일 입력으로 네 공개 약한 통지 대여의 최초/중복/만료 계약을 관측한다.
template<class R,class Bind>void Runtime(std::string_view kind,Bind bind){
 for(const auto name:{"valid","noNative","null","noNotice","noPin","repeat","same","expired","borrowed"}){const std::string mode=name;auto storage=Storage();if(mode!="noNative")Native(*storage);std::string effects;auto runtime=std::make_shared<R>();runtime->notice=[&](auto...){effects+="notice;";throw std::runtime_error("unexpected notice");};runtime->pin=[&]()->std::shared_ptr<void>{effects+="pin;";throw std::runtime_error("unexpected pin");};if(mode=="null")runtime.reset();if(mode=="noNotice")runtime->notice={};if(mode=="noPin")runtime->pin={};std::unique_ptr<c::RawSurfaceStorage::Use> lease;if(mode=="borrowed")lease=storage->AcquirePrepared();const auto first=Capture([&]{bind(*storage,runtime);});std::string second,third;
 if(mode=="repeat"||mode=="same"||mode=="expired"){if(mode=="expired")runtime.reset();auto next=mode=="same"?runtime:std::make_shared<R>();if(mode!="same"){next->notice=[&](auto...){effects+="notice2;";};next->pin=[&]()->std::shared_ptr<void>{effects+="pin2;";return {};};}second=Capture([&]{bind(*storage,next);});runtime=std::move(next);}
 if(mode=="null"||mode=="noNotice"||mode=="noPin"){if(!runtime)runtime=std::make_shared<R>();runtime->notice=[&](auto...){effects+="notice3;";};runtime->pin=[&]()->std::shared_ptr<void>{effects+="pin3;";return {};};third=Capture([&]{bind(*storage,runtime);});}lease.reset();std::cout<<"runtime\t"<<kind<<'\t'<<mode<<'\t'<<Hex(first)<<'\t'<<Hex(second)<<'\t'<<Hex(third)<<'\t'<<Hex(effects)<<'\t'<<storage->Borrowed()<<'\n';
 }
}
// 현재 Content 상태를 실제 같은 owner에서 읽는다. cursor 미연결은 그 조회에서만 오류다.
std::string Snapshot(c::RawSurfaceStorage& s){auto& state=s.ContentState();std::uint32_t cursor{};const auto error=Capture([&]{cursor=state.currentCursor();});std::ostringstream out;out<<Hex(error)<<','<<cursor<<','<<state.LocalOwner()<<','<<state.Boss()<<','<<state.NuggetType()<<','<<state.notice<<','<<s.ContentType();return out.str();}
}
// 게임 Frame/GUI 없이 실제 등록/조회/반납만 수행한다.
int main(){try{
 Runtime<c::RawSurfaceDependBindings>("depend",[](auto& s,const auto& b){s.BindDependRuntime(b);});Runtime<c::RawSurfaceGumpBindings>("gump",[](auto& s,const auto& b){s.BindGumpRuntime(b);});Runtime<c::RawSurfaceGumpBindings>("gumpUi",[](auto& s,const auto& b){s.BindGumpUiRuntime(b);});Runtime<c::RawSurfaceContentBindings>("content",[](auto& s,const auto& b){s.BindContentRuntime(b);});
 // 최초 전역/효과 장치의 누락/중복/대여·공통 해제 선행과 현재 DWORD alias를 독립 비교한다.
 for(const auto name:{"valid","noNative","noCursor","noLocal","noType","noCancel","noLocalNotice","noRemote","noSound","repeat","borrowed","containedFirst","retry","stateFirst","processesFirst","copy","preparedReturn","generalReturn"}){const std::string mode=name;auto s=Storage();if(mode!="noNative")Native(*s);const auto before=Snapshot(*s);std::string effects;auto cursor=std::make_shared<std::uint32_t>(0x12345678U),local=std::make_shared<std::uint32_t>(3U),type=std::make_shared<std::uint32_t>(6U);c::RawSurfaceContentDevices canonical{cursor,local,type,{}};canonical.effects.cancelCursor=[&]{effects+="cancel;";throw std::runtime_error("unexpected cancel");};canonical.effects.localNotice=[&](auto){effects+="local;";throw std::runtime_error("unexpected local");};canonical.effects.remoteNotice=[&](auto){effects+="remote;";throw std::runtime_error("unexpected remote");};canonical.effects.sound=[&](auto,auto){effects+="sound;";throw std::runtime_error("unexpected sound");};auto devices=canonical;std::unique_ptr<c::RawSurfaceStorage::Use> lease;if(mode=="borrowed")lease=s->AcquirePrepared();if(mode=="containedFirst")static_cast<void>(s->ContainedUnpop());if(mode=="stateFirst")static_cast<void>(s->ContentState());if(mode=="processesFirst")static_cast<void>(s->Processes());if(mode=="noCursor"||mode=="retry")devices.cursor.reset();if(mode=="noLocal")devices.localOwner.reset();if(mode=="noType")devices.contentType.reset();if(mode=="noCancel")devices.effects.cancelCursor={};if(mode=="noLocalNotice")devices.effects.localNotice={};if(mode=="noRemote")devices.effects.remoteNotice={};if(mode=="noSound")devices.effects.sound={};const auto first=Capture([&]{s->BindContentDevices(devices);if(mode=="repeat")s->BindContentDevices(devices);}),retry=mode=="retry"?Capture([&]{s->BindContentDevices(canonical);}):std::string{};if(mode=="copy")devices={};const auto one=Snapshot(*s);auto* state=&s->ContentState();*cursor=0xf123abcdU;*local=0x80000003U;*type=0x80000006U;s->Authority()->boss=false;s->GameAux()->NuggetType()=0x8000009aU;state->notice=0xf0001234U;s->containedType=42;if(mode=="preparedReturn"){auto use=s->AcquirePrepared();}if(mode=="generalReturn"){auto use=s->Acquire();}const auto two=Snapshot(*s);lease.reset();std::cout<<"content\t"<<mode<<'\t'<<before<<'\t'<<Hex(first)<<'\t'<<Hex(retry)<<'\t'<<one<<'\t'<<two<<'\t'<<(state==&s->ContentState())<<'\t'<<Hex(effects)<<'\t'<<s->Borrowed()<<'\n';
 }
 return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
