// 실제 NoWorld 저장 가상 조회를 현재 Pool/TYPE/Hash/frames와 공개 API로 관측한다.
#include "client/NativeFortSaveVirtual.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawAltarSacrifice.h"
#include "o/RawDaisRegular.h"
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 입력만 구성하고 가상 분배/조회 결과는 CPP 제품이 계산한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 이름공간의 별칭이다.
// 지정한 현재 슬롯의 비정렬 DWORD를 낮은 BYTE부터 기록한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 주변 BYTE는 보존한다.
// 현재 선택 슬롯과 진단 문자열의 전체 바이트를 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // NUL도 지우지 않는다.
// 진단 trace를 탭/줄 구분자와 분리한다.
std::string Hex(std::string_view value) { return Hex({reinterpret_cast<const std::uint8_t*>(value.data()),value.size()}); }
// 한 독립 외곽 입력을 실제 저장소에 설치해 네 공개 가상 조회 중 하나만 선택한다.
void Run(const std::string& name) {
    std::vector<o::RiftTypeRecord> types(188);for(auto& type:types){type.footX=1;type.footY=1;} // 현재 TYPE 물리와 발자국을 제공하며 게임 자산은 요구하지 않는다.
    std::vector<o::RiftTypeFrames> frames;for(unsigned type=0;type<188;++type)frames.emplace_back(std::vector<o::FrameCode>(160,{'A',0,0,0})); // Count의 현재 코드만 외부 입력으로 제공한다.
    auto globals=std::make_shared<o::RawGameAuxState>();std::vector<o::SquidDisplayShape> shapes(188);c::RawSurfaceStorage storage(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,{},globals);c::NativeFortSaveVirtual body(storage,*globals);
    const auto sid=storage.pool.Allocate(),other=storage.pool.Allocate();auto raw=storage.pool.AllocatedBytes(sid),second=storage.pool.AllocatedBytes(other);raw[10]=70;raw[11]=0xe8;Put(raw,0,0x501dd0);Put(raw,36,0);raw[20]=4;second[10]=165;second[11]=8;Put(second,0,o::kPatchDaisVtable);Put(second,36,0);Put(raw,14,std::bit_cast<std::uint32_t>(16.0F));Put(raw,18,std::bit_cast<std::uint32_t>(17.0F));Put(second,14,std::bit_cast<std::uint32_t>(16.0F));Put(second,18,std::bit_cast<std::uint32_t>(17.0F));
    std::string trace;std::optional<std::string> detail;storage.BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(name=="content-flip")raw[20]=0x20;if(name=="content-throw")throw 1;});
    unsigned method=0;auto selected=sid;
    if(name=="object-block")storage.types[70].flags1=0x20000000;
    if(name.starts_with("reject")){const std::array<std::uint32_t,9> tables{0x5070c0,0x508cc8,0x5092d0,0x5096a0,0x509758,0x509810,0x50a8e8,0x50db78,0x50ee08};Put(raw,0,tables.at(std::stoul(name.substr(6))));raw[10]=255;} // 0 반환 전에 TYPE를 읽지 않는 분기를 관측한다.
    if(name.starts_with("balloon")){Put(raw,0,name=="balloon-second"?0x504198U:0x5040c0U);Put(raw,36,name=="balloon-negative"?0xffffffffU:name=="balloon-last"?159:name=="balloon-past"?160:0);if(name=="balloon-short")storage.frames.clear();}
    if(name.starts_with("content")){method=1;raw[20]=name=="content-zero"?0:name=="content16"?16:name=="content32"?32:name=="content52"?52:name=="content80"||name=="content-flip"||name=="content-throw"?128:4;}
    if(name.starts_with("has")){method=2;if(name=="has-free")raw[11]=1;}
    if(name.starts_with("level")||name.starts_with("dais")||name.starts_with("altar"))method=3;
    if(name=="object-type"||name=="has-type"||name=="level-type")raw[10]=255;
    if(name=="object-unknown"||name=="level-unknown")Put(raw,0,0x12345678);
    if(name=="level-zero")selected={0};if(name=="level-capacity")selected={static_cast<std::uint16_t>(storage.pool.Capacity())};if(name=="level-free")raw[11]=1;
    if(name.starts_with("dais")){raw[10]=165;Put(raw,0,o::kPatchDaisVtable);const auto frame=name=="dais63"?63:name=="dais64"?64:name=="dais119"?119:name=="dais120"?120:name=="dais-negative"?0xffffffffU:name=="dais-end"?160:0;Put(raw,36,frame);if(name=="dais-N"||name=="dais-M"||name=="dais-L"){auto codes=std::vector<o::FrameCode>(160,{'A',0,0,0});codes[0].side=static_cast<std::uint8_t>(name.back());storage.frames[165]=o::RiftTypeFrames(std::move(codes));}}
    if(name.starts_with("altar")){raw[10]=164;Put(raw,0,o::kPatchAltarVtable);Put(raw,4,0);if(name!="altar-none"){storage.hash.Cell(name=="altar-surface"?0:1,name=="altar-surface"?16:8,name=="altar-surface"?17:8)=other.value;}if(name=="altar-surface")storage.types[165].flags2=2;if(name=="altar-skip")second[10]=166;if(name=="altar-changed"){globals->DaisType()=166;second[10]=166;}if(name=="altar-type")globals->DaisType()=0xffffffffU;if(name=="altar-nan")Put(raw,14,0x7fc00000);if(name=="altar-range")Put(raw,18,0x4f000000);if(name=="altar-cycle"){globals->DaisType()=164;storage.hash.Cell(1,8,8)=sid.value;}}
    bool failed=false;std::uint32_t value=0,recovery=0;
    try{value=method==0?body.ObjectRobust(selected):method==1?body.ContentRobust(selected):method==2?body.HasLevel(selected):body.Level(selected);}catch(...){failed=true;}
    if(name=="altar-cycle"){Put(raw,0,0x501dd0);recovery=body.Level(sid);} // 예외 복귀 뒤 같은 adapter의 호스트 순환 표식이 반납됐는지 관측한다.
    std::cout<<"case\t"<<name<<'\t'<<method<<'\t'<<failed<<'\t'<<value<<'\t'<<recovery<<'\t'<<globals->DaisType()<<'\t'<<(trace.empty()?"-":Hex(trace))<<'\n'<<"raw\t"<<Hex(storage.pool.Slot(sid))<<'\n'<<"other\t"<<Hex(storage.pool.Slot(other))<<'\n';
}
}
// 모든 독립 입력을 같은 실제 CPP 본문으로 진행하고 게임/창/World는 실행하지 않는다.
int main() { try{for(const auto name:{"object-normal","object-block","object-type","object-unknown","reject0","reject1","reject2","reject3","reject4","reject5","reject6","reject7","reject8","balloon-normal","balloon-second","balloon-negative","balloon-last","balloon-past","balloon-short","content-zero","content4","content16","content32","content52","content80","content-flip","content-throw","has-normal","has-free","has-type","level-normal","level-free","level-zero","level-capacity","level-type","level-unknown","dais-N","dais-M","dais-L","dais63","dais64","dais119","dais120","dais-negative","dais-end","altar-none","altar-found","altar-surface","altar-skip","altar-changed","altar-type","altar-nan","altar-range","altar-cycle"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
