# 현재 CPP의 CoreData 읽기만 콘솔에서 관측하며 게임이나 창을 만들지 않는다.
cmake_minimum_required(VERSION 3.21)
project(NetstormCoreDataOracle LANGUAGES CXX)
# 기존 Release 라이브러리는 읽기만 하며 이 작은 타깃은 별도 빌드 폴더에 둔다.
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(CoreDataOracle core-data-load.cpp "${NETSTORM_REPO}/cpppj/src/client/FortCoreDataLoad.cpp")
target_compile_features(CoreDataOracle PRIVATE cxx_std_20)
target_include_directories(CoreDataOracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_compile_definitions(CoreDataOracle PRIVATE NOMINMAX WIN32_LEAN_AND_MEAN)
target_compile_options(CoreDataOracle PRIVATE /utf-8 /permissive-)
target_link_libraries(CoreDataOracle PRIVATE "${NETSTORM_REPO}/cpppj/build/lib/Release/netstorm.lib"
    ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler shell32 ole32 mmdevapi imm32)
