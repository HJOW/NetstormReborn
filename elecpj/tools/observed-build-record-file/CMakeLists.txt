cmake_minimum_required(VERSION 3.20)
project(observed_build_record_file LANGUAGES CXX)
set(CMAKE_CXX_STANDARD 17)
# 경계 관측 프로그램 세 개를 같은 이름 규칙으로 만든다.
foreach(probe buffer-boundary readonly-boundary readonly-close)
    add_executable(${probe} ${probe}-probe.cpp)
endforeach()
