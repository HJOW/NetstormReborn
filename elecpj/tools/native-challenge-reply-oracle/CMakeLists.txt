# 복원 CPP1Dh 본문만 직접 컴파일하며 제품 소스/빌드를 수정하지 않는다.
cmake_minimum_required(VERSION 3.25)
project(NetstormChallengeReplyOracle LANGUAGES CXX)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
add_executable(challenge-reply-oracle ../challenge-reply-probe.cpp "${NETSTORM_REPO}/cpppj/src/o/RawChallengeLoginReply.cpp")
target_compile_features(challenge-reply-oracle PRIVATE cxx_std_20)
target_compile_options(challenge-reply-oracle PRIVATE /utf-8 /W4)
target_include_directories(challenge-reply-oracle PRIVATE "${NETSTORM_REPO}/cpppj/src")
