# 기존 CPP Release 컨트롤러를 창 없이 호출하는 개발 대조 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronScenarioControllerOracle LANGUAGES CXX)
# 같은 저장소의 헤더와 사용자가 지정할 수 있는 기존 빌드 라이브러리다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(scenario-controller-oracle ../native-scenario-controller-oracle.cpp)
target_compile_features(scenario-controller-oracle PRIVATE cxx_std_20)
target_compile_options(scenario-controller-oracle PRIVATE /utf-8 /W4)
target_include_directories(scenario-controller-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(scenario-controller-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(scenario-controller-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32)
