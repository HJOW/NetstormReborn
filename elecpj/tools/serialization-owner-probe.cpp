// 공개 Storage 직렬화 owner 결합과 현재 loadingDepth 참조만 실제 CPP로 관측한다.
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 게임/World/자산 원본을 생성하거나 수정하지 않는다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 공개 형식이다.
// 선택된 첫 오류의 UTF-8 BYTE를 기록한다.
std::string Hex(std::string_view text){if(text.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(unsigned char value:text)out<<std::setw(2)<<unsigned(value);return out.str();}
template<class F>std::string Capture(F&& work){try{work();return {};}catch(const std::exception& error){return error.what();}} // 앞선 효과는 그대로 둔다.
// 실제 Source 없는 장기 저장소다.
std::shared_ptr<c::RawSurfaceStorage> Storage(){std::vector<o::RiftTypeRecord> types(188);std::vector<o::RiftTypeFrames> frames;for(unsigned i=0;i<188;++i)frames.emplace_back(std::vector<o::FrameCode>{});return std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,std::vector<o::SquidDisplayShape>(188));}
}
// 네 전체 DWORD/Native 유무/각 첫 대여 순서를 독립 owner로 실행한다.
int main(){try{
 for(const bool native:{false,true})for(const std::uint32_t value:{0U,1U,0x80000000U,0xffffffffU})for(const auto name:{"normal","null","repeat","other","borrowed","sameBorrowed","retryAfterRelease","generalAfterBound","preparedAfterBound","preparedBefore","generalBefore","nullAfterBound"}){ // 다른 전역과 외곽 효과도 함께 관찰한다.
  const std::string mode=name;auto s=Storage();unsigned calls{};if(native)s->BindTransmissionDevices({[&](auto){++calls;throw std::runtime_error("unselected broadcast");},[&](auto)->bool{++calls;throw std::runtime_error("unselected connection");},[&](auto,auto){++calls;throw std::runtime_error("unselected send");}});auto globals=std::make_shared<o::FortSerializationGlobals>(),other=std::make_shared<o::FortSerializationGlobals>();globals->loadingDepth=value;globals->version=0x12345678U;globals->scope=3;globals->ownerSavedMask=0xf123abcdU;globals->battleSavedMask=0x81234567U;const auto before=s->LoadingDepth();std::unique_ptr<c::RawSurfaceStorage::Use> lease;if(mode=="sameBorrowed")s->BindSerializationGlobals(globals);if(mode=="sameBorrowed"||mode=="borrowed"||mode=="retryAfterRelease")lease=s->AcquirePrepared();if(mode=="preparedBefore"){auto use=s->AcquirePrepared();}if(mode=="generalBefore"){auto use=s->Acquire();}
  const auto first=Capture([&]{s->BindSerializationGlobals(mode=="null"?nullptr:globals);if(mode=="repeat")s->BindSerializationGlobals(globals);if(mode=="other")s->BindSerializationGlobals(other);if(mode=="nullAfterBound")s->BindSerializationGlobals(nullptr);});std::string retry;if(mode=="null")retry=Capture([&]{s->BindSerializationGlobals(globals);});if(mode=="retryAfterRelease"){lease.reset();retry=Capture([&]{s->BindSerializationGlobals(globals);});}const auto one=s->LoadingDepth(),written=value^0xa5a55a5aU;s->LoadingDepth()=written;const auto writtenRead=s->LoadingDepth(),globalWritten=globals->loadingDepth;const bool alias=&s->LoadingDepth()==&globals->loadingDepth;globals->loadingDepth=value+7U;const auto two=s->LoadingDepth();if(mode=="generalAfterBound"){auto use=s->Acquire();}if(mode=="preparedAfterBound"){auto use=s->AcquirePrepared();}const auto after=s->LoadingDepth();const auto sameError=Capture([&]{s->BindSerializationGlobals(globals);}),otherError=Capture([&]{s->BindSerializationGlobals(other);});std::cout<<native<<'\t'<<value<<'\t'<<mode<<'\t'<<before<<'\t'<<Hex(first)<<'\t'<<Hex(retry)<<'\t'<<one<<'\t'<<writtenRead<<'\t'<<globalWritten<<'\t'<<alias<<'\t'<<two<<'\t'<<after<<'\t'<<Hex(sameError)<<'\t'<<Hex(otherError)<<'\t'<<globals->version<<','<<globals->scope<<','<<globals->ownerSavedMask<<','<<globals->battleSavedMask<<'\t'<<s->Borrowed()<<','<<s->Generation()<<','<<s->UsesNativeTransmissionDevices()<<','<<calls<<'\n';
 }
 return 0;
}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}}
