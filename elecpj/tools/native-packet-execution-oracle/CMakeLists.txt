# 실제 C++ 실행 장부/수신기 진입 관측만 실행하는 console 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronPacketExecutionOracle LANGUAGES CXX)
# 기존 Release 라이브러리와 같은 체크아웃을 사용한다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(packet-execution-oracle ../packet-execution-probe.cpp)
target_compile_features(packet-execution-oracle PRIVATE cxx_std_20)
target_compile_options(packet-execution-oracle PRIVATE /utf-8 /W4)
target_include_directories(packet-execution-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(packet-execution-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(packet-execution-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32 bcrypt)
