# dotnetpj가 DLSS 화면 확대를 부를 때 쓰는 연결 DLL(NetstormDlss)의 빌드 정의다.
# 사용법: build-dlss.ps1이 이 폴더를 CMake 원천으로 넘긴다. SDK 폴더는 NETSTORM_DLSS_SDK로 바꿀 수 있다.
# NVIDIA SDK의 정적 라이브러리는 Windows x64용 /MT 판 하나만 쓴다. 2027-01-02 DN-DLSS-2(2.527)에서 추가했다.
cmake_minimum_required(VERSION 3.21)
project(NetstormDlss LANGUAGES CXX)
# SDK의 include 폴더와 nvsdk_ngx_s.lib가 있는 폴더다. 저장소에는 커밋하지 않는다.
set(NETSTORM_DLSS_SDK "${CMAKE_CURRENT_SOURCE_DIR}/../../third_party/nvidia-dlss" CACHE PATH "NVIDIA DLSS SDK directory")
add_library(NetstormDlss SHARED NetstormDlss.cpp)
set_target_properties(NetstormDlss PROPERTIES CXX_STANDARD 17 CXX_STANDARD_REQUIRED YES CXX_EXTENSIONS NO)
target_include_directories(NetstormDlss PRIVATE "${NETSTORM_DLSS_SDK}/include")
target_link_libraries(NetstormDlss PRIVATE "${NETSTORM_DLSS_SDK}/nvsdk_ngx_s.lib")
# 한국어 주석을 시스템 코드 페이지로 읽지 않게 한다.
target_compile_options(NetstormDlss PRIVATE /utf-8 /W4 /EHsc)
