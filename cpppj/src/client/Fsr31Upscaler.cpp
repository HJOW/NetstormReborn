// FSR 3.1 시간 누적 업스케일의 DirectX 12 실행부다. Direct3D 11과는 공유 텍스처 두 장(색 입력, 결과)과 공유 펜스 하나로 이어진다.
// SDK 구조체의 배치는 v1.1.4의 ffx_api.h·ffx_api_types.h·ffx_upscale.h·dx12/ffx_api_dx12.h와 같다. (2026-12-31 CP1607)
#include "client/Fsr31Upscaler.h"
#include "client/TemporalUpscaleInputs.h"
#include "platform/PortableStartup.h"
#include <algorithm>
#include <cmath>
#include <cstddef>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <stdexcept>
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <d3d11_4.h>
#include <d3d12.h>
#include <dxgi1_4.h>
#include <wrl/client.h>

// 게임 클라이언트의 네임스페이스다. 이 파일은 FSR 3.1 실행부의 구현을 담는다.
namespace netstorm::client {
using Microsoft::WRL::ComPtr;
// 이 파일 안에서만 쓰는 SDK 구조체와 도우미다.
namespace {
// 모든 SDK 구조체의 머리다. 종류 번호와 다음 확장 구조체 주소다.
struct FfxHeader { std::uint64_t type{};void* next{}; };
// 업스케일러 만들기 구조체다. 플래그, 원본·출력의 최대 크기, 진단 알림 함수 순서다.
struct FfxCreateUpscale { FfxHeader header;std::uint32_t flags{},renderWidth{},renderHeight{},outputWidth{},outputHeight{};void (*message)(std::uint32_t,const wchar_t*){}; };
// DirectX 12 장치 연결 구조체다.
struct FfxBackendDx12 { FfxHeader header;ID3D12Device* device{}; };
// 텍스처 하나의 주소, 종류, 형식, 크기, 용도와 현재 상태다.
struct FfxResource { void* resource{};std::uint32_t type{},format{},width{},height{},depth{},mipCount{},flags{},usage{},state{}; };
// 한 화면의 확대 실행 구조체다. 멤버 순서는 ffx_upscale.h의 ffxDispatchDescUpscale과 같다.
struct FfxDispatchUpscale {
    FfxHeader header; // 구조체 종류다.
    void* commandList{}; // 명령을 기록할 목록이다.
    FfxResource color,depth,motion,exposure,reactive,transparency,output; // 입력 여섯 장과 결과다. 쓰지 않는 두 장은 비워 둔다.
    float jitterX{},jitterY{},motionScaleX{},motionScaleY{}; // 표본 흔들림과 이동 벡터의 배율이다.
    std::uint32_t renderWidth{},renderHeight{},outputWidth{},outputHeight{}; // 원본과 출력의 크기다.
    bool enableSharpening{}; // 선명화를 켤지다.
    float sharpness{},frameMilliseconds{},preExposure{}; // 선명도, 프레임 시간, 사전 노출이다.
    bool reset{}; // 이전 누적을 버릴지다.
    float cameraNear{},cameraFar{},cameraFov{},viewToMeters{}; // 가상 카메라의 거리·시야각·미터 환산이다.
    std::uint32_t flags{}; // 실행 플래그다.
};
static_assert(sizeof(FfxHeader)==16 && sizeof(FfxCreateUpscale)==48 && sizeof(FfxResource)==48 && sizeof(FfxDispatchUpscale)==432,"FidelityFX SDK v1.1.4 구조체 배치와 같아야 한다");
using FfxCreate=std::uint32_t (*)(void**,FfxHeader*,const void*); // ffxCreateContext의 모양이다.
using FfxDestroy=std::uint32_t (*)(void**,const void*); // ffxDestroyContext의 모양이다.
using FfxDispatch=std::uint32_t (*)(void**,const FfxHeader*); // ffxDispatch의 모양이다.
constexpr std::uint64_t kTypeCreateUpscale=0x00010000,kTypeBackendDx12=2,kTypeDispatchUpscale=0x00010001; // 구조체 종류 번호다.
constexpr std::uint32_t kStateUnordered=2,kStateComputeRead=4; // 자원 상태 번호다. UAV와 계산 셰이더 읽기다.
constexpr std::uint32_t kFormatColor=10,kFormatMotion=18,kFormatReactive=25,kFormatDepth=28; // RGBA8·RG16F·R8·R32F의 SDK 형식 번호다.
constexpr std::uint32_t kFlagDebugChecking=1U<<7,kFlagNonLinearColor=1U<<8,kDispatchNonLinearSrgb=1U<<1; // 진단 검사, 감마가 적용된 색 순서, 입력이 sRGB임을 알리는 플래그다.
constexpr float kSharpness=0.8F; // FSR 3.1 안에서 하는 선명화의 정도다. dotnetpj가 화면을 견줘 정한 값이다.
constexpr int kFrames=3; // GPU가 아직 쓰는 명령·업로드 버퍼를 덮어쓰지 않도록 돌려 쓰는 벌 수다.
constexpr DWORD kWaitMilliseconds=2000; // GPU 응답을 기다리는 최대 시간이다. 넘으면 실패로 본다.
// 입력 텍스처 세 장(깊이, 움직임, 반응 마스크)의 형식과 SDK 형식 번호, 픽셀당 바이트다.
struct InputFormat { DXGI_FORMAT format;std::uint32_t sdk;int bytes; };
constexpr std::array<InputFormat,3> kInputs{{{DXGI_FORMAT_R32_FLOAT,kFormatDepth,4},{DXGI_FORMAT_R16G16_FLOAT,kFormatMotion,4},{DXGI_FORMAT_R8_UNORM,kFormatReactive,1}}};

// HRESULT 실패를 예외로 바꾼다. what은 어떤 호출이었는지 적는다.
void Check(HRESULT result,const char* what) {
    if (FAILED(result)) { std::array<char,16> code{};std::snprintf(code.data(),code.size(),"%08lX",static_cast<unsigned long>(result));throw std::runtime_error(std::string(what)+" 실패(HRESULT 0x"+code.data()+")"); }
}
// 실행 파일 옆의 DLL 경로다. 다른 폴더의 같은 이름 파일은 찾지 않는다.
std::filesystem::path LibraryPath() { return platform::CurrentExecutableFile().parent_path()/Fsr31Upscaler::kLibrary; }
// d3d12.dll의 장치 만들기 함수를 실행 중에 찾는다. 없는 시스템에서도 게임이 시작되게 링크하지 않는다.
PFN_D3D12_CREATE_DEVICE DeviceFactory() {
    static const HMODULE library=LoadLibraryExW(L"d3d12.dll",nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
    return library ? reinterpret_cast<PFN_D3D12_CREATE_DEVICE>(reinterpret_cast<void*>(GetProcAddress(library,"D3D12CreateDevice"))) : nullptr;
}
// SDK의 진단 알림을 표준 오류에 남긴다. NETSTORM_GFX_DIAG=1일 때만 연결한다.
void Message(std::uint32_t kind,const wchar_t* text) { std::fprintf(stderr,"FSR 3.1 %s: %ls\n",kind==0 ? "오류" : "경고",text); }
// 진단 환경 변수가 켜져 있는지다.
bool Diagnostics() { char value[4]{};return GetEnvironmentVariableA("NETSTORM_GFX_DIAG",value,sizeof value)==1 && value[0]=='1'; }
// 텍스처 한 장의 SDK 설명을 만든다.
FfxResource Describe(ID3D12Resource* texture,std::uint32_t format,int width,int height,bool unordered) {
    return {texture,2,format,static_cast<std::uint32_t>(width),static_cast<std::uint32_t>(height),1,1,0,unordered ? 2U : 0U,unordered ? kStateUnordered : kStateComputeRead};
}
// 자원 하나의 상태 전환 장벽이다.
D3D12_RESOURCE_BARRIER Transition(ID3D12Resource* resource,D3D12_RESOURCE_STATES before,D3D12_RESOURCE_STATES after) {
    D3D12_RESOURCE_BARRIER barrier{};barrier.Type=D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;barrier.Transition={resource,D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES,before,after};return barrier;
}
}

// DirectX 12 쪽 자원과 Direct3D 11 쪽에서 연 공유 자원이다.
struct Fsr31Upscaler::Impl {
    // 화면 한 장이 쓰는 명령 할당기와 업로드 버퍼다. fence는 GPU가 다 쓴 때의 펜스 값이다.
    struct Frame { ComPtr<ID3D12CommandAllocator> allocator;ComPtr<ID3D12Resource> upload;std::uint8_t* mapped{};std::uint64_t fence{}; };
    Size size; // 원본과 출력의 크기다.
    int phase{},phases{1}; // 지터 순서의 현재 번호와 길이다.
    std::array<float,2> jitter{}; // 이번 화면의 표본을 옮긴 거리다.
    ComPtr<ID3D11DeviceContext4> context; // 펜스를 다룰 수 있는 화면 출력기의 문맥이다.
    ComPtr<ID3D11Fence> fence11; // 공유 펜스의 Direct3D 11 쪽이다.
    ComPtr<ID3D11Texture2D> color11,output11; // 공유 텍스처의 Direct3D 11 쪽이다.
    ComPtr<ID3D11RenderTargetView> colorTarget; // 색 입력을 그리는 보기다.
    ComPtr<ID3D11ShaderResourceView> outputView; // 결과를 읽는 보기다.
    ComPtr<ID3D12Device> device; // 같은 그래픽 카드의 DirectX 12 장치다.
    ComPtr<ID3D12CommandQueue> queue; // 확대만 실행하는 명령 큐다.
    ComPtr<ID3D12GraphicsCommandList> commands; // 화면마다 다시 기록하는 명령 목록이다.
    ComPtr<ID3D12Fence> fence; // 두 장치가 순서를 맞추는 공유 펜스다.
    ComPtr<ID3D12Resource> color,output; // 공유 텍스처의 DirectX 12 쪽이다.
    std::array<ComPtr<ID3D12Resource>,kInputs.size()> inputs; // 깊이, 움직임, 반응 마스크다.
    std::array<D3D12_PLACED_SUBRESOURCE_FOOTPRINT,kInputs.size()> footprints{}; // 업로드 버퍼 안에서 각 입력의 위치와 행 간격이다.
    std::array<Frame,kFrames> frames; // 돌려 쓰는 명령·업로드 버퍼다.
    HANDLE event{}; // 펜스를 기다릴 때 쓰는 신호다.
    std::uint64_t value{}; // 마지막으로 쓴 펜스 값이다.
    int next{}; // 다음에 쓸 버퍼 번호다.
    void* effect{}; // SDK가 돌려준 업스케일러다.
    FfxDestroy destroy{}; // 업스케일러를 해제하는 함수다.
    FfxDispatch dispatch{}; // 확대를 기록하는 함수다.
    FfxCreateUpscale description; // SDK가 해제할 때까지 주소가 살아 있어야 하는 만들기 구조체다.
    FfxBackendDx12 backend; // 위 구조체가 가리키는 장치 연결 구조체다.
    ~Impl();
    // GPU가 target까지 끝내기를 기다린다. 장치를 잃었거나 시간이 지나면 거짓이다.
    bool Wait(std::uint64_t target);
    // DirectX 12에서 공유 텍스처를 만들고 Direct3D 11에서 연다.
    void Share(ID3D11Device5* device11,int width,int height,D3D12_RESOURCE_FLAGS flags,ComPtr<ID3D12Resource>& texture,ComPtr<ID3D11Texture2D>& opened);
    // 장치, 공유 자원, 업로드 버퍼, 업스케일러를 차례로 만든다. 실패하면 예외를 던진다.
    void Prepare(ID3D11Device* device11,ID3D11DeviceContext* context11);
};
Fsr31Upscaler::Impl::~Impl() {
    if (queue && fence && SUCCEEDED(queue->Signal(fence.Get(),++value))) static_cast<void>(Wait(value)); // 실행 중인 확대가 끝난 뒤 해제한다.
    if (effect) destroy(&effect,nullptr);
    if (event) CloseHandle(event);
}
bool Fsr31Upscaler::Impl::Wait(std::uint64_t target) {
    if (fence->GetCompletedValue()<target) {
        if (FAILED(fence->SetEventOnCompletion(target,event))) return false;
        if (WaitForSingleObject(event,kWaitMilliseconds)!=WAIT_OBJECT_0) return false;
    }
    return fence->GetCompletedValue()!=UINT64_MAX; // 장치를 잃으면 펜스가 최댓값이 된다.
}
void Fsr31Upscaler::Impl::Share(ID3D11Device5* device11,int width,int height,D3D12_RESOURCE_FLAGS flags,ComPtr<ID3D12Resource>& texture,ComPtr<ID3D11Texture2D>& opened) {
    D3D12_HEAP_PROPERTIES heap{};heap.Type=D3D12_HEAP_TYPE_DEFAULT;
    D3D12_RESOURCE_DESC shape{};shape.Dimension=D3D12_RESOURCE_DIMENSION_TEXTURE2D;shape.Width=static_cast<UINT64>(width);shape.Height=static_cast<UINT>(height);
    shape.DepthOrArraySize=1;shape.MipLevels=1;shape.Format=DXGI_FORMAT_R8G8B8A8_UNORM;shape.SampleDesc.Count=1;
    shape.Flags=flags|D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET|D3D12_RESOURCE_FLAG_ALLOW_SIMULTANEOUS_ACCESS; // Direct3D 11이 열 수 있고 두 장치가 상태 전환 없이 넘겨받는 조건이다.
    Check(device->CreateCommittedResource(&heap,D3D12_HEAP_FLAG_SHARED,&shape,D3D12_RESOURCE_STATE_COMMON,nullptr,IID_PPV_ARGS(&texture)),"공유 텍스처 생성");
    HANDLE handle{};Check(device->CreateSharedHandle(texture.Get(),nullptr,GENERIC_ALL,nullptr,&handle),"텍스처 공유");
    const HRESULT result=device11->OpenSharedResource1(handle,IID_PPV_ARGS(&opened));CloseHandle(handle);Check(result,"Direct3D 11에서 공유 텍스처 열기");
}
void Fsr31Upscaler::Impl::Prepare(ID3D11Device* device11,ID3D11DeviceContext* context11) {
    ComPtr<ID3D11Device5> newest;Check(device11->QueryInterface(IID_PPV_ARGS(&newest)),"ID3D11Device5");Check(context11->QueryInterface(IID_PPV_ARGS(&context)),"ID3D11DeviceContext4");
    ComPtr<IDXGIDevice> dxgi;ComPtr<IDXGIAdapter> adapter;Check(device11->QueryInterface(IID_PPV_ARGS(&dxgi)),"IDXGIDevice");Check(dxgi->GetAdapter(&adapter),"GetAdapter"); // 텍스처를 공유하려면 같은 그래픽 카드여야 한다.
    const auto factory=DeviceFactory();if (!factory) throw std::runtime_error("DirectX 12가 없는 시스템");
    Check(factory(adapter.Get(),D3D_FEATURE_LEVEL_12_0,IID_PPV_ARGS(&device)),"D3D12CreateDevice");
    D3D12_COMMAND_QUEUE_DESC queueShape{};queueShape.Type=D3D12_COMMAND_LIST_TYPE_DIRECT;Check(device->CreateCommandQueue(&queueShape,IID_PPV_ARGS(&queue)),"CreateCommandQueue");
    event=CreateEventW(nullptr,FALSE,FALSE,nullptr);if (!event) throw std::runtime_error("펜스 신호 생성 실패");
    Check(device->CreateFence(0,D3D12_FENCE_FLAG_SHARED,IID_PPV_ARGS(&fence)),"CreateFence");
    HANDLE handle{};Check(device->CreateSharedHandle(fence.Get(),nullptr,GENERIC_ALL,nullptr,&handle),"펜스 공유");
    const HRESULT opened=newest->OpenSharedFence(handle,IID_PPV_ARGS(&fence11));CloseHandle(handle);Check(opened,"Direct3D 11에서 공유 펜스 열기");
    Share(newest.Get(),size.renderWidth,size.renderHeight,D3D12_RESOURCE_FLAG_NONE,color,color11);
    Share(newest.Get(),size.outputWidth,size.outputHeight,D3D12_RESOURCE_FLAG_ALLOW_UNORDERED_ACCESS,output,output11);
    Check(device11->CreateRenderTargetView(color11.Get(),nullptr,&colorTarget),"색 입력 보기 생성");Check(device11->CreateShaderResourceView(output11.Get(),nullptr,&outputView),"확대 결과 보기 생성");
    D3D12_HEAP_PROPERTIES heap{};heap.Type=D3D12_HEAP_TYPE_DEFAULT;UINT64 total=0;
    for (std::size_t index=0;index<kInputs.size();++index) { // 입력 텍스처를 만들고 업로드 버퍼 안의 자리를 정한다. 시작은 512바이트, 행은 256바이트 배수다.
        D3D12_RESOURCE_DESC shape{};shape.Dimension=D3D12_RESOURCE_DIMENSION_TEXTURE2D;shape.Width=static_cast<UINT64>(size.renderWidth);shape.Height=static_cast<UINT>(size.renderHeight);
        shape.DepthOrArraySize=1;shape.MipLevels=1;shape.Format=kInputs[index].format;shape.SampleDesc.Count=1;
        Check(device->CreateCommittedResource(&heap,D3D12_HEAP_FLAG_NONE,&shape,D3D12_RESOURCE_STATE_COPY_DEST,nullptr,IID_PPV_ARGS(&inputs[index])),"입력 텍스처 생성");
        UINT64 bytes=0;device->GetCopyableFootprints(&shape,0,1,total,&footprints[index],nullptr,nullptr,&bytes);
        total=(footprints[index].Offset+bytes+D3D12_TEXTURE_DATA_PLACEMENT_ALIGNMENT-1)&~UINT64{D3D12_TEXTURE_DATA_PLACEMENT_ALIGNMENT-1};
    }
    heap.Type=D3D12_HEAP_TYPE_UPLOAD;D3D12_RESOURCE_DESC buffer{};buffer.Dimension=D3D12_RESOURCE_DIMENSION_BUFFER;buffer.Width=total;buffer.Height=buffer.DepthOrArraySize=buffer.MipLevels=1;
    buffer.SampleDesc.Count=1;buffer.Layout=D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
    for (auto& frame:frames) { // 벌마다 할당기와 계속 열어 둘 업로드 버퍼를 만든다.
        Check(device->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT,IID_PPV_ARGS(&frame.allocator)),"CreateCommandAllocator");
        Check(device->CreateCommittedResource(&heap,D3D12_HEAP_FLAG_NONE,&buffer,D3D12_RESOURCE_STATE_GENERIC_READ,nullptr,IID_PPV_ARGS(&frame.upload)),"업로드 버퍼 생성");
        const D3D12_RANGE none{};void* mapped{};Check(frame.upload->Map(0,&none,&mapped),"업로드 버퍼 열기");frame.mapped=static_cast<std::uint8_t*>(mapped);
    }
    Check(device->CreateCommandList(0,D3D12_COMMAND_LIST_TYPE_DIRECT,frames[0].allocator.Get(),nullptr,IID_PPV_ARGS(&commands)),"CreateCommandList");Check(commands->Close(),"명령 목록 닫기");
    static HMODULE library{}; // 한 번 읽은 DLL은 프로그램이 끝날 때까지 내리지 않는다.
    if (!library) library=LoadLibraryExW(LibraryPath().c_str(),nullptr,LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR|LOAD_LIBRARY_SEARCH_SYSTEM32);
    if (!library) throw std::runtime_error("amd_fidelityfx_dx12.dll을 읽을 수 없음(오류 "+std::to_string(GetLastError())+")");
    const auto entry=[&](const char* name) { const auto address=reinterpret_cast<void*>(GetProcAddress(library,name));if (!address) throw std::runtime_error(std::string(name)+" 없음");return address; }; // DLL의 함수 하나를 찾는다.
    const auto create=reinterpret_cast<FfxCreate>(entry("ffxCreateContext"));destroy=reinterpret_cast<FfxDestroy>(entry("ffxDestroyContext"));dispatch=reinterpret_cast<FfxDispatch>(entry("ffxDispatch"));
    backend.header.type=kTypeBackendDx12;backend.device=device.Get();
    description.header={kTypeCreateUpscale,&backend};description.flags=kFlagNonLinearColor;
    description.renderWidth=static_cast<std::uint32_t>(size.renderWidth);description.renderHeight=static_cast<std::uint32_t>(size.renderHeight);
    description.outputWidth=static_cast<std::uint32_t>(size.outputWidth);description.outputHeight=static_cast<std::uint32_t>(size.outputHeight);
    if (Diagnostics()) { description.flags|=kFlagDebugChecking;description.message=&Message; }
    if (const auto code=create(&effect,&description.header,nullptr);code!=0 || !effect) { effect=nullptr;throw std::runtime_error("ffxCreateContext "+std::to_string(code)); }
}

bool Fsr31Upscaler::Installed() {
#if defined(_M_X64) && !defined(_M_ARM64EC)
    std::error_code problem;return std::filesystem::is_regular_file(LibraryPath(),problem);
#else
    return false; // SDK의 서명된 DLL은 x64용뿐이다.
#endif
}
bool Fsr31Upscaler::Probe() {
    const auto factory=Installed() ? DeviceFactory() : nullptr;if (!factory) return false;
    ComPtr<IDXGIFactory1> list;ComPtr<IDXGIAdapter1> adapter;DXGI_ADAPTER_DESC1 shape{}; // Direct3D 11 출력기가 고르는 첫 어댑터와 같다.
    if (FAILED(CreateDXGIFactory1(IID_PPV_ARGS(&list))) || FAILED(list->EnumAdapters1(0,&adapter)) || FAILED(adapter->GetDesc1(&shape)) || (shape.Flags&DXGI_ADAPTER_FLAG_SOFTWARE)) return false;
    return SUCCEEDED(factory(adapter.Get(),D3D_FEATURE_LEVEL_12_0,__uuidof(ID3D12Device),nullptr)); // 결과 주소를 비우면 장치를 만들지 않고 가능한지만 답한다.
}
bool Fsr31Upscaler::Fits(const Size& size) {
    return size.outputWidth>size.renderWidth && size.outputHeight>size.renderHeight && size.outputWidth<=size.renderWidth*kMaximumRatio && size.outputHeight<=size.renderHeight*kMaximumRatio;
}
int Fsr31Upscaler::PhaseCount(int renderWidth,int outputWidth) { const double ratio=static_cast<double>(outputWidth)/renderWidth;return static_cast<int>(std::ceil(8*ratio*ratio)); }
std::array<float,2> Fsr31Upscaler::JitterAt(int phase) {
    const auto halton=[](int index,int radix) { float fraction=1,result=0;for (;index>0;index/=radix) { fraction/=static_cast<float>(radix);result+=fraction*static_cast<float>(index%radix); }return result; }; // 자릿수를 소수점 아래로 뒤집어 더한다.
    return {halton(phase,2)-0.5F,halton(phase,3)-0.5F};
}
Fsr31Upscaler::Fsr31Upscaler():impl_(std::make_unique<Impl>()) {}
Fsr31Upscaler::~Fsr31Upscaler()=default;
std::unique_ptr<Fsr31Upscaler> Fsr31Upscaler::Create(ID3D11Device* device,ID3D11DeviceContext* context,const Size& size,std::string& error) {
    if (!Installed()) { error="amd_fidelityfx_dx12.dll 없음";return nullptr; }
    if (!Fits(size)) { error="FSR 3.1의 확대 배율 밖";return nullptr; }
    std::unique_ptr<Fsr31Upscaler> result(new Fsr31Upscaler());result->impl_->size=size;result->impl_->phases=PhaseCount(size.renderWidth,size.outputWidth);
    try { result->impl_->Prepare(device,context); } catch (const std::exception& problem) { error=problem.what();return nullptr; }
    return result;
}
const Fsr31Upscaler::Size& Fsr31Upscaler::Dimensions() const { return impl_->size; }
std::array<float,2> Fsr31Upscaler::NextJitter() { impl_->phase=impl_->phase%impl_->phases+1;return impl_->jitter=JitterAt(impl_->phase); }
ID3D11RenderTargetView* Fsr31Upscaler::ColorTarget() const { return impl_->colorTarget.Get(); }
ID3D11ShaderResourceView* Fsr31Upscaler::Output() const { return impl_->outputView.Get(); }
bool Fsr31Upscaler::Dispatch(const TemporalUpscaleInputs& inputs,float milliseconds,bool reset,std::string& error) {
    auto& s=*impl_;const auto& size=s.size;
    try {
        if (inputs.Width()!=size.renderWidth || inputs.Height()!=size.renderHeight) throw std::invalid_argument("FSR 3.1 입력 크기 불일치");
        auto& frame=s.frames[static_cast<std::size_t>(s.next)];if (!s.Wait(frame.fence)) throw std::runtime_error("DirectX 12 장치 응답 없음"); // 이 벌을 GPU가 다 쓴 뒤에만 덮어쓴다.
        const std::array<const void*,kInputs.size()> sources{inputs.Depth().data(),inputs.Motion().data(),inputs.Reactive().data()};
        for (std::size_t index=0;index<kInputs.size();++index) { // 입력마다 행 간격에 맞춰 업로드 버퍼로 옮긴다.
            const auto row=static_cast<std::size_t>(size.renderWidth)*kInputs[index].bytes;
            for (int y=0;y<size.renderHeight;++y) std::memcpy(frame.mapped+s.footprints[index].Offset+static_cast<std::size_t>(y)*s.footprints[index].Footprint.RowPitch,static_cast<const std::uint8_t*>(sources[index])+static_cast<std::size_t>(y)*row,row); // 행마다 필요한 바이트만 옮긴다.
        }
        Check(frame.allocator->Reset(),"명령 할당기 초기화");Check(s.commands->Reset(frame.allocator.Get(),nullptr),"명령 목록 초기화");
        std::array<D3D12_RESOURCE_BARRIER,kInputs.size()+2> barriers{};
        for (std::size_t index=0;index<kInputs.size();++index) { // 깊이, 움직임, 반응 마스크 순서로 버퍼에서 텍스처로 옮긴다.
            D3D12_TEXTURE_COPY_LOCATION source{},target{};source.pResource=frame.upload.Get();source.Type=D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT;source.PlacedFootprint=s.footprints[index];
            target.pResource=s.inputs[index].Get();target.Type=D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX;s.commands->CopyTextureRegion(&target,0,0,0,&source,nullptr);
            barriers[index]=Transition(s.inputs[index].Get(),D3D12_RESOURCE_STATE_COPY_DEST,D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE);
        }
        barriers[kInputs.size()]=Transition(s.color.Get(),D3D12_RESOURCE_STATE_COMMON,D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE);
        barriers[kInputs.size()+1]=Transition(s.output.Get(),D3D12_RESOURCE_STATE_COMMON,D3D12_RESOURCE_STATE_UNORDERED_ACCESS);
        s.commands->ResourceBarrier(static_cast<UINT>(barriers.size()),barriers.data());
        FfxDispatchUpscale work;work.header.type=kTypeDispatchUpscale;work.commandList=s.commands.Get();
        work.color=Describe(s.color.Get(),kFormatColor,size.renderWidth,size.renderHeight,false);work.depth=Describe(s.inputs[0].Get(),kFormatDepth,size.renderWidth,size.renderHeight,false);
        work.motion=Describe(s.inputs[1].Get(),kFormatMotion,size.renderWidth,size.renderHeight,false);work.reactive=Describe(s.inputs[2].Get(),kFormatReactive,size.renderWidth,size.renderHeight,false);
        work.output=Describe(s.output.Get(),kFormatColor,size.outputWidth,size.outputHeight,true);
        work.jitterX=s.jitter[0];work.jitterY=s.jitter[1];work.motionScaleX=work.motionScaleY=1;
        work.renderWidth=static_cast<std::uint32_t>(size.renderWidth);work.renderHeight=static_cast<std::uint32_t>(size.renderHeight);work.outputWidth=static_cast<std::uint32_t>(size.outputWidth);work.outputHeight=static_cast<std::uint32_t>(size.outputHeight);
        work.enableSharpening=true;work.sharpness=kSharpness;work.frameMilliseconds=std::clamp(milliseconds,1.0F,100.0F);work.preExposure=1;work.reset=reset;
        work.cameraNear=1;work.cameraFar=1000;work.cameraFov=1;work.viewToMeters=1;work.flags=kDispatchNonLinearSrgb; // 깊이 0.25(고정 표시)와 0.75(월드)가 서로 다른 앞뒤가 되도록 정한 가상의 카메라다.
        const auto code=s.dispatch(&s.effect,&work.header);
        for (auto& barrier:barriers) std::swap(barrier.Transition.StateBefore,barrier.Transition.StateAfter); // 다음 화면과 Direct3D 11이 쓸 상태로 되돌린다.
        s.commands->ResourceBarrier(static_cast<UINT>(barriers.size()),barriers.data());Check(s.commands->Close(),"명령 목록 닫기");
        if (code!=0) throw std::runtime_error("ffxDispatch "+std::to_string(code)); // 기록한 명령은 실행하지 않고 버린다.
        // 색 그리기(Direct3D 11) → 확대(DirectX 12) → 결과 읽기(Direct3D 11) 순서를 GPU 안에서 맞춘다. CPU는 기다리지 않는다.
        const auto drawn=++s.value;Check(s.context->Signal(s.fence11.Get(),drawn),"Direct3D 11 펜스 신호");s.context->Flush();Check(s.queue->Wait(s.fence.Get(),drawn),"DirectX 12 펜스 대기");
        ID3D12CommandList* lists[]={s.commands.Get()};s.queue->ExecuteCommandLists(1,lists);
        const auto upscaled=++s.value;Check(s.queue->Signal(s.fence.Get(),upscaled),"DirectX 12 펜스 신호");Check(s.context->Wait(s.fence11.Get(),upscaled),"Direct3D 11 펜스 대기");
        frame.fence=upscaled;s.next=(s.next+1)%kFrames;Check(s.device->GetDeviceRemovedReason(),"DirectX 12 장치");
        return true;
    } catch (const std::exception& problem) { error=problem.what();return false; }
}
void Fsr31Upscaler::RemoveDeviceForTest() { ComPtr<ID3D12Device5> removable;if (SUCCEEDED(impl_->device.As(&removable))) removable->RemoveDevice(); }
}
