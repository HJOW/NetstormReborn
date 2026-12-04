# 실제 CPP TCP의 현재 노드/등록표/재배치/반납을 게임 창 없이 관측하는 검사 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronTcpOwnerOracle LANGUAGES CXX)
# 같은 체크아웃의 소스/Release 라이브러리를 읽는다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(tcp-owner-oracle ../tcp-owner-probe.cpp)
target_compile_definitions(tcp-owner-oracle PRIVATE _CRT_SECURE_NO_WARNINGS)
target_compile_features(tcp-owner-oracle PRIVATE cxx_std_20)
target_compile_options(tcp-owner-oracle PRIVATE /utf-8 /W4)
target_include_directories(tcp-owner-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(tcp-owner-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(tcp-owner-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32 bcrypt)
