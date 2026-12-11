# 실제 재접속 난수 기록을 cpppj 원본 대응 본문으로 비교하는 독립 명령행 도구다.
cmake_minimum_required(VERSION 3.20)
project(NetstormRandomCompare LANGUAGES CXX)
add_executable(random_compare main.cpp ../../../cpppj/src/o/SpStore.cpp)
target_include_directories(random_compare PRIVATE ../../../cpppj/src)
target_compile_features(random_compare PRIVATE cxx_std_20)
if(MSVC)
  target_compile_options(random_compare PRIVATE /utf-8)
endif()
