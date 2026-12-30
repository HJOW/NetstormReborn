// 독립 제품 공장의 두 번 부모 조회와 실제 Kernel 소유권을 관측한다.
#include "client/NativeCameraRig.h"
#include "o/SquidFactory.h"
#include "o/SquidUnpop.h"
#include "FormTypeInputs.h"
#include <bit>
#include <cstring>
#include <iostream>
#include <vector>
// 실제 Kernel과 객체 풀을 만들어 카메라 Rig 공장의 부모 조회와 소유 관계를 출력한다.
int main(){
 using namespace netstorm::o;using namespace netstorm::client;
 bool server=false;SidPool pool(OriginalEdition::Patch1078,32768,false,&server);auto types=netstorm::test::MakeFormTypeInputs(188);SquidFactory factory(pool,types);SquidHash hash;std::vector<std::uint8_t> spots(65536);SquidUnpop unpop(pool,hash,spots);RawSquidDestroy destroy(pool,unpop,types);Kernel kernel;SquidProcessState state;SquidProcessHost host(pool,types,kernel,destroy,state);
 auto parent=factory.Create(74,2);double now=0;std::uint32_t fast=0,type=53,refresh=0,rebuild=0;auto camera=CreateMetaProjectionCamera();std::vector<std::uint32_t> owners;std::size_t next=0;NativeCameraRigGlobals globals{camera,{now,fast,camera.height},type,refresh,rebuild};NativeCameraRigHooks hooks;
 hooks.currentObject=[&]{return owners.at(next++);};hooks.raw=[&](auto sid)->std::span<const std::uint8_t>{return pool.Slot(Sid{static_cast<std::uint16_t>(sid)});};hooks.kernel=[&]()->Kernel&{return kernel;};hooks.host=[&]()->SquidProcessHost&{return host;};hooks.denominator=[](auto){};
 owners={parent.value,parent.value};RetargetNativeCameraRig(-12,0,globals,hooks);auto* rig=dynamic_cast<NativeCameraRig*>(kernel.Get(1));std::cout<<"create\t"<<next<<'\t'<<camera.animating<<'\t'<<(rig!=nullptr)<<'\t'<<rig->Parent().value<<'\n';
 owners={parent.value};next=0;RetargetNativeCameraRig(-50,4,globals,hooks);std::cout<<"reuse\t"<<next<<'\t'<<camera.animating<<'\t'<<(rig==kernel.Get(1))<<'\t'<<[&]{float value;std::memcpy(&value,rig->Fields().data()+0x18,sizeof(value));return value;}()<<'\n';
 owners={static_cast<std::uint32_t>(parent.value)+1,0};next=0;RetargetNativeCameraRig(-12,0,globals,hooks);std::cout<<"missing\t"<<next<<'\t'<<camera.animating<<'\t'<<(kernel.Get(2)==nullptr)<<'\n';host.Kill(*rig,0);std::cout<<"destroy\t"<<camera.animating<<'\n';
}
