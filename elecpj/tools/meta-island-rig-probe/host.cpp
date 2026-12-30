// 실제 CPP ProcessHost·Kernel과 CS 이미지의 복사 및 반납을 관측한다.
#include "client/NativeIslandRig.h"
#include "o/SquidFactory.h"
#include "o/SquidUnpop.h"
#include "FormTypeInputs.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <vector>
using namespace netstorm::client;using namespace netstorm::o;
// 선택한 폭의 x86 필드를 기록한다.
void Put(std::span<std::uint8_t> b,std::size_t at,std::uint32_t v,std::size_t width=4){for(std::size_t i=0;i<width;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 원문 모든 바이트를 관측한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str();}
// 실제 ProcessHost와 Kernel을 구성해 섬 Rig를 붙이고 CS 이미지 복사와 반납을 출력한다.
int main(){bool server=false;SidPool pool(OriginalEdition::Patch1078,32768,false,&server);auto types=netstorm::test::MakeFormTypeInputs(188);SquidFactory factory(pool,types);SquidHash hash;std::vector<std::uint8_t> spots(65536);SquidUnpop unpop(pool,hash,spots);RawSquidDestroy destroy(pool,unpop,types);Kernel kernel;SquidProcessState state;SquidProcessHost host(pool,types,kernel,destroy,state);ClientChallengeGlobals cs;cs.Prepare([]{});auto source=cs.Participant(2).subspan(0xbc,20);auto token=cs.AllocateArray(1);cs.ArrayBytes(token)[0]=73;Put(source,0,token);Put(source,8,1);Put(source,12,1);auto object=factory.Create(74,2);auto raw=pool.AllocatedBytes(object);raw[10]=108;Put(raw,0xc,2,2);
 RawCameraViewState renderer;InitializeCameraView(renderer);ScreenRect viewport{0,0,800,600};std::int32_t width=800,height=600;std::uint32_t zero=0,capacity=32768,end=70,fast=0;bool metamap=true,boss=false;double now=0;std::vector<std::uint8_t> zones(51*144);NativeMetaDisplayGlobals display{cs,zero,zero,zero,zero,capacity,zero,zero,zero,zero,zero,{renderer,viewport,width,height}};NativeMetaPollGlobals meta{display,zones,zero,zero,end,RawCheckingFlag{},metamap,boss};NativeIslandRigGlobals globals{meta,{now,fast,cs.Projection().camera.height}};NativeIslandRigHooks h;h.object.raw=[&](auto sid)->std::span<std::uint8_t>{return pool.AllocatedBytes(Sid{static_cast<std::uint16_t>(sid)});};h.object.unpop=[](auto,auto){};h.object.move=[](auto,float,float,auto){};
 auto* rig=FindOrCreateNativeIslandRig(host,kernel,object,0,0,[&]{return globals;},h);auto pid=kernel.Find(*rig);std::cout<<"attached\t"<<pid<<'\t'<<Hex(rig->Fields())<<'\t'<<Hex(raw)<<'\n';std::cout<<"reuse\t"<<(rig==FindOrCreateNativeIslandRig(host,kernel,object,-12,0,[&]{return globals;},h))<<'\n';EnterNativeParticipantRig(*rig,false,30);now=0.1;kernel.RunFrame();std::cout<<"progress\t"<<(kernel.Get(pid)==rig)<<'\t'<<Hex(rig->Fields())<<'\t'<<Hex(raw)<<'\n';kernel.RunFrame();std::cout<<"done\t"<<(kernel.Get(pid)==nullptr)<<'\t'<<unsigned(cs.ArrayBytes(token)[0])<<'\n';unsigned destroyed=0;h.object.setKind=[](auto,auto){};h.object.destroy=[&](auto,auto){++destroyed;};auto* dying=FindOrCreateNativeIslandRig(host,kernel,object,0,0,[&]{return globals;},h);dying->SetKill(1);std::cout<<"kill\t"<<Hex(dying->Fields())<<'\t'<<Hex(raw)<<'\n';dying->RunFrame();std::cout<<"destroy-request\t"<<destroyed<<'\n';host.Kill(*dying,0);}
