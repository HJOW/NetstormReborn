# CPP 원문 observer/지연 큐의 compact 길이 오류만 별도 관측한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronRootCompactDelayOracle LANGUAGES CXX)
# 같은 Release 제품을 읽고 출력은 지정한 새 build에 둔다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(root-compact-delay-oracle ../root-compact-delay-probe.cpp)
target_compile_features(root-compact-delay-oracle PRIVATE cxx_std_20)
target_compile_options(root-compact-delay-oracle PRIVATE /utf-8 /W4)
target_include_directories(root-compact-delay-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(root-compact-delay-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(root-compact-delay-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
