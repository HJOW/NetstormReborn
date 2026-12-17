# 실제 cpppj 참가자 제거기를 독립 관측기에 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormMetaBattleRemoveProbe LANGUAGES CXX)
add_executable(meta-battle-remove-probe probe.cpp)
target_include_directories(meta-battle-remove-probe PRIVATE "${REPO}/cpppj/src")
target_compile_features(meta-battle-remove-probe PRIVATE cxx_std_20)
target_compile_options(meta-battle-remove-probe PRIVATE /utf-8)
target_link_directories(meta-battle-remove-probe PRIVATE "${REPO}/cpppj/build/lib/Release")
target_link_libraries(meta-battle-remove-probe PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
add_custom_command(TARGET meta-battle-remove-probe POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:meta-battle-remove-probe>/NetstormSmacker.dll")

