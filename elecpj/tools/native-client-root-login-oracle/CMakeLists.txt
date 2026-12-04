# CPP Client 주소/Root 로그인 응답의 실제 public 관측 도구만 별도 빌드한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronClientRootLoginOracle LANGUAGES CXX)
# 제품은 읽기만 하고 링크 입력과 출력 경로를 구별한다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(client-root-login-oracle ../root-login-probe.cpp)
target_compile_features(client-root-login-oracle PRIVATE cxx_std_20)
target_compile_options(client-root-login-oracle PRIVATE /utf-8 /W4)
target_include_directories(client-root-login-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(client-root-login-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(client-root-login-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
