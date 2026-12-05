# 실제 공개 Native 준비와 전체 저장 조합을 콘솔에서 관측한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormNativeFortDescendSnapshotOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(native-fort-descend-snapshot-oracle ../native-fort-descend-snapshot-probe.cpp "${NETSTORM_REPO}/cpppj/src/client/NativeFortSnapshot.cpp")
target_compile_features(native-fort-descend-snapshot-oracle PRIVATE cxx_std_20)
target_compile_options(native-fort-descend-snapshot-oracle PRIVATE /utf-8 /W4)
target_include_directories(native-fort-descend-snapshot-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(native-fort-descend-snapshot-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(native-fort-descend-snapshot-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# Client의 정적 링크가 참조하는 기존 디코더 DLL만 관측 EXE 옆에 복사한다. 재생은 실행하지 않는다.
add_custom_command(TARGET native-fort-descend-snapshot-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:native-fort-descend-snapshot-oracle>/NetstormSmacker.dll")
