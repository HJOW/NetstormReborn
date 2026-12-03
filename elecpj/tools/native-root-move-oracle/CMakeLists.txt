# 실제 CPP 참가자 이동 receiver를 창 없이 관측하는 검사 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronRootMoveOracle LANGUAGES CXX)
# 같은 체크아웃의 소스/Release 라이브러리를 기본값으로 읽는다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(root-move-oracle ../root-challenge-move-probe.cpp)
target_compile_features(root-move-oracle PRIVATE cxx_std_20)
target_compile_options(root-move-oracle PRIVATE /utf-8 /W4)
target_include_directories(root-move-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(root-move-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(root-move-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32)
