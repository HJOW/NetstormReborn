# 실제 LAN 대기실의 지역 wire 함수와 광고 경로를 콘솔에서 직접 관측한다. 소켓/게임은 실행하지 않는다.
cmake_minimum_required(VERSION 3.25)
project(NetstormLanLobbyWireOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(lan-lobby-wire-oracle ../lan-lobby-wire-probe.cpp "${NETSTORM_REPO}/cpppj/src/client/LanBattleRoutes.cpp")
target_compile_features(lan-lobby-wire-oracle PRIVATE cxx_std_20)
target_compile_options(lan-lobby-wire-oracle PRIVATE /utf-8 /W4)
target_include_directories(lan-lobby-wire-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(lan-lobby-wire-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(lan-lobby-wire-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# Client의 정적 링크가 참조하는 기존 디코더 DLL만 관측 EXE 옆에 복사한다. 재생은 실행하지 않는다.
add_custom_command(TARGET lan-lobby-wire-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:lan-lobby-wire-oracle>/NetstormSmacker.dll")
