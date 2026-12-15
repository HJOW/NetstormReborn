# 창 없는 TYPE 관측기를 실제 C++ 데이터 구조에 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormSurfaceTypesOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(surface-types-oracle ../surface-types-probe.cpp ../lan-scene-oracle/observed-surface-types.cpp)
target_compile_features(surface-types-oracle PRIVATE cxx_std_20)
target_compile_options(surface-types-oracle PRIVATE /utf-8 /W4)
target_include_directories(surface-types-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
