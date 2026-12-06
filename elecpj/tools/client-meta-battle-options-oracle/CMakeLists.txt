# Client67h 공개 부모를 기존 제품 라이브러리에 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormClientMetaBattleOptionsOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(client-meta-battle-options-oracle ../client-meta-battle-options-probe.cpp)
target_compile_features(client-meta-battle-options-oracle PRIVATE cxx_std_20)
target_compile_options(client-meta-battle-options-oracle PRIVATE /utf-8 /W4)
target_include_directories(client-meta-battle-options-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(client-meta-battle-options-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(client-meta-battle-options-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# 디코더 의존 DLL만 배치하며 미디어는 실행하지 않는다.
add_custom_command(TARGET client-meta-battle-options-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:client-meta-battle-options-oracle>/NetstormSmacker.dll")
