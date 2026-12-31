// 16차 FSR 3.1: 시간 누적 입력, 지터 순서, 업스케일링 방법 옵션, 실제 확대와 복구를 확인한다. (2026-12-31 CP1607)
// 실제 확대는 DLL과 DirectX 12 하드웨어 장치가 있을 때만 돌리고 없으면 건너뛴다고 출력한다.
#include "TestSupport.h"
#include "client/Fsr31Upscaler.h"
#include "client/GpuPresenter.h"
#include "client/ScreenResolutions.h"
#include "client/TemporalUpscaleInputs.h"
#include "client/UpscalerOption.h"
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <set>
#include <stdexcept>
#include <string>
#include <vector>
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>

using namespace netstorm::client;
// 이 파일 안에서만 쓰는 시험 장면과 도우미다.
namespace {
constexpr int kWidth=64,kHeight=48; // 입력 시험에 쓰는 화면 크기다.
// 월드의 한 점에 고유한 색을 준다.
std::uint32_t World(int x,int y) { return 0xff000000U|(static_cast<std::uint32_t>((x*7919)^(y*104729))&0xffffffU); }
// 카메라 위치의 월드에 유닛 하나와 고정 표시를 얹은 화면을 만든다. dotnetpj의 같은 시험과 같은 장면이다.
std::vector<std::uint32_t> Frame(int cameraX,int cameraY,int unitX=-100,bool panel=false) {
    std::vector<std::uint32_t> result(static_cast<std::size_t>(kWidth)*kHeight);
    for (int y=0;y<kHeight;++y) for (int x=0;x<kWidth;++x) { // 월드, 유닛, 고정 표시 순서로 덮는다.
        auto color=World(x+cameraX,y+cameraY);const int ux=x+cameraX-unitX,uy=y+cameraY-16;
        if (ux>=0 && ux<16 && uy>=0 && uy<16) color=0xffff0000U|static_cast<std::uint32_t>(ux*16+uy);
        if (panel && y<8) color=0xff00ff00U|static_cast<std::uint32_t>(x<<16);
        result[static_cast<std::size_t>(y)*kWidth+x]=color;
    }
    return result;
}
// 화면 좌표의 배열 위치다.
std::size_t At(int x,int y) { return static_cast<std::size_t>(y)*kWidth+x; }
// 클라이언트 영역이 width×height인 숨은 팝업 창을 만든다.
HWND MakeWindow(int width,int height) { return CreateWindowExA(0,"STATIC","fsr31-test",WS_POPUP,0,0,width,height,nullptr,nullptr,GetModuleHandleA(nullptr),nullptr); }
// 실제 확대 시험에 쓰는 원본이다. 왼쪽은 빨강, 오른쪽은 파랑이고 가운데에 기울어진 흰 선이 있다.
std::vector<std::uint32_t> Picture(int width,int height) {
    std::vector<std::uint32_t> result(static_cast<std::size_t>(width)*height);
    for (int y=0;y<height;++y) for (int x=0;x<width;++x) result[static_cast<std::size_t>(y)*width+x]=std::abs(x-width/2-(y-height/2)/3)<3 ? 0xffffffffU : x<width/2 ? 0xffff0000U : 0xff0000ffU; // 픽셀마다 선, 왼쪽, 오른쪽 가운데 하나를 고른다.
    return result;
}
// 읽은 BGRA 그림의 한 점이 기대한 빨강·초록·파랑과 가까운지다.
bool Near(const std::vector<std::uint8_t>& bgra,int width,int x,int y,int red,int green,int blue) {
    const auto* pixel=bgra.data()+(static_cast<std::size_t>(y)*width+x)*4;return std::abs(pixel[2]-red)<=20 && std::abs(pixel[1]-green)<=20 && std::abs(pixel[0]-blue)<=20;
}
}

// 첫 화면과 크기 변경은 누적을 버리고, 같은 화면은 움직임 없이 모두 누적한다.
TEST_CASE(TemporalUpscaleInputs_FirstFrameResetsAndStillFrameAccumulates) {
    TemporalUpscaleInputs inputs;inputs.Build(Frame(100,100),kWidth,kHeight,100,100);CHECK(inputs.Reset() && !inputs.Still());
    inputs.Build(Frame(100,100),kWidth,kHeight,100,100);CHECK(!inputs.Reset() && inputs.Still() && inputs.UnmatchedPixels()==0);
    CHECK(std::ranges::all_of(inputs.Motion(),[](auto value) { return value==0; }));CHECK(std::ranges::all_of(inputs.Reactive(),[](auto value) { return value==0; }));
    const std::vector<std::uint32_t> small(32*32);inputs.Build(small,32,32,100,100);CHECK(inputs.Reset() && !inputs.Still() && inputs.Width()==32 && inputs.Height()==32);
}
// 카메라가 움직이면 월드는 그만큼 이전 자리를 가리키고 고정 표시는 제자리에 남는다. 새로 드러난 가장자리만 누적하지 않는다.
TEST_CASE(TemporalUpscaleInputs_CameraMovesWorldButNotPanel) {
    TemporalUpscaleInputs inputs;inputs.Build(Frame(100,100,-100,true),kWidth,kHeight,100,100);inputs.Build(Frame(110,97,-100,true),kWidth,kHeight,110,97);
    const auto world=At(20,30),panel=At(20,4),edge=At(kWidth-1,30);
    CHECK(inputs.Motion()[world]==TemporalUpscaleInputs::PackMotion(10,-3) && inputs.Motion()[panel]==0);CHECK(inputs.Depth()[panel]<inputs.Depth()[world]);
    CHECK(inputs.Reactive()[world]==0 && inputs.Reactive()[panel]==0 && inputs.Reactive()[edge]==255);CHECK(!inputs.Reset() && !inputs.Still());
    CHECK(TemporalUpscaleInputs::PackMotion(10,-3)==0xC2004900U); // 10은 0x4900, -3은 0xC200인 반정밀도 실수다.
}
// 유닛만 움직이면 유닛은 자기 이동을, 유닛이 비킨 자리는 누적하지 않음을 받는다.
TEST_CASE(TemporalUpscaleInputs_UnitGetsOwnMotionAndUncoveredGroundReacts) {
    TemporalUpscaleInputs inputs;inputs.Build(Frame(0,0,16),kWidth,kHeight,0,0);inputs.Build(Frame(0,0,19),kWidth,kHeight,0,0);
    CHECK(inputs.Motion()[At(28,24)]==TemporalUpscaleInputs::PackMotion(-3,0) && inputs.Reactive()[At(28,24)]==0);CHECK(inputs.Reactive()[At(17,24)]==255);
    const auto picture=inputs.Visualize(Frame(0,0,19),0,0);CHECK(picture[At(28,24)*4+1]==255 && picture[At(17,24)*4]==255); // 진단 그림에서 유닛은 초록, 비킨 자리는 빨강이다.
}
// 장면이 통째로 바뀌거나 카메라가 화면보다 멀리 뛰면 누적을 버린다. 크기가 틀린 입력은 거부한다.
TEST_CASE(TemporalUpscaleInputs_SceneChangeAndJumpReset) {
    TemporalUpscaleInputs inputs;inputs.Build(Frame(0,0),kWidth,kHeight,0,0);inputs.Build(Frame(5000,900),kWidth,kHeight,0,0);CHECK(inputs.Reset());
    inputs.Build(Frame(5000,900),kWidth,kHeight,0,0);CHECK(!inputs.Reset());inputs.Build(Frame(9000,900),kWidth,kHeight,4000,0);CHECK(inputs.Reset());
    bool refused=false;try { inputs.Build(std::vector<std::uint32_t>(2),kWidth,kHeight,0,0); } catch (const std::invalid_argument&) { refused=true; }CHECK(refused);
}
// 확대일 때만, 그리고 세 배까지만 쓴다. FSR 해상도 열두 개는 모두 이 범위 안이다.
TEST_CASE(Fsr31Upscaler_FitsAndPhaseCountFollowRatio) {
    CHECK(Fsr31Upscaler::Fits({1280,720,1920,1080}) && Fsr31Upscaler::Fits({1280,720,3840,2160}));
    CHECK(!Fsr31Upscaler::Fits({1280,720,1280,720}) && !Fsr31Upscaler::Fits({1280,720,1000,562}) && !Fsr31Upscaler::Fits({1280,720,3842,2161}));
    for (const auto& size:kFsrScreenResolutionChoices) { // 목록의 해상도마다 논리 크기에서 확대할 수 있어야 한다.
        const auto logical=LogicalScreenSize(size[0],size[1]);CHECK(Fsr31Upscaler::Fits({static_cast<int>(logical[0]),static_cast<int>(logical[1]),static_cast<int>(size[0]),static_cast<int>(size[1])}));
    }
    CHECK(Fsr31Upscaler::PhaseCount(1280,1920)==18 && Fsr31Upscaler::PhaseCount(1280,2560)==32 && Fsr31Upscaler::PhaseCount(1280,3840)==72);
}
// 한 바퀴의 표본이 픽셀 안에 겹치지 않고 고르게 퍼진다.
TEST_CASE(Fsr31Upscaler_JitterCoversThePixelEvenly) {
    std::set<std::array<float,2>> seen;float sumX=0,sumY=0;constexpr int kCount=32;
    for (int phase=1;phase<=kCount;++phase) { // 두 배 확대의 한 바퀴를 모두 모은다.
        const auto [x,y]=Fsr31Upscaler::JitterAt(phase);CHECK(x>=-0.5F && x<0.5F && y>=-0.5F && y<0.5F);CHECK(seen.insert({x,y}).second);sumX+=x;sumY+=y;
    }
    CHECK(std::abs(sumX/kCount)<=0.03F && std::abs(sumY/kCount)<=0.03F);CHECK(Fsr31Upscaler::JitterAt(1)==(std::array<float,2>{0.0F,1.0F/3-0.5F}));
}
// fsr1만 FSR 1.0이고 없거나 모르는 값은 기본값 FSR 3.1이다(AGENTS 16차, 2027-01-01 CP1608에 기본값 변경).
TEST_CASE(UpscalerOption_ParsesStoredValueAndTarget) {
    CHECK(ParseUpscaler("")==Upscaler::Fsr31 && ParseUpscaler("  ")==Upscaler::Fsr31 && ParseUpscaler("dlss")==Upscaler::Fsr31 && ParseUpscaler("fsr31")==Upscaler::Fsr31);
    CHECK(ParseUpscaler("fsr1")==Upscaler::Fsr1 && ParseUpscaler(" FSR1 ")==Upscaler::Fsr1);CHECK(kUpscalerChoices.front()==Upscaler::Fsr31);
    for (const auto upscaler:kUpscalerChoices) { CHECK(ParseUpscalerTarget(UpscalerTarget(upscaler))==upscaler);CHECK(ParseUpscaler(UpscalerConfigValue(upscaler))==upscaler); } // 메뉴 명령과 저장값을 왕복한다.
    CHECK(!ParseUpscalerTarget("Patch1101.SetUpscaler(dlss)") && IsUpscalerTarget("patch1101.setupscaler(dlss)"));CHECK(!ParseUpscalerTarget("Patch1101.SetFrameQuality(1)") && !IsUpscalerTarget("Patch1101.SetFrameQuality(1)"));
    std::set<std::string_view> labels;for (const std::uint32_t language:{0U,2U,3U,4U,5U,7U}) labels.insert(UpscalerMenuLabel(language)); // 여섯 언어의 표기가 비지 않고 서로 달라야 한다.
    CHECK(labels.size()==6 && !labels.contains(""));
}
// 실제 장치에서 세 출력 크기를 오가며 확대한다. 색과 레터박스가 유지되고, FSR 1.0과 다른 결과가 나오며, 정지 화면은 표본이 모일수록 같은 그림으로 모인다.
TEST_CASE(GpuPresenter_Fsr31UpscalesAndRecovers) {
    if (!GpuPresenter::Probe() || !Fsr31Upscaler::Probe()) { std::printf("FSR 3.1을 쓸 수 없는 환경이라 건너뜀\n");return; }
    constexpr int kSourceWidth=640,kSourceHeight=360;const auto picture=Picture(kSourceWidth,kSourceHeight); // 세 배까지의 출력이 작은 창에 들어가는 원본이다.
    HWND window=MakeWindow(960,600);std::string error;auto presenter=GpuPresenter::Create(window,error);CHECK(presenter!=nullptr);if (!presenter) { DestroyWindow(window);return; }
    TemporalUpscaleInputs inputs;GpuPresentOptions options;options.fsr=true;options.temporal=&inputs;options.temporalMilliseconds=13.3F;std::vector<std::uint8_t> bgra,simple;int width{},height{};
    const auto present=[&](GpuOutputRect output) { inputs.Build(picture,kSourceWidth,kSourceHeight,0,0);return presenter->PresentBgra(picture.data(),kSourceWidth,kSourceHeight,output,options); }; // 화면 한 장을 표시한다.
    const GpuOutputRect first{0,30,960,570}; // 1.5배이며 위아래 30줄이 레터박스다.
    for (int frame=0;frame<20;++frame) CHECK(present(first) && presenter->TemporalActive()); // 지터 한 바퀴 넘게 모은다.
    CHECK(presenter->TemporalFailure().empty() && presenter->ReadBack(bgra,width,height) && width==960 && height==600);
    CHECK(Near(bgra,width,100,300,255,0,0) && Near(bgra,width,860,300,0,0,255) && Near(bgra,width,480,300,255,255,255) && Near(bgra,width,480,10,0,0,0));
    CHECK(presenter->Repeat() && presenter->ReadBack(simple,width,height) && simple==bgra); // 다시 내보내도 같은 그림이다.
    auto plain=options;plain.temporal=nullptr;CHECK(presenter->PresentBgra(picture.data(),kSourceWidth,kSourceHeight,first,plain) && !presenter->TemporalActive() && presenter->ReadBack(simple,width,height) && simple!=bgra); // FSR 1.0으로 돌아가면 다른 확대 결과다.
    for (const auto& size:{std::array{1280,720},std::array{1920,1080},std::array{960,540}}) { // 두 배, 세 배, 다시 1.5배로 창 크기를 바꾼다.
        SetWindowPos(window,nullptr,0,0,size[0],size[1],SWP_NOMOVE|SWP_NOZORDER|SWP_NOACTIVATE);CHECK(!presenter->Repeat());CHECK(present({0,0,size[0],size[1]}) && presenter->TemporalActive());
        CHECK(presenter->ReadBack(bgra,width,height) && width==size[0] && height==size[1] && Near(bgra,width,width/8,height/2,255,0,0) && Near(bgra,width,width*7/8,height/2,0,0,255));
    }
    presenter->RemoveTemporalDeviceForTest(); // DirectX 12 장치만 잃어도 그 화면은 FSR 1.0으로 나오고 다음 화면부터 다시 이어진다.
    CHECK(present({0,0,960,540}));CHECK(!presenter->TemporalActive() && presenter->TemporalFailure().empty());CHECK(presenter->ReadBack(bgra,width,height) && Near(bgra,width,120,270,255,0,0));
    CHECK(present({0,0,960,540}) && presenter->TemporalActive());
    for (int loss=0;loss<2;++loss) { presenter->RemoveTemporalDeviceForTest();CHECK(present({0,0,960,540}));CHECK(present({0,0,960,540})); } // 모두 세 번 잃으면 이유를 남기고 FSR 1.0에 머문다.
    CHECK(!presenter->TemporalActive() && !presenter->TemporalFailure().empty() && presenter->LastError().empty());
    presenter.reset();DestroyWindow(window);
}
