# 실제 CPP 연결 owner 관측 도구이며 제품/기존 빌드는 수정하지 않는다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronClientConnectionOracle LANGUAGES CXX)
# 지정한 새 build에서 같은 Release 제품을 링크한다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(client-connection-owner-oracle ../client-connection-owner-probe.cpp)
target_compile_features(client-connection-owner-oracle PRIVATE cxx_std_20)
target_compile_options(client-connection-owner-oracle PRIVATE /utf-8 /W4)
target_include_directories(client-connection-owner-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(client-connection-owner-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(client-connection-owner-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
