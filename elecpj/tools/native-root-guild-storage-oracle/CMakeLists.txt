# 실제 CPP 길드와 요청 writer을 창 없이 관측하는 검사 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronRootGuildStorageOracle LANGUAGES CXX)
# 같은 체크아웃의 소스/Release 라이브러리를 읽는다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(root-guild-storage-oracle ../root-shared-guild-storage-probe.cpp)
target_compile_features(root-guild-storage-oracle PRIVATE cxx_std_20)
target_compile_options(root-guild-storage-oracle PRIVATE /utf-8 /W4)
target_include_directories(root-guild-storage-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(root-guild-storage-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(root-guild-storage-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32)
