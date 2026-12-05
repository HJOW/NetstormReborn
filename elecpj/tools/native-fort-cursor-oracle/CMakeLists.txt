# CPP의 같은 번역 단위에 포함한 실제 내부 cursor를 콘솔에서 관측한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormNativeFortCursorOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(native-fort-cursor-oracle ../native-fort-cursor-probe.cpp)
target_compile_features(native-fort-cursor-oracle PRIVATE cxx_std_20)
target_compile_options(native-fort-cursor-oracle PRIVATE /utf-8 /W4)
target_include_directories(native-fort-cursor-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(native-fort-cursor-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(native-fort-cursor-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# Client의 정적 링크가 참조하는 기존 디코더 DLL만 관측 EXE 옆에 복사한다. 재생은 실행하지 않는다.
add_custom_command(TARGET native-fort-cursor-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:native-fort-cursor-oracle>/NetstormSmacker.dll")
