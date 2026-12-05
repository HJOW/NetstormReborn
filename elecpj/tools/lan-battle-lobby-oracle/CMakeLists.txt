# 실제 CPP 대기실의 공개 API를 loopback TCP로 관측한다. GUI/게임/guest는 실행하지 않는다.
cmake_minimum_required(VERSION 3.25)
project(NetstormLanBattleLobbyOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(lan-battle-lobby-oracle ../lan-battle-lobby-probe.cpp "${NETSTORM_REPO}/cpppj/src/client/LanBattleRoutes.cpp" "${NETSTORM_REPO}/cpppj/src/client/LanBattleLobby.cpp")
target_compile_features(lan-battle-lobby-oracle PRIVATE cxx_std_20)
target_compile_options(lan-battle-lobby-oracle PRIVATE /utf-8 /W4)
target_include_directories(lan-battle-lobby-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(lan-battle-lobby-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(lan-battle-lobby-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# Client의 정적 링크가 참조하는 기존 디코더 DLL만 관측 EXE 옆에 복사한다. 재생은 실행하지 않는다.
add_custom_command(TARGET lan-battle-lobby-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:lan-battle-lobby-oracle>/NetstormSmacker.dll")
