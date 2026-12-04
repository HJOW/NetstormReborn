# 실제 CPP Client NSInfo의 현재 목록/출력 관측 도구만 별도 빌드한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronClientServerListOracle LANGUAGES CXX)
# 제품 소스/라이브러리는 읽기만 하고 출력은 지정한 새 build에 둔다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(client-server-list-oracle ../client-server-list-probe.cpp)
target_compile_features(client-server-list-oracle PRIVATE cxx_std_20)
target_compile_options(client-server-list-oracle PRIVATE /utf-8 /W4)
target_include_directories(client-server-list-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(client-server-list-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(client-server-list-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
