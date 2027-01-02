// NVIDIA DLSS SDK의 Vulkan 헤더가 이름만 쓰는 Vulkan 형식의 최소 선언이다.
// 사용법: nvsdk_ngx_vk.h보다 먼저 포함한다. Vulkan SDK를 설치하지 않아도 연결 DLL을 빌드하려고 두었다.
// 크기와 순서는 Vulkan 1.0 규격으로 고정되어 있다(64비트 전용). 2027-01-02 DN-DLSS-2(2.527)에서 추가했다.
#pragma once
#include <cstdint>

static_assert(sizeof(void*) == 8, "64비트에서만 쓴다"); // 32비트에서는 핸들 일부가 정수라 배치가 다르다.

typedef struct VkInstance_T* VkInstance; // 인스턴스 핸들이다.
typedef struct VkPhysicalDevice_T* VkPhysicalDevice; // 물리 장치 핸들이다.
typedef struct VkDevice_T* VkDevice; // 논리 장치 핸들이다.
typedef struct VkCommandBuffer_T* VkCommandBuffer; // 명령 버퍼 핸들이다.
typedef struct VkImage_T* VkImage; // 이미지 핸들이다.
typedef struct VkImageView_T* VkImageView; // 이미지 뷰 핸들이다.
typedef struct VkBuffer_T* VkBuffer; // 버퍼 핸들이다.

// 픽셀 형식 번호다. 값은 C# 쪽이 넘기므로 이름은 선언하지 않는다.
typedef enum VkFormat { VK_FORMAT_UNDEFINED = 0, VK_FORMAT_MAX_ENUM = 0x7FFFFFFF } VkFormat;

// 이미지에서 쓰는 밉과 층의 범위다.
typedef struct VkImageSubresourceRange {
    std::uint32_t aspectMask; // 색·깊이 같은 면의 종류다. 1이 색이다.
    std::uint32_t baseMipLevel; // 첫 밉 번호다.
    std::uint32_t levelCount; // 밉 개수다.
    std::uint32_t baseArrayLayer; // 첫 층 번호다.
    std::uint32_t layerCount; // 층 개수다.
} VkImageSubresourceRange;

// 확장 하나의 이름과 판이다.
typedef struct VkExtensionProperties {
    char extensionName[256]; // 널로 끝나는 이름이다.
    std::uint32_t specVersion; // 확장 규격의 판이다.
} VkExtensionProperties;

typedef void(__stdcall* PFN_vkVoidFunction)(void); // 조회로 얻은 함수의 일반 형식이다.
typedef PFN_vkVoidFunction(__stdcall* PFN_vkGetInstanceProcAddr)(VkInstance instance, const char* name); // 인스턴스 함수 조회다.
typedef PFN_vkVoidFunction(__stdcall* PFN_vkGetDeviceProcAddr)(VkDevice device, const char* name); // 장치 함수 조회다.
