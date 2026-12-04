# 실제 C++ TCP 입장 정책/복제/수명를 실행하는 console 도구다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronLocalTcpAdmissionOracle LANGUAGES CXX)
# 같은 체크아웃의 Release 라이브러리를 사용한다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(local-tcp-admission-oracle ../local-tcp-admission-probe.cpp)
target_compile_features(local-tcp-admission-oracle PRIVATE cxx_std_20)
target_compile_options(local-tcp-admission-oracle PRIVATE /utf-8 /W4)
target_include_directories(local-tcp-admission-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(local-tcp-admission-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(local-tcp-admission-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32 bcrypt)
