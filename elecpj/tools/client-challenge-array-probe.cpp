// 제품 CPP의 가변 배열 할당/해제와 부분 실패를 콘솔에서 직접 관측한다.
#include "client/ClientChallengeGlobals.h"
#include <algorithm>
#include <cstring>
#include <iomanip>
#include <iostream>
#include <limits>
#include <new>
#include <sstream>
#include <vector>
namespace { // allocator 입력만 고정하며 제품 반환값이나 쓰기를 대체하지 않는다.
bool failAllocation=false; // 선택된 nothrow BYTE 배열의 실제 NULL 실패를 공급한다.
}
// 미작성 BYTE의 독립 입력 A5와 nothrow 실패를 제품의 실제 new[] 경계에 공급한다.
void* operator new[](std::size_t size,const std::nothrow_t&) noexcept { if(failAllocation)return nullptr;try{void* memory=::operator new[](size);if(size)std::memset(memory,0xa5,size);return memory;}catch(...){return nullptr;} }
namespace { // 각 입력은 공개 메서드를 호출하고 실제 전체 BYTE만 출력한다.
using Owner=netstorm::client::ClientChallengeGlobals; // 제품 장기 owner의 별칭이다.
// 비정렬 독립 입력의 DWORD 네 BYTE만 작성한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // x86 입력 폭이다.
// 빈 실제 배열은 '-'로 표시하고 존재 여부/길이는 별도 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 미작성 꼬리도 포함한다.
// 한 입력에서 앞서 성공한 할당/해제를 실패 뒤에도 그대로 관측한다.
void Run(const std::string& name) {
    failAllocation=false;Owner owner;std::vector<std::uint8_t> storage(30,0xcc);auto header=std::span(storage).subspan(3,24);std::string result;bool failed=false;std::span<std::uint8_t> cs;
    // 반환 토큰은 관측 문자열에만 추가하고 다음 호출의 포인터 입력은 독립 상수다.
    const auto allocate=[&](std::size_t size){const auto token=owner.AllocateArray(size);if(!result.empty())result+=',';result+=std::to_string(token);return token;};
    try {
        if(name=="zero")allocate(0);
        else if(name=="sequence"){allocate(1);allocate(16);allocate(0);}
        else if(name=="failure"||name=="retry"){failAllocation=true;allocate(8);failAllocation=false;if(name=="retry")allocate(8);}
        else if(name=="huge")allocate(std::numeric_limits<std::size_t>::max());
        else {
            allocate(8);allocate(12);
            if(name=="independent"||name=="reset"||name=="cs-header"){owner.Prepare([]{});cs=owner.Bytes();if(name=="cs-header"){storage.clear();header=cs.subspan(17,24);std::fill(header.begin(),header.end(),std::uint8_t{0xcc});}if(name=="reset"){owner.Prepare([]{});owner.Current()=0;owner.Prepare([]{});}}
            if(name=="current-invalid")owner.Current()=99;
            if(name=="alias"){allocate(30);header=owner.ArrayBytes(3).subspan(3,24);std::fill(header.begin(),header.end(),std::uint8_t{0xcc});}
            Put(header,0,name=="clear-none"||name=="clear-second"?0:name=="bad-first"?99:1);
            Put(header,4,name=="clear-none"||name=="clear-first"?0:name=="duplicate"?1:name=="bad-second"?99:2);
            if(name=="failure-existing"){failAllocation=true;allocate(7);failAllocation=false;allocate(1);}
            else if(name=="independent"||name=="reset"||name=="current-invalid"||name=="unwritten"){owner.ArrayBytes(1)[3]=77;}
            else if(name=="missing-zero")owner.ArrayBytes(0);
            else if(name=="missing-large")owner.ArrayBytes(99);
            else if(name=="short")owner.ClearArray(header.first(15));
            else {
                owner.ClearArray(header);
                if(name=="twice")owner.ClearArray(header);
                if(name=="freed-retry"){Put(header,0,1);owner.ClearArray(header);}
                if(name=="after-free")allocate(3);
            }
        }
    }catch(...){failed=true;}failAllocation=false;
    std::cout<<"case\t"<<name<<'\t'<<failed<<'\t'<<owner.Current()<<'\t'<<(result.empty()?"-":result)<<'\n';
    std::cout<<"header\t"<<Hex(header)<<"\nstorage\t"<<Hex(storage)<<'\n';
    for(unsigned token=1;token<=4;++token){try{const auto bytes=owner.ArrayBytes(token);std::cout<<"array\t"<<token<<"\t1\t"<<bytes.size()<<'\t'<<Hex(bytes)<<'\n';}catch(...){std::cout<<"array\t"<<token<<"\t0\t0\t-\n";}} // 해제된 span을 읽지 않고 등록 조회로 존재를 관측한다.
    std::cout<<"cs\t"<<(cs.empty()?"-":Hex(cs))<<'\n';
}
}
// 독립25입력은 창/게임/소켓 없이 같은 제품 본문을 실행한다.
int main() { try{for(const auto name:{"zero","sequence","failure","retry","huge","clear-none","clear-first","clear-second","clear-both","duplicate","bad-first","bad-second","short","twice","freed-retry","after-free","alias","cs-header","independent","reset","current-invalid","unwritten","failure-existing","missing-zero","missing-large"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} } // 원문 예외는 각 사례에서만 관측한다.
