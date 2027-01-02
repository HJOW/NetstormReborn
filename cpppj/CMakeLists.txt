# NetStorm C++ 빌드 (cpppj/)
# 기존 게임을 디컴파일한 소스를 토대로 공용 데이터·시간·프로세스 계층을 복원하는 프로젝트다.
# 설명: README.md, ../docs/cpp-build.md
cmake_minimum_required(VERSION 3.21)

project(NetstormCpp
    VERSION 11.01
    DESCRIPTION "NetStorm: Islands at War - C++ build reconstructed from the decompiled original"
    LANGUAGES C CXX RC)

# cpppj는 Windows 전용이다(AGENTS.md). 원본과 같은 Win32 API를 직접 쓴다.
if(NOT WIN32)
    message(FATAL_ERROR "cpppj builds on Windows only")
endif()

# Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 MSVC(v145, _MSC_VER 1950)부터 받는다.
# 이전 도구로 만든 배포본이 섞이지 않게 구성 단계에서 멈춘다 (2027-01-02, 2022에서 올림)
if(MSVC AND MSVC_VERSION LESS 1950)
    message(FATAL_ERROR "cpppj needs the C++ tools of Visual Studio 2026 (Insiders included) or Build Tools 2026 (found MSVC_VERSION ${MSVC_VERSION}). Use a new build folder if this one was configured with an older version.")
endif()

# C++ 표준: C++20 (MSVC 2026)
set(CMAKE_CXX_STANDARD 20)
# 표준을 지원하지 않는 컴파일러에서는 조용히 낮추지 않고 구성 단계에서 멈춘다
set(CMAKE_CXX_STANDARD_REQUIRED ON)
# 컴파일러 고유 확장(gnu++20 등)은 쓰지 않는다
set(CMAKE_CXX_EXTENSIONS OFF)
# 편집기·분석 도구용 compile_commands.json 을 빌드 폴더에 만든다 (Ninja·Makefile 생성기에서만 생긴다)
set(CMAKE_EXPORT_COMPILE_COMMANDS ON)

# 새 빌드 폴더는 게임만 구성한다. 테스트/기존 전체 빌드는 ON 또는 build-cpppj.ps1에서 선택한다.
# 기존 캐시의 ON 값은 CMake가 보존하므로 게임 전용 전환에는 명시적으로 OFF를 전달한다.
option(NETSTORM_BUILD_TESTS "단위 테스트 빌드 대상을 추가한다" OFF)

# 실행 파일과 라이브러리를 빌드 폴더의 한곳에 모은다 (게임 데이터·글꼴을 실행 파일 기준으로 찾기 쉽게)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin")
set(CMAKE_ARCHIVE_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/lib")

# 공통 컴파일 옵션 함수(netstorm_apply_compiler_options)
include(cmake/CompilerOptions.cmake)

# 원본32비트 Smackw32.dll 대신 Windows10/11의64비트 호스트에서 사용할 별도 C 디코더 DLL을 만든다.
add_subdirectory(third_party/libsmacker)
# 14차: QuickJS-ng JavaScript 엔진(v0.18.0, MIT)을 정적 라이브러리로 만든다. 소스는 저장소에 고정해 두고 빌드 중 내려받지 않는다.
add_subdirectory(third_party/quickjs-ng)
add_subdirectory(src)

if(NETSTORM_BUILD_TESTS)
    # enable_testing() 은 최상위 CMakeLists 에서 불러야 빌드 폴더에서 ctest 가 테스트를 찾는다
    enable_testing()
    add_subdirectory(tests)
endif()
