# cpppj의 기존 Release 정적 라이브러리를 사용하는 개발 전용 설정 호환 도구다. 게임/원본은 빌드하거나 실행하지 않는다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronOptionsOracle LANGUAGES CXX)
# cpppj 헤더/라이브러리와 검사 출력은 저장소 안의 명시 경로를 사용한다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(options-oracle ../native-options-oracle.cpp)
target_compile_features(options-oracle PRIVATE cxx_std_20)
target_compile_options(options-oracle PRIVATE /utf-8 /W4)
target_include_directories(options-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(options-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(options-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32)
