# 같은 Release 제품 라이브러리로 복합 전송의 public 관측 도구를 빌드한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronCompositeOracle LANGUAGES CXX)
# 제품 경로는 읽기만 하고 빌드 출력은 호출자가 지정한 별도 디렉터리에 둔다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(composite-transport-oracle ../composite-transport-probe.cpp)
target_compile_features(composite-transport-oracle PRIVATE cxx_std_20)
target_compile_options(composite-transport-oracle PRIVATE /utf-8 /W4)
target_include_directories(composite-transport-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(composite-transport-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(composite-transport-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
