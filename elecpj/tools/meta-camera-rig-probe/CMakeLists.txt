# CameraRig 관측기를 제품 라이브러리와 같은 의존성에 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormMetaCameraRigProbe LANGUAGES CXX)
add_executable(meta-camera-rig-probe probe.cpp)
target_include_directories(meta-camera-rig-probe PRIVATE "${REPO}/cpppj/src")
target_compile_features(meta-camera-rig-probe PRIVATE cxx_std_20)
target_compile_options(meta-camera-rig-probe PRIVATE /utf-8)
target_link_directories(meta-camera-rig-probe PRIVATE "${REPO}/cpppj/build/lib/Release")
target_link_libraries(meta-camera-rig-probe PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# 실행에 필요한 디코더 DLL을 관측기 옆에 둔다.
add_custom_command(TARGET meta-camera-rig-probe POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:meta-camera-rig-probe>/NetstormSmacker.dll")
# 독립 공장 관측은 실제 테스트용 Form TYPE 입력을 사용한다.
add_executable(meta-camera-factory-probe factory.cpp)
target_include_directories(meta-camera-factory-probe PRIVATE "${REPO}/cpppj/src" "${REPO}/cpppj/tests")
target_compile_features(meta-camera-factory-probe PRIVATE cxx_std_20)
target_compile_options(meta-camera-factory-probe PRIVATE /utf-8)
target_link_directories(meta-camera-factory-probe PRIVATE "${REPO}/cpppj/build/lib/Release")
target_link_libraries(meta-camera-factory-probe PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
add_custom_command(TARGET meta-camera-factory-probe POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:meta-camera-factory-probe>/NetstormSmacker.dll")
