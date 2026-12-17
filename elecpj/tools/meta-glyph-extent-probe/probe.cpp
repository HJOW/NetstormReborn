// 현재 실제 SurfaceStorage에서 메타 존 글리프 범위를 관측한다.
#include "client/NativeMetaScene.h"
#include "client/RawSurfaceWorld.h"
#include <array>
#include <iostream>
#include <vector>
using namespace netstorm::client;
using namespace netstorm::o;
int main(){std::vector<RiftTypeRecord> types(1);std::vector<RiftTypeFrames> frames;frames.emplace_back(std::vector<FrameCode>{});std::vector<SquidDisplayShape> shapes(1);shapes[0].loaded=true;shapes[0].frameCount=1;shapes[0].frames.resize(1);RawSurfaceStorage storage(OriginalEdition::Patch1078,types,frames,shapes);/* 부호 있는 여덟 헤더의 결과를 기록한다. */for(auto [w,h]:std::array<std::array<int,2>,8>{{{{16,11}},{{31,10}},{{32,33}},{{-17,-12}},{{-15,-10}},{{0,0}},{{32767,32767}},{{-32768,22}}}}){storage.shapes[0].frames[0].width=static_cast<short>(w);storage.shapes[0].frames[0].height=static_cast<short>(h);std::cout<<w<<'\t'<<h<<'\t'<<MetaSceneGlyphExtent(storage,0)<<'\n';}}
