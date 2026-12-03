# 실제 CPP Root 시작/종료와 현재 TCP/UDP 수신자을 창 없이 관측하는 검사 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronRootLifecycleOracle LANGUAGES CXX)
# 같은 체크아웃의 소스/Release 라이브러리를 읽는다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(root-lifecycle-oracle ../root-lifecycle-probe.cpp)
target_compile_definitions(root-lifecycle-oracle PRIVATE _CRT_SECURE_NO_WARNINGS)
target_compile_features(root-lifecycle-oracle PRIVATE cxx_std_20)
target_compile_options(root-lifecycle-oracle PRIVATE /utf-8 /W4)
target_include_directories(root-lifecycle-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(root-lifecycle-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(root-lifecycle-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32)
