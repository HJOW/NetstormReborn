// 실제 cpppj CameraRig의 생성·목표·프레임과 카메라 저장 순서를 관측한다.
#include "client/NativeCameraRig.h"
#include <bit>
#include <cstdio>
#include <iostream>
#include <memory>
#include <vector>

// 실제 내장 물리와 현재 카메라·갱신 상자·분모 호출을 한 행으로 기록한다.
static void Output(const char* label,const netstorm::client::NativeCameraRig& rig,const netstorm::client::MetaProjectionCamera& camera,std::uint32_t refresh,std::uint32_t rebuild,const std::vector<int>& denominators) {
    std::cout<<label<<'\t'<<std::bit_cast<std::uint32_t>(camera.height)<<'\t'<<camera.animating<<'\t'<<refresh<<'\t'<<rebuild<<'\t';
    // 분모 목록이 비면 '-'를, 아니면 기록한 분모들을 쉼표로 이어 출력한다.
    if(denominators.empty())std::cout<<'-';else for(auto value:denominators)std::cout<<value<<',';std::cout<<'\t';
    for(auto byte:rig.Fields())std::printf("%02x",static_cast<unsigned>(byte));std::cout<<'\n'; // 패딩을 포함한 0x70 물리를 보존한다.
}
// Host Kill에 도달하기 전까지 현재 높이와 새 목표를 관측한다.
int main(){using namespace netstorm::client;double now=0;std::uint32_t fast=0,type=53,refresh=0,rebuild=0;MetaProjectionCamera camera=CreateMetaProjectionCamera();camera.height=10;std::vector<int> denominators;NativeCameraRigHooks hooks;hooks.denominator=[&](auto value){denominators.push_back(value);};
 auto rig=std::make_unique<NativeCameraRig>(-12,0,NativeCameraRigGlobals{camera,{now,fast,camera.height},type,refresh,rebuild},hooks);Output("created",*rig,camera,refresh,rebuild,denominators);now=0.1;rig->RunFrame();Output("frame",*rig,camera,refresh,rebuild,denominators);rig->Target(4);Output("retarget",*rig,camera,refresh,rebuild,denominators);now=0.2;rig->RunFrame();Output("next",*rig,camera,refresh,rebuild,denominators);rig.reset();std::cout<<"destroy\t"<<camera.animating<<'\n';}
