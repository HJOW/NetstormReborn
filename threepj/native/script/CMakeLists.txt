# dotnetpj가 쓰는 QuickJS-ng 네이티브 DLL(NetstormScript)의 빌드 정의다. 상류와 cpppj 소스는 수정하지 않고 그대로 컴파일한다.
# 사용법: build-script.ps1이 이 폴더를 CMake 원천으로 넘긴다. NETSTORM_REPOSITORY로 저장소 루트를 바꿀 수 있다.
# 2026-12-25 MOD-2a(2.454)에서 추가했다.
cmake_minimum_required(VERSION 3.21)
project(NetstormScript LANGUAGES C CXX)
# quickjs-ng 원천과 cpppj 실행기 소스를 찾는 저장소 루트다.
set(NETSTORM_REPOSITORY "${CMAKE_CURRENT_SOURCE_DIR}/../../.." CACHE PATH "Netstorm repository root")
# 정적 라이브러리도 공유 라이브러리 안으로 들어가므로 위치 독립 코드로 만든다(Windows 밖에서만 의미가 있다).
set(CMAKE_POSITION_INDEPENDENT_CODE ON)
# 엔진 본체는 cpppj와 같은 고정 원천·같은 컴파일 정의를 쓴다. quickjs-libc(std/os)는 들어가지 않는다.
add_subdirectory("${NETSTORM_REPOSITORY}/cpppj/third_party/quickjs-ng" quickjs)
# 한도·동기 모듈 실행은 cpppj의 ScriptEngine.cpp를 그대로 쓰고 이 폴더는 C 함수 경계만 더한다.
add_library(NetstormScript SHARED NetstormScript.cpp "${NETSTORM_REPOSITORY}/cpppj/src/platform/ScriptEngine.cpp")
set_target_properties(NetstormScript PROPERTIES CXX_STANDARD 20 CXX_STANDARD_REQUIRED YES CXX_EXTENSIONS NO CXX_VISIBILITY_PRESET hidden)
target_include_directories(NetstormScript PRIVATE "${NETSTORM_REPOSITORY}/cpppj/src" "${NETSTORM_REPOSITORY}/cpppj/third_party/quickjs-ng")
target_link_libraries(NetstormScript PRIVATE NetstormQuickJs)
if(MSVC)
    # 한국어 주석을 시스템 코드 페이지로 읽지 않게 한다.
    target_compile_options(NetstormScript PRIVATE /utf-8 /W4 /EHsc)
elseif(UNIX AND NOT APPLE)
    # cpppj 소스가 쓰는 MSVC 블록 크기 함수의 glibc 대응 이름이다. Linux 빌드는 아직 확인하지 않았다.
    target_compile_definitions(NetstormScript PRIVATE _msize=malloc_usable_size)
    target_link_libraries(NetstormScript PRIVATE m)
endif()
