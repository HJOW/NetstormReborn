# 같은 CPP Release 라이브러리로 UDP owner의 실제 루프백 관측 도구를 빌드한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronUdpOwnerOracle LANGUAGES CXX)
# 제품 소스/라이브러리는 읽기만 하며 도구 산출물은 지정한 별도 build에 둔다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(udp-owner-oracle ../udp-owner-probe.cpp)
target_compile_definitions(udp-owner-oracle PRIVATE _CRT_SECURE_NO_WARNINGS)
target_compile_features(udp-owner-oracle PRIVATE cxx_std_20)
target_compile_options(udp-owner-oracle PRIVATE /utf-8 /W4)
target_include_directories(udp-owner-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(udp-owner-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(udp-owner-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32 bcrypt)
