# 공개 Native 장기 Host 기본 전송 등록/수신의 콘솔 관측만 기존 제품 라이브러리에 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormHostTransmissionDefaultsOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(host-transmission-defaults-oracle ../host-transmission-defaults-probe.cpp)
target_compile_features(host-transmission-defaults-oracle PRIVATE cxx_std_20)
target_compile_options(host-transmission-defaults-oracle PRIVATE /utf-8 /W4)
target_include_directories(host-transmission-defaults-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(host-transmission-defaults-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(host-transmission-defaults-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# 디코더 의존 DLL만 복사하며 영상/화면/음향을 실행하지 않는다.
add_custom_command(TARGET host-transmission-defaults-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:host-transmission-defaults-oracle>/NetstormSmacker.dll")
