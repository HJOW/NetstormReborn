# 수정 없는 CPP 상태 수신/복제를 직접 컴파일하고 현재 실제 등록표 라이브러리와 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormStateBattleStartOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(state-battle-start-oracle ../state-battle-start-probe.cpp "${NETSTORM_REPO}/cpppj/src/o/RawStateBattleStart.cpp" "${NETSTORM_REPO}/cpppj/src/o/RawPacketCopy.cpp")
target_compile_features(state-battle-start-oracle PRIVATE cxx_std_20)
target_compile_options(state-battle-start-oracle PRIVATE /utf-8 /W4)
target_include_directories(state-battle-start-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_link_directories(state-battle-start-oracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release")
target_link_libraries(state-battle-start-oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
# 정적 라이브러리의 기존 import에 필요한 DLL만 복사하며 디코더/게임은 실행하지 않는다.
add_custom_command(TARGET state-battle-start-oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_REPO}/cpppj/build/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:state-battle-start-oracle>/NetstormSmacker.dll")
