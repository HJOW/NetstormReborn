# 실제 Client 참가자 Core 관측기를 제품 라이브러리에 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormMetaParticipantCoreProbe LANGUAGES CXX)
add_executable(meta-participant-core-probe probe.cpp)
target_include_directories(meta-participant-core-probe PRIVATE "${REPO}/cpppj/src")
target_compile_features(meta-participant-core-probe PRIVATE cxx_std_20)
target_compile_options(meta-participant-core-probe PRIVATE /utf-8)
target_link_directories(meta-participant-core-probe PRIVATE "${REPO}/cpppj/build/lib/Release")
target_link_libraries(meta-participant-core-probe PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# 실행에 필요한 디코더 DLL을 관측기 옆에 둔다.
add_custom_command(TARGET meta-participant-core-probe POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:meta-participant-core-probe>/NetstormSmacker.dll")
