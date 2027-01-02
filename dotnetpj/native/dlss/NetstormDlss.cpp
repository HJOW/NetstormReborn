// NVIDIA DLSS SDK(NGX)의 화면 확대를 C#이 부를 수 있는 작은 C 함수 묶음으로 감싼다.
// 사용법: requirements로 지원 여부를 묻고 → create(명령 기록 중) → evaluate(화면마다) → destroy(GPU가 쉴 때). 핸들은 한 스레드에서만 쓴다.
// SDK의 정적 라이브러리는 C++로만 연결할 수 있어 C#에서 바로 부르지 못하므로 이 DLL을 둔다. 프레임 보간과 Ray Reconstruction은 쓰지 않는다.
// 모델을 내려받는 NVSDK_NGX_UpdateFeature는 부르지 않는다(AGENTS.md의 외부 접속 금지).
// 2027-01-02 DN-DLSS-2(2.527)에서 추가했다.
#include "VulkanTypes.h"
#include <d3d12.h>
#include <dxgi.h>
#include <cstdint>
#include <new>
#include "nvsdk_ngx.h"
#include "nvsdk_ngx_helpers_d3d.h"
#include "nvsdk_ngx_helpers_vk.h"

// 내보내는 함수의 이름 꾸밈과 호출 규약을 고정한다.
#define NETSTORM_DLSS_API extern "C" __declspec(dllexport)

namespace { // C 경계 안에서만 쓰는 상태다.

// SDK에 알리는 이 게임의 고유 번호다. NVIDIA가 준 앱 번호가 없을 때 쓰는 GUID 형식이며 바꾸지 않는다.
constexpr const char* ProjectId = "5b0c1f0e-7f1a-4c52-9a5e-3f1d6c2a1101";
// SDK에 알리는 엔진의 판이다.
constexpr const char* EngineVersion = "11.01";

// SDK의 기록 한 줄을 C#으로 넘기는 함수다. 여러 스레드에서 불릴 수 있다.
using LogCallback = NVSDK_NGX_AppLogCallback;

// 받을 곳이 없는 기록을 버린다. SDK가 파일에 따로 쓰지 않게 하려고 늘 연결한다.
void NVSDK_CONV DropLog(const char*, NVSDK_NGX_Logging_Level, NVSDK_NGX_Feature) {}

// DLSS DLL을 찾을 폴더와 기록 방법이다. 주소를 빌려 쓰므로 부르는 동안 이 개체가 살아 있어야 한다.
struct CommonInfo {
    const wchar_t* paths[1]; // DLL을 찾을 폴더 하나다.
    NVSDK_NGX_FeatureCommonInfo info{}; // SDK에 넘기는 구조체다.

    // 폴더와 기록 함수를 채운다. log가 없으면 기록을 끈다.
    CommonInfo(const wchar_t* library, LogCallback log) : paths{library} {
        info.PathListInfo.Path = paths;
        info.PathListInfo.Length = library ? 1u : 0u;
        info.LoggingInfo.LoggingCallback = log ? log : DropLog;
        info.LoggingInfo.MinimumLoggingLevel = log ? NVSDK_NGX_LOGGING_LEVEL_ON : NVSDK_NGX_LOGGING_LEVEL_OFF;
        info.LoggingInfo.DisableOtherLoggingSinks = true;
    }
};

// 장치를 만들기 전에 지원 여부와 확장을 묻는 구조체를 만든다.
NVSDK_NGX_FeatureDiscoveryInfo Discovery(const wchar_t* data, const CommonInfo& common) {
    NVSDK_NGX_FeatureDiscoveryInfo result{};
    result.SDKVersion = NVSDK_NGX_Version_API;
    result.FeatureID = NVSDK_NGX_Feature_SuperSampling;
    result.Identifier.IdentifierType = NVSDK_NGX_Application_Identifier_Type_Project_Id;
    result.Identifier.v.ProjectDesc = {ProjectId, NVSDK_NGX_ENGINE_TYPE_CUSTOM, EngineVersion};
    result.ApplicationDataPath = data;
    result.FeatureInfo = &common.info;
    return result;
}

// 확장 이름을 C#이 준 배열에 옮긴다. 배열이 모자라면 들어가는 만큼만 옮긴다.
std::int32_t CopyExtensions(NVSDK_NGX_Result result, std::uint32_t count, const VkExtensionProperties* source, VkExtensionProperties* target, std::int32_t capacity) {
    if (NVSDK_NGX_FAILED(result)) return static_cast<std::int32_t>(result);
    // 이름과 판을 그대로 복사한다.
    for (std::uint32_t index = 0; source && index < count && index < static_cast<std::uint32_t>(capacity); index++) target[index] = source[index];
    return static_cast<std::int32_t>(count);
}

// C#의 핸들 하나가 소유하는 DLSS 상태다. 장치 하나에 동시에 하나만 만든다.
struct Upscaler {
    ID3D12Device* dx12 = nullptr; // DirectX 12 장치다. Vulkan이면 비어 있다.
    VkDevice vulkan = nullptr; // Vulkan 논리 장치다. DirectX 12면 비어 있다.
    NVSDK_NGX_Parameter* parameters = nullptr; // SDK가 준 설정 묶음이다.
    NVSDK_NGX_Handle* feature = nullptr; // 만든 DLSS다.
    bool initialized = false; // SDK 초기화에 성공했는지다.

    // 만든 순서의 반대로 해제한다. GPU가 이 DLSS를 쓰는 명령을 모두 끝낸 뒤여야 한다.
    ~Upscaler() {
        if (vulkan) {
            if (feature) NVSDK_NGX_VULKAN_ReleaseFeature(feature);
            if (parameters) NVSDK_NGX_VULKAN_DestroyParameters(parameters);
            if (initialized) NVSDK_NGX_VULKAN_Shutdown1(vulkan);
        } else {
            if (feature) NVSDK_NGX_D3D12_ReleaseFeature(feature);
            if (parameters) NVSDK_NGX_D3D12_DestroyParameters(parameters);
            if (initialized) NVSDK_NGX_D3D12_Shutdown1(dx12);
        }
    }
};

// 만들 크기와 모델이다. C#의 같은 배치 구조체와 맞춘다.
struct CreateInfo {
    std::uint32_t renderWidth, renderHeight; // 확대 전 크기다.
    std::uint32_t outputWidth, outputHeight; // 확대한 크기다.
    std::int32_t quality; // NVSDK_NGX_PerfQuality_Value다.
    std::uint32_t preset; // NVSDK_NGX_DLSS_Hint_Render_Preset이다. 0이면 SDK의 기본값이다.
};

// 화면 한 장의 텍스처 주소다. DirectX 12는 자원만, Vulkan은 이미지·뷰·형식을 쓴다.
struct Texture {
    void* resource; // ID3D12Resource 또는 VkImage다.
    void* view; // VkImageView다. DirectX 12에서는 쓰지 않는다.
    std::uint32_t format; // VkFormat이다. DirectX 12에서는 쓰지 않는다.
    std::uint32_t width, height; // 크기다.
    std::uint32_t reserved; // 8바이트 정렬을 맞추는 0이다.
};

// 화면 한 장의 확대 입력이다. C#의 같은 배치 구조체와 맞춘다.
struct EvaluateInfo {
    Texture color, depth, motion, output; // 색, 깊이, 이전 위치까지의 이동, 결과다.
    float jitterX, jitterY; // 색을 옮긴 픽셀 거리다.
    float milliseconds; // 이전 화면부터 흐른 시간이다.
    std::int32_t reset; // 1이면 이전 누적을 버린다.
};

// 모델 선택과 만들기 구조체를 채운다. 어느 확대 방식으로 골라도 같은 모델이 쓰이도록 세 자리에 모두 적는다.
NVSDK_NGX_DLSS_Create_Params Configure(NVSDK_NGX_Parameter* parameters, const CreateInfo& info) {
    NVSDK_NGX_Parameter_SetUI(parameters, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Quality, info.preset);
    NVSDK_NGX_Parameter_SetUI(parameters, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Balanced, info.preset);
    NVSDK_NGX_Parameter_SetUI(parameters, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_Performance, info.preset);
    NVSDK_NGX_Parameter_SetUI(parameters, NVSDK_NGX_Parameter_DLSS_Hint_Render_Preset_UltraPerformance, info.preset);
    NVSDK_NGX_Parameter_SetI(parameters, NVSDK_NGX_Parameter_FreeMemOnReleaseFeature, 1);
    NVSDK_NGX_DLSS_Create_Params create{};
    create.Feature = {info.renderWidth, info.renderHeight, info.outputWidth, info.outputHeight, static_cast<NVSDK_NGX_PerfQuality_Value>(info.quality)};
    // 색은 감마가 적용된 8비트이고 움직임은 확대 전 크기다.
    create.InFeatureCreateFlags = NVSDK_NGX_DLSS_Feature_Flags_MVLowRes;
    return create;
}

// SDK가 이 시스템에서 DLSS를 쓸 수 있다고 하는지 본다.
NVSDK_NGX_Result Available(NVSDK_NGX_Parameter* parameters) {
    int available = 0;
    NVSDK_NGX_Result result = NVSDK_NGX_Parameter_GetI(parameters, NVSDK_NGX_Parameter_SuperSampling_Available, &available);
    if (NVSDK_NGX_SUCCEED(result) && available) return NVSDK_NGX_Result_Success;
    int reason = 0;
    NVSDK_NGX_Parameter_GetI(parameters, NVSDK_NGX_Parameter_SuperSampling_FeatureInitResult, &reason);
    return NVSDK_NGX_FAILED(reason) ? static_cast<NVSDK_NGX_Result>(reason) : NVSDK_NGX_Result_FAIL_FeatureNotSupported;
}

// Vulkan 이미지를 SDK의 자원 설명으로 바꾼다.
NVSDK_NGX_Resource_VK Wrap(const Texture& texture, bool writable) {
    return NVSDK_NGX_Create_ImageView_Resource_VK(static_cast<VkImageView>(texture.view), static_cast<VkImage>(texture.resource), {1, 0, 1, 0, 1},
        static_cast<VkFormat>(texture.format), texture.width, texture.height, writable);
}

} // namespace

// DirectX 12 어댑터가 DLSS를 지원하는지 장치를 만들기 전에 묻는다. 0이면 지원하고, 양수면 이유 비트, 음수면 SDK 오류다.
NETSTORM_DLSS_API std::int32_t NetstormDlssDx12Requirements(IDXGIAdapter* adapter, const wchar_t* data, const wchar_t* library, LogCallback log) {
    CommonInfo common(library, log);
    NVSDK_NGX_FeatureDiscoveryInfo discovery = Discovery(data, common);
    NVSDK_NGX_FeatureRequirement requirement{};
    NVSDK_NGX_Result result = NVSDK_NGX_D3D12_GetFeatureRequirements(adapter, &discovery, &requirement);
    return NVSDK_NGX_FAILED(result) ? static_cast<std::int32_t>(result) : static_cast<std::int32_t>(requirement.FeatureSupported);
}

// Vulkan 물리 장치가 DLSS를 지원하는지 묻는다. 결과의 뜻은 DirectX 12와 같다.
NETSTORM_DLSS_API std::int32_t NetstormDlssVulkanRequirements(VkInstance instance, VkPhysicalDevice physicalDevice, const wchar_t* data, const wchar_t* library, LogCallback log) {
    CommonInfo common(library, log);
    NVSDK_NGX_FeatureDiscoveryInfo discovery = Discovery(data, common);
    NVSDK_NGX_FeatureRequirement requirement{};
    NVSDK_NGX_Result result = NVSDK_NGX_VULKAN_GetFeatureRequirements(instance, physicalDevice, &discovery, &requirement);
    return NVSDK_NGX_FAILED(result) ? static_cast<std::int32_t>(result) : static_cast<std::int32_t>(requirement.FeatureSupported);
}

// DLSS가 요구하는 Vulkan 확장을 옮긴다. physicalDevice가 없으면 인스턴스 확장, 있으면 장치 확장이다. 확장 수를 돌려주며 음수면 SDK 오류다.
NETSTORM_DLSS_API std::int32_t NetstormDlssVulkanExtensions(VkInstance instance, VkPhysicalDevice physicalDevice, const wchar_t* data, const wchar_t* library,
    VkExtensionProperties* target, std::int32_t capacity) {
    CommonInfo common(library, nullptr);
    NVSDK_NGX_FeatureDiscoveryInfo discovery = Discovery(data, common);
    std::uint32_t count = 0;
    VkExtensionProperties* properties = nullptr;
    NVSDK_NGX_Result result = physicalDevice
        ? NVSDK_NGX_VULKAN_GetFeatureDeviceExtensionRequirements(instance, physicalDevice, &discovery, &count, &properties)
        : NVSDK_NGX_VULKAN_GetFeatureInstanceExtensionRequirements(&discovery, &count, &properties);
    return CopyExtensions(result, count, properties, target, capacity);
}

// DirectX 12 장치에 DLSS를 만든다. 명령 목록은 기록 중이어야 하며, 제출해 끝난 뒤에 evaluate를 부른다. 실패하면 handle은 비고 SDK 오류를 돌려준다.
NETSTORM_DLSS_API std::int32_t NetstormDlssCreateDx12(ID3D12Device* device, ID3D12GraphicsCommandList* commands, const CreateInfo* info,
    const wchar_t* data, const wchar_t* library, LogCallback log, Upscaler** handle) {
    *handle = nullptr;
    Upscaler* created = new (std::nothrow) Upscaler();
    if (!created) return static_cast<std::int32_t>(NVSDK_NGX_Result_Fail);
    created->dx12 = device;
    CommonInfo common(library, log);
    NVSDK_NGX_Result result = NVSDK_NGX_D3D12_Init_with_ProjectID(ProjectId, NVSDK_NGX_ENGINE_TYPE_CUSTOM, EngineVersion, data, device, &common.info);
    created->initialized = NVSDK_NGX_SUCCEED(result);
    if (NVSDK_NGX_SUCCEED(result)) result = NVSDK_NGX_D3D12_GetCapabilityParameters(&created->parameters);
    if (NVSDK_NGX_SUCCEED(result)) result = Available(created->parameters);
    if (NVSDK_NGX_SUCCEED(result)) {
        NVSDK_NGX_DLSS_Create_Params create = Configure(created->parameters, *info);
        result = NGX_D3D12_CREATE_DLSS_EXT(commands, 1, 1, &created->feature, created->parameters, &create);
    }
    if (NVSDK_NGX_FAILED(result)) { delete created; return static_cast<std::int32_t>(result); }
    *handle = created;
    return 0;
}

// Vulkan 장치에 DLSS를 만든다. 명령 버퍼는 기록 중이어야 하며, 제출해 끝난 뒤에 evaluate를 부른다. 실패하면 handle은 비고 SDK 오류를 돌려준다.
NETSTORM_DLSS_API std::int32_t NetstormDlssCreateVulkan(VkInstance instance, VkPhysicalDevice physicalDevice, VkDevice device,
    PFN_vkGetInstanceProcAddr instanceProc, PFN_vkGetDeviceProcAddr deviceProc, VkCommandBuffer commands, const CreateInfo* info,
    const wchar_t* data, const wchar_t* library, LogCallback log, Upscaler** handle) {
    *handle = nullptr;
    Upscaler* created = new (std::nothrow) Upscaler();
    if (!created) return static_cast<std::int32_t>(NVSDK_NGX_Result_Fail);
    created->vulkan = device;
    CommonInfo common(library, log);
    NVSDK_NGX_Result result = NVSDK_NGX_VULKAN_Init_with_ProjectID(ProjectId, NVSDK_NGX_ENGINE_TYPE_CUSTOM, EngineVersion, data,
        instance, physicalDevice, device, instanceProc, deviceProc, &common.info);
    created->initialized = NVSDK_NGX_SUCCEED(result);
    if (NVSDK_NGX_SUCCEED(result)) result = NVSDK_NGX_VULKAN_GetCapabilityParameters(&created->parameters);
    if (NVSDK_NGX_SUCCEED(result)) result = Available(created->parameters);
    if (NVSDK_NGX_SUCCEED(result)) {
        NVSDK_NGX_DLSS_Create_Params create = Configure(created->parameters, *info);
        result = NGX_VULKAN_CREATE_DLSS_EXT1(device, commands, 1, 1, &created->feature, created->parameters, &create);
    }
    if (NVSDK_NGX_FAILED(result)) { delete created; return static_cast<std::int32_t>(result); }
    *handle = created;
    return 0;
}

// 확대 명령을 기록한다. 입력은 계산 셰이더가 읽는 상태, 결과는 UAV(Vulkan은 GENERAL) 상태여야 하고 끝난 뒤에도 그대로다.
// 명령 목록의 셰이더·디스크립터 상태는 SDK가 바꾸므로 호출자가 다시 설정한다. 0이면 성공이고 음수면 SDK 오류다.
NETSTORM_DLSS_API std::int32_t NetstormDlssEvaluate(Upscaler* handle, void* commands, const EvaluateInfo* info) {
    NVSDK_NGX_Result result;
    if (handle->vulkan) {
        NVSDK_NGX_Resource_VK color = Wrap(info->color, false), depth = Wrap(info->depth, false), motion = Wrap(info->motion, false), output = Wrap(info->output, true);
        NVSDK_NGX_VK_DLSS_Eval_Params evaluate{};
        evaluate.Feature.pInColor = &color;
        evaluate.Feature.pInOutput = &output;
        evaluate.pInDepth = &depth;
        evaluate.pInMotionVectors = &motion;
        evaluate.InJitterOffsetX = info->jitterX;
        evaluate.InJitterOffsetY = info->jitterY;
        evaluate.InRenderSubrectDimensions = {info->color.width, info->color.height};
        evaluate.InReset = info->reset;
        evaluate.InFrameTimeDeltaInMsec = info->milliseconds;
        result = NGX_VULKAN_EVALUATE_DLSS_EXT(static_cast<VkCommandBuffer>(commands), handle->feature, handle->parameters, &evaluate);
    } else {
        NVSDK_NGX_D3D12_DLSS_Eval_Params evaluate{};
        evaluate.Feature.pInColor = static_cast<ID3D12Resource*>(info->color.resource);
        evaluate.Feature.pInOutput = static_cast<ID3D12Resource*>(info->output.resource);
        evaluate.pInDepth = static_cast<ID3D12Resource*>(info->depth.resource);
        evaluate.pInMotionVectors = static_cast<ID3D12Resource*>(info->motion.resource);
        evaluate.InJitterOffsetX = info->jitterX;
        evaluate.InJitterOffsetY = info->jitterY;
        evaluate.InRenderSubrectDimensions = {info->color.width, info->color.height};
        evaluate.InReset = info->reset;
        evaluate.InFrameTimeDeltaInMsec = info->milliseconds;
        result = NGX_D3D12_EVALUATE_DLSS_EXT(static_cast<ID3D12GraphicsCommandList*>(commands), handle->feature, handle->parameters, &evaluate);
    }
    return NVSDK_NGX_FAILED(result) ? static_cast<std::int32_t>(result) : 0;
}

// DLSS와 SDK 초기화를 해제한다. 호출자가 먼저 GPU 작업이 끝나기를 기다린다.
NETSTORM_DLSS_API void NetstormDlssDestroy(Upscaler* handle) { delete handle; }
