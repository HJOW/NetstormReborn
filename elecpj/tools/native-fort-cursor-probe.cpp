// 실제 내부 NativeContentCursor 정의를 같은 번역 단위에 포함해 공개 생성/Current/Next만 관측한다.
#include "client/NativeFortSnapshot.cpp"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 제품 정의/가시성은 바꾸지 않고 독립 물리 입력만 준비한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 이름공간의 별칭이다.
// 입력의 지정 폭만 낮은 BYTE부터 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,unsigned width=4) { for(unsigned byte=0;byte<width;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 이웃 필드는 보존한다.
// trace/관측 문자열을 행 구분자 없이 기록한다.
std::string Hex(std::string_view value) { if(value.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:value)out<<std::setw(2)<<unsigned(static_cast<unsigned char>(byte));return out.str(); } // NUL도 보존한다.
// 실제 SID를 독립 입력의 부모/네 후보 역할로만 바꾼다.
unsigned Role(o::Sid value,const std::array<o::Sid,5>& ids) { if(!value.value)return 0;for(unsigned index=0;index<ids.size();++index)if(value==ids[index])return index+1;return 99; } // 호스트 할당 번호 자체는 비교하지 않는다.
// 한 내용물 또는 공간 cursor의 실제 후보 순서를 관측한다.
void Run(const std::string& name) {
    auto game=std::make_shared<c::ClientGameplayGlobals>();std::vector<o::RiftTypeRecord> types(188);for(auto& type:types){type.footX=1;type.footY=1;}std::vector<o::RiftTypeFrames> frames;for(unsigned type=0;type<188;++type)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(188);auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());std::array<o::Sid,5> ids;for(auto& sid:ids)sid=storage->pool.Allocate(); // 실제 장기 Pool에 다섯 독립 슬롯만 할당한다.
    const auto raw=[&](unsigned index){return storage->pool.AllocatedBytes(ids[index]);};Put(raw(0),6,ids[1].value,2);for(unsigned index=1;index<5;++index){Put(raw(index),4,index==4?0:ids[index+1].value,2);raw(index)[10]=index<3?7:6;raw(index)[11]=4;} // 앞의 다른 TYPE를 건너뛰고 뒤의 두 내용물을 반환한다.
    std::string trace,sequence;std::optional<std::string> detail;storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(name=="dead-head")Put(raw(0),6,ids[4].value,2);if(name=="dead-type")storage->containedType=7;if(name=="dead-throw")throw 1;});bool failed=false;
    const auto add=[&](o::Sid sid){sequence+=std::to_string(Role(sid,ids))+",";};
    try {
        if(name.starts_with("space-")){
            for(unsigned index=1;index<5;++index){raw(index)[10]=70;Put(raw(index),4,0,2);Put(raw(index),14,std::bit_cast<std::uint32_t>(float(index==4?20:15+index)));Put(raw(index),18,std::bit_cast<std::uint32_t>(float(index==4?23:17)));}Put(raw(1),4,ids[2].value,2);Put(raw(2),4,ids[3].value,2);storage->hash.Cell(0,16,17)=ids[1].value;storage->hash.Cell(1,10,11)=ids[4].value;
            o::FortChunkSaveArea area{15,16,22,24};if(name=="space-fraction")area={15.75F,16.25F,17.00001F,17.00001F};if(name=="space-negative")area={-0.75F,-0.75F,17,17};if(name=="space-boundary")area={255,255,256,256};const auto lower=c::RawCursorPosition::TruncatePoint({area.left,area.top}),upper=c::RawCarrierDropPoint::Snap({area.right,area.bottom});o::RawSquidFinder finder(storage->pool,storage->hash,storage->types);auto current=finder.Begin({o::FortSaveCoordinate(lower[0]),o::FortSaveCoordinate(lower[1]),o::FortSaveCoordinate(upper[0]),o::FortSaveCoordinate(upper[1])},0);unsigned step=0;
            while(current.value){add(current);if(!step++){if(name=="space-move")Put(raw(2),14,std::bit_cast<std::uint32_t>(250.0F));if(name=="space-remove")storage->hash.Cell(1,10,11)=0;if(name=="space-type")raw(2)[10]=255;}current=finder.Next();} // 아직 읽지 않은 후보/버킷의 현재 입력만 바꾼다.
        }else{
            std::uint32_t parent=ids[0].value;if(name=="empty")Put(raw(0),6,0,2);if(name=="wide-type")storage->containedType=0x106;if(name=="all-other")storage->containedType=8;if(name=="free")raw(3)[11]=1;if(name=="bad-parent")parent=storage->pool.Capacity();if(name=="wide-parent")parent=65536;if(name=="zero-parent")parent=0;if(name=="bad-next")Put(raw(3),4,32768,2);if(name=="cycle")Put(raw(4),4,ids[3].value,2);
            if(name.starts_with("dead")){raw(0)[11]|=2;game->finder.checkingDead=name=="dead-high"?std::uint32_t{0x80000000}:std::uint32_t{1};game->Authority()->boss=name=="dead-boss";}c::NativeContentCursor cursor(storage,game,parent);unsigned step=0;
            if(name=="nested"){c::NativeContentCursor other(storage,game,parent);add(o::Sid{static_cast<std::uint16_t>(other.Current())});cursor.Next();add(o::Sid{static_cast<std::uint16_t>(cursor.Current())});add(o::Sid{static_cast<std::uint16_t>(other.Current())});other.Next();add(o::Sid{static_cast<std::uint16_t>(other.Current())});}
            else while(cursor.Current()){add(o::Sid{static_cast<std::uint16_t>(cursor.Current())});if(!step++){if(name=="saved-next")Put(raw(3),4,0,2);if(name=="saved-head")Put(raw(0),6,0,2);if(name=="changed-type")storage->containedType=7;if(name=="changed-candidate")raw(4)[10]=7;}cursor.Next();} // 다음 링크는 제품 cursor가 먼저 저장한 값을 사용한다.
        }
    }catch(...){failed=true;}
    std::cout<<"case\t"<<name<<'\t'<<failed<<'\t'<<Hex(sequence)<<'\t'<<Hex(trace)<<'\t'<<storage->containedType<<'\n';
}
}
// 게임/World/화면을 만들지 않고 실제 cursor만 실행한다.
int main() { try{for(const auto name:{"normal","empty","wide-type","all-other","free","bad-parent","wide-parent","zero-parent","bad-next","cycle","dead","dead-high","dead-boss","dead-head","dead-type","dead-throw","saved-next","saved-head","changed-type","changed-candidate","nested","space-normal","space-fraction","space-negative","space-boundary","space-move","space-remove","space-type"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
