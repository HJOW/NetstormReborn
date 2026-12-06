# 메타67h의 실제 공개 CS 수신만 기존 제품 라이브러리에서 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormNativeMetaBattleOptionsOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(native-meta-battle-options-oracle ../native-meta-battle-options-probe.cpp)
target_compile_features(native-meta-battle-options-oracle PRIVATE cxx_std_20)
target_compile_options(native-meta-battle-options-oracle PRIVATE /utf-8 /W4)
target_include_directories(native-meta-battle-options-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(native-meta-battle-options-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(native-meta-battle-options-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# 디코더 의존 DLL만 복사하며 영상/음향은 실행하지 않는다.
add_custom_command(TARGET native-meta-battle-options-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:native-meta-battle-options-oracle>/NetstormSmacker.dll")
