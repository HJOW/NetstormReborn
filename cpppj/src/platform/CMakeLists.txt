# 플랫폼 계층 (새로 쓰는 코드 — 원본에 대응하는 소스가 없다)
# 원본이 직접 부르던 Win32·DirectDraw·DirectSound·네트워크 API 를 대신해
# Windows 10/11 과 GUI 환경의 Linux 에서 창·화면·입력·소리·시계·파일을 제공한다.
# o/ 와 client/ 의 다시 만든 코드는 OS API 를 직접 부르지 않고 이 계층만 쓴다.
# 사용할 라이브러리는 아직 정하지 않았다 (../../docs/cpp-build.md 의 "정하지 않은 것").
target_sources(netstorm PRIVATE
    ModStore.cpp ModStore.h # 모드 설치/활성/교체/삭제와 실패 복구/늦은 오류 쓰기를 직렬화한다.
    ModLanConfig.cpp ModLanConfig.h # LAN 활성 구성/정규화 원문/신뢰 실행 자료의 공통 해시와 유계 바이트 형식이다.
    ScriptJson.cpp ScriptJson.h # JS UTF-16 문자열의 JSON/WTF-8 보존과 유효 UTF-8 로그 경계다.
    Console.cpp Console.h
    Bitmap.cpp Bitmap.h
    FileOutput.cpp FileOutput.h
    PortableStartup.cpp PortableStartup.h
    UserDataRoot.cpp UserDataRoot.h
    ErrorLog.cpp ErrorLog.h # 7차: 오류/예외/비정상 종료의 상세 로그(yyyyMMddHHmmss.log)와 공통 assertion 파일을 사용자 홈 logs에 남긴다.
    Json.cpp Json.h
    Png.cpp Png.h
    AudioLoopback.cpp AudioLoopback.h
    FrameRecorder.cpp FrameRecorder.h
    LegacyRegistryValue.cpp LegacyRegistryValue.h # Config의 실제 legacy 레지스트리 기본값 조회를 클라이언트/R이 공유한다.
    LanIpv4Name.cpp LanIpv4Name.h # 명시 LAN hostname의 첫 IPv4 조회와 개별 WSA 참조를 클라이언트/R이 공유한다.
)

target_link_libraries(netstorm PUBLIC advapi32) # RegOpenKeyA/RegQueryValueA와 성공한 키 반납의 실제 Windows 장치를 연결한다.
target_link_libraries(netstorm PUBLIC bcrypt) # 게임 난수를 소비하지 않는 Windows CNG SHA-256이다.

# 14차: QuickJS-ng 엔진(third_party/quickjs-ng)의 런타임·컨텍스트 생성/해제, 자원 한도와 시작 자체 검사다.
# 엔진 헤더 경로는 ScriptEngine.cpp 한 파일에만 알린다. netstorm 대상 전체의 포함 경로를 바꾸면 모든 소스가 다시 컴파일된다.
target_sources(netstorm PRIVATE ScriptEngine.cpp ScriptEngine.h)
target_sources(netstorm PRIVATE ModRuntime.cpp ModRuntime.h ModContract.h) # 공통 API를 독립 runtime/context 수명으로 실행한다.
target_sources(netstorm PRIVATE ModIsolation.h) # guest 실행 전 내장 객체/동적 컴파일 권한을 닫는다.
target_sources(netstorm PRIVATE ModPackage.cpp ModPackage.h ModPrelude.h) # 사용자 원문을 실행하지 않는 공통 AST 검증기다.
target_sources(netstorm PRIVATE ModFiles.cpp ModFiles.h) # 사용자 Mods 안의 실제 핸들/재분석 지점/경로를 검증한다.
set_source_files_properties(ScriptEngine.cpp TARGET_DIRECTORY netstorm PROPERTIES INCLUDE_DIRECTORIES "${PROJECT_SOURCE_DIR}/third_party/quickjs-ng")
target_link_libraries(netstorm PUBLIC NetstormQuickJs) # 정적 엔진 라이브러리이며 PRIVATE 포함 경로/정의만 가져 netstorm 컴파일 명령줄을 바꾸지 않는다.
