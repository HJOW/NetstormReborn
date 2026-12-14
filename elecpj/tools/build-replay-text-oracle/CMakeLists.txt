# C++ CRT 텍스트 FILE의 독립 관측 프로그램을 빌드한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormBuildReplayTextOracle LANGUAGES CXX)
add_executable(build-replay-text-probe ../build-replay-text-probe.cpp)
target_compile_features(build-replay-text-probe PRIVATE cxx_std_20)
target_compile_options(build-replay-text-probe PRIVATE /utf-8 /W4)
