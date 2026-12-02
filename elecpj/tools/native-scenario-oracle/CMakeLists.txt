# 기존 cpppj Release 라이브러리의 순수 시나리오 모델만 창 없이 호출하는 개발 검사 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronScenarioOracle LANGUAGES CXX)
# 사용자 입력/결과는 도구 인자로 지정하며 소스/라이브러리는 같은 저장소에서 읽는다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(scenario-model-oracle ../native-scenario-oracle.cpp)
target_compile_features(scenario-model-oracle PRIVATE cxx_std_20)
target_compile_options(scenario-model-oracle PRIVATE /utf-8 /W4)
target_include_directories(scenario-model-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(scenario-model-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(scenario-model-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32)
