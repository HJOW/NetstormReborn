# CPP 사용자 패킷 기록의 console 관측만 새 build에 링크한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormElectronClientPacketRecordOracle LANGUAGES CXX)
# 제품/기존 빌드 경로는 읽기만 한다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "cpppj Release 라이브러리 위치")
add_executable(client-packet-record-oracle ../client-packet-record-probe.cpp)
target_compile_features(client-packet-record-oracle PRIVATE cxx_std_20)
target_compile_options(client-packet-record-oracle PRIVATE /utf-8 /W4)
target_include_directories(client-packet-record-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(client-packet-record-oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(client-packet-record-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
