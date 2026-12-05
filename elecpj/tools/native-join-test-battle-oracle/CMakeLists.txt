# 실제 공개 Native Join과 직접1bh 본문을 기존 제품 라이브러리에서 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormNativeJoinTestBattleOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(native-join-test-battle-oracle ../native-join-test-battle-probe.cpp)
target_compile_features(native-join-test-battle-oracle PRIVATE cxx_std_20)
target_compile_options(native-join-test-battle-oracle PRIVATE /utf-8 /W4)
target_include_directories(native-join-test-battle-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(native-join-test-battle-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(native-join-test-battle-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# 정적 Client 연결에 필요한 기존 디코더 DLL만 복사한다. 재생 장치는 실행하지 않는다.
add_custom_command(TARGET native-join-test-battle-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:native-join-test-battle-oracle>/NetstormSmacker.dll")
