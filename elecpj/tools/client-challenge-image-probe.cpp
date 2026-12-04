// 제품 CS 이미지의 깊은 복사/변환·실패 경계를 실제 공개 메서드로 관측한다.
#include "client/ClientChallengeGlobals.h"
#include <algorithm>
#include <cstring>
#include <iomanip>
#include <iostream>
#include <new>
#include <sstream>
#include <vector>
namespace { // 선택한 nothrow 할당만 실패시켜 이미 작성한 실제 물리를 관측한다.
unsigned allocation=0,failAt=0; // 같은 사례의 실제 BYTE 할당 순번과 실패할 한 순번이다.
}
// 미작성 A5 입력과 선택된 NULL만 공급하고 실제 throwing 할당/delete[] 쌍을 유지한다.
void* operator new[](std::size_t size,const std::nothrow_t&) noexcept { if(++allocation==failAt)return nullptr;try{void* memory=::operator new[](size);if(size)std::memset(memory,0xa5,size);return memory;}catch(...){return nullptr;} }
namespace { // 입력 헤더/bitmap만 구성하며 제품 출력은 다시 계산하지 않는다.
using Owner=netstorm::client::ClientChallengeGlobals; // 같은 제품 owner의 짧은 이름이다.
// 독립 비정렬 헤더의 지정 DWORD만 작성한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 낮은 BYTE 순서다.
// 실제 전체 바이트와 미선택/빈 입력을 행의 길이와 함께 출력한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 원문 미작성 꼬리도 포함한다.
// 실제 배열에 독립 입력 색을 작성하고 그 토큰만 반환한다.
std::uint32_t Seed(Owner& owner,unsigned size,unsigned first) { const auto token=owner.AllocateArray(size);auto bytes=owner.ArrayBytes(token);for(unsigned at=0;at<size;++at)bytes[at]=static_cast<std::uint8_t>(first+at);return token; } // 기대 복사값은 제품이 작성한다.
// 진단 복귀/할당 실패에도 같은 두 헤더와 모든 실제 등록 배열을 관측한다.
void Run(const std::string& name) {
    allocation=failAt=0;Owner owner;std::vector<std::uint8_t> targetStorage(30,0xcc),sourceStorage(30,0xdd);auto target=std::span(targetStorage).subspan(3,24);auto source=std::span(sourceStorage).subspan(3,24);std::string trace;bool failed=false;
    for(auto header:{target,source}){Put(header,0,0);Put(header,4,0);Put(header,8,2);Put(header,12,3);Put(header,16,77);} // 살아 있는 크기/옛 shapeSize를 독립 입력한다.
    netstorm::o::TerrainBitmapImage bitmap{4,3,{0,0,0,0,0,7,7,0,0,0,0,0}}; // 오른쪽/아래 crop과 왼쪽/위 여백을 구분한다.
    // 같은 진단이 호출되면 현재 원문 헤더/TYPE/외곽 입력만 바꾼다.
    std::function<void(std::string_view,std::uint32_t)> assertion=[&](auto expression,auto line){trace+=std::string(expression)+":"+std::to_string(line)+";";if(name=="convert-assert-failure")throw 1;if(name=="convert-assert-mutate"){Put(target,4,0);bitmap.width=99;bitmap.pixels.assign(1,255);owner.CameraAnimatorType()=9;}};
    if(name=="convert-no-assert")assertion={};
    if(name.starts_with("copy-")){
        if(name!="copy-empty"&&name!="copy-shape-only"){Put(source,0,Seed(owner,name=="copy-short-bits"?5:6,10));}
        if(name!="copy-empty"&&name!="copy-bits-only"){Put(source,4,Seed(owner,name=="copy-short-shape"?4:7,30));Put(source,16,name=="copy-shape-zero"?0:name=="copy-shape-negative"?0xffffffffU:7);}
        if(name=="copy-target-owned"){Put(target,0,Seed(owner,3,60));Put(target,4,Seed(owner,4,70));}
        if(name=="copy-source-bad-bits")Put(source,0,99);
        if(name=="copy-source-bad-shape")Put(source,4,99);
        if(name=="copy-zero-bits")Put(source,8,0);
        if(name=="copy-wrapped-size"){Put(source,8,0x80000001U);Put(source,12,2);}
        if(name=="copy-self")source=target=source;
        if(name=="copy-overlap")target=source.subspan(4,20);
        if(name=="copy-target-short")target=target.first(15);
        if(name=="copy-source-short")source=source.first(11);
        if(name=="copy-fail-bits")failAt=allocation+1;
        if(name=="copy-fail-shape")failAt=allocation+2;
    }else{
        if(name=="convert-owned"||name=="convert-no-assert"||name=="convert-assert-failure"||name=="convert-assert-mutate"){Put(target,0,Seed(owner,3,60));Put(target,4,Seed(owner,4,70));}
        if(name=="convert-empty")std::fill(bitmap.pixels.begin(),bitmap.pixels.end(),std::uint8_t{0});
        if(name=="convert-bad-size")bitmap.pixels.pop_back();
        if(name=="convert-zero-size"){bitmap.width=bitmap.height=0;bitmap.pixels.clear();}
        if(name=="convert-negative")bitmap.width=-4;
        if(name=="convert-short-4")target=target.first(4);
        if(name=="convert-short-12")target=target.first(12);
        if(name=="convert-short-16")target=target.first(16);
        if(name=="convert-fail-bits")failAt=allocation+1;
        if(name=="convert-fail-shape")failAt=allocation+2;
        if(name=="convert-types"){owner.IslandAnimatorType()=0xffffffffU;owner.CameraAnimatorType()=65537;owner.Prepare([]{});owner.Prepare([]{});}
    }
    try{if(name.starts_with("copy-"))owner.CopyImage(target,source,assertion);else owner.ConvertImage(target,bitmap,name!="convert-uncropped",assertion);}catch(...){failed=true;}failAt=0;
    std::cout<<"case\t"<<name<<'\t'<<failed<<'\t'<<allocation<<'\t'<<owner.IslandAnimatorType()<<'\t'<<owner.CameraAnimatorType()<<'\t'<<(trace.empty()?"-":Hex({reinterpret_cast<const std::uint8_t*>(trace.data()),trace.size()}))<<'\n';
    std::cout<<"target\t"<<Hex(target)<<"\nsource\t"<<Hex(source)<<"\ntargetStorage\t"<<Hex(targetStorage)<<"\nsourceStorage\t"<<Hex(sourceStorage)<<'\n';
    for(unsigned token=1;token<=8;++token){try{const auto bytes=owner.ArrayBytes(token);std::cout<<"array\t"<<token<<"\t1\t"<<bytes.size()<<'\t'<<Hex(bytes)<<'\n';}catch(...){std::cout<<"array\t"<<token<<"\t0\t0\t-\n";}} // 해제 포인터는 span으로 읽지 않는다.
}
}
// 복사19/변환16의 독립 입력을 창 없이 제품 본문에 공급한다.
int main() { try{for(const auto name:{"copy-empty","copy-bits-only","copy-shape-only","copy-both","copy-target-owned","copy-self","copy-overlap","copy-short-bits","copy-short-shape","copy-source-bad-bits","copy-source-bad-shape","copy-shape-zero","copy-shape-negative","copy-zero-bits","copy-wrapped-size","copy-target-short","copy-source-short","copy-fail-bits","copy-fail-shape","convert-cropped","convert-uncropped","convert-empty","convert-owned","convert-no-assert","convert-assert-failure","convert-assert-mutate","convert-bad-size","convert-zero-size","convert-negative","convert-short-4","convert-short-12","convert-short-16","convert-fail-bits","convert-fail-shape","convert-types"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} } // 모든 예외/부분 상태를 사례별로 출력한다.
