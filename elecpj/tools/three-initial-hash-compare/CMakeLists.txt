# 실제 세 Client 초기 관측의 해시 좌표를 cpppj 본문에 적용하는 독립 도구다.
cmake_minimum_required(VERSION 3.20)
project(NetstormInitialHashCompare LANGUAGES CXX)
add_executable(initial_hash_compare main.cpp ../../../cpppj/src/o/SquidHash.cpp)
target_include_directories(initial_hash_compare PRIVATE ../../../cpppj/src)
target_compile_features(initial_hash_compare PRIVATE cxx_std_20)
if(MSVC)
  target_compile_options(initial_hash_compare PRIVATE /utf-8)
endif()
