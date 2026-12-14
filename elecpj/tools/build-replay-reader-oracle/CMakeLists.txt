# 원본 판독 본문을 콘솔 관측 도구에 직접 연결한다.
cmake_minimum_required(VERSION 3.25)
project(NetstormBuildReplayReaderOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(build-replay-reader-oracle ../build-replay-reader-probe.cpp "${NETSTORM_REPO}/cpppj/src/client/RawBuildReplay.cpp")
target_include_directories(build-replay-reader-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
target_compile_features(build-replay-reader-oracle PRIVATE cxx_std_20)
target_compile_options(build-replay-reader-oracle PRIVATE /utf-8 /W4)
