# 실제 C++ 소켓 지연 큐만 실행하는 console 관측 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronPacketDelayOracle LANGUAGES CXX)
# 기존 Release 라이브러리를 같은 체크아웃에서 읽는다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(packet-delay-oracle ../packet-delay-probe.cpp)
target_compile_features(packet-delay-oracle PRIVATE cxx_std_20)
target_compile_options(packet-delay-oracle PRIVATE /utf-8 /W4)
target_include_directories(packet-delay-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(packet-delay-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(packet-delay-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32 bcrypt)
