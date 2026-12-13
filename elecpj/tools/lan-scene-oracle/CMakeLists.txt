# 제품의 기존 Session 덤프를 읽기 전용 MCP 도구로 노출한 검사 실행본만 만든다.
cmake_minimum_required(VERSION 3.25)
project(NetstormLanSceneOracle LANGUAGES CXX RC)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "기존 cpppj Release 빌드")
option(LAN_SCENE_RECORD_PACKETS "기존 ClientPacketRecord로 실제 송수신 패킷을 관측" OFF)
option(LAN_SCENE_RECORD_TIME "기존 OS 시각 반환값과 프레임 경계만 순서대로 관측" OFF)
option(LAN_SCENE_RECORD_FRAMES "실제 주루프 프레임 시작/종료 상태를 읽기만 함" OFF)
set(protocol "${NETSTORM_REPO}/cpppj/src/app/McpServer.cpp")
set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${protocol}")
file(READ "${protocol}" scene_protocol)

# 원문에 지정한 표지가 정확히 한 번 있을 때만 읽기 도구의 선언/분배를 추가한다.
function(scene_replace_once original replacement)
    string(FIND "${scene_protocol}" "${original}" found)
    if(found EQUAL -1)
        message(FATAL_ERROR "LAN 관측기 교체 표지 없음: ${original}")
    endif()
    string(REPLACE "${original}" "" remaining "${scene_protocol}")
    string(LENGTH "${scene_protocol}" before_length)
    string(LENGTH "${remaining}" after_length)
    string(LENGTH "${original}" marker_length)
    math(EXPR removed "${before_length} - ${after_length}")
    if(NOT removed EQUAL marker_length)
        message(FATAL_ERROR "LAN 관측기 교체 표지가 여러 번 등장함")
    endif()
    string(REPLACE "${original}" "${replacement}" patched "${scene_protocol}")
    set(scene_protocol "${patched}" PARENT_SCOPE)
endfunction()

scene_replace_once([=[#include "client/UberGump.h"]=] [=[#include "client/UberGump.h"
#include "client/SessionStateDump.h" // 검사 실행본의 읽기 전용 전체 Session 관측이다.]=])
scene_replace_once([=["netstorm_quit", "netstorm_watch_bridge"};]=] [=["netstorm_quit", "netstorm_watch_bridge", "netstorm_session_dump"};]=])
scene_replace_once([=[    Json reportProperties;]=] [=[    tools.Push(Tool("netstorm_session_dump", "현재 실제 Session 전체를 기존 TSV 형식으로 읽기만 한다.", Json::MakeObject()));
    Json reportProperties;]=])
scene_replace_once([=[            else if (call.name == "netstorm_watch_bridge")]=] [=[            else if (call.name == "netstorm_session_dump") Send(McpProtocol::TextResult(call.id, client.Menu() ? client.Menu()->SessionStateDump() : netstorm::client::DumpSessionState(client, nullptr)));
            else if (call.name == "netstorm_watch_bridge")]=])
file(WRITE "${CMAKE_CURRENT_BINARY_DIR}/McpServerScene.cpp" "${scene_protocol}")

# 라이브러리의 원래 MCP 번역 단위 대신 관측 분배기만 링크하며 게임 본문은 수정하지 않는다.
add_executable(lan_scene_oracle
    "${NETSTORM_REPO}/cpppj/src/app/main.cpp"
    "${CMAKE_CURRENT_BINARY_DIR}/McpServerScene.cpp"
    "${NETSTORM_REPO}/cpppj/src/app/ProductVersion.rc"
    "${NETSTORM_REPO}/cpppj/src/app/NetstormCpp.manifest")
set_target_properties(lan_scene_oracle PROPERTIES OUTPUT_NAME Netstorm)
target_compile_features(lan_scene_oracle PRIVATE cxx_std_20)
target_compile_options(lan_scene_oracle PRIVATE $<$<COMPILE_LANGUAGE:CXX>:/utf-8> $<$<COMPILE_LANGUAGE:CXX>:/bigobj>)
target_include_directories(lan_scene_oracle PRIVATE "${NETSTORM_REPO}/cpppj/src" "${NETSTORM_REPO}/cpppj/src/app")
target_link_directories(lan_scene_oracle PRIVATE "${NETSTORM_CPP_BUILD}/lib/Release")
target_link_libraries(lan_scene_oracle PRIVATE netstorm NetstormQuickJs NetstormSmacker ws2_32 version iphlpapi winmm d3d11 dxgi d3dcompiler dwmapi shell32 ole32 mmdevapi imm32 bcrypt)
if(LAN_SCENE_RECORD_PACKETS)
    # 같은 기존 기록기의 생성자에서 파일만 연다. 패킷·시드·성공 상태는 수정하지 않는다.
    set(record "${NETSTORM_REPO}/cpppj/src/client/ClientPacketRecord.cpp")
    set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${record}")
    file(READ "${record}" record_source)
    set(record_marker [=[throw std::invalid_argument("Client 패킷 기록의 실제 프레임 owner 누락");]=])
    string(FIND "${record_source}" "${record_marker}" record_position)
    if(record_position EQUAL -1)
        message(FATAL_ERROR "기존 패킷 기록기 생성자 관측 표지 없음")
    endif()
    string(REPLACE "${record_marker}" "${record_marker}Open(\"lan-scene-packets.dat\");" record_source "${record_source}")
    file(WRITE "${CMAKE_CURRENT_BINARY_DIR}/ClientPacketRecordScene.cpp" "${record_source}")
    target_sources(lan_scene_oracle PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/ClientPacketRecordScene.cpp")
endif()
if(LAN_SCENE_RECORD_TIME)
    # 제품 파일을 바꾸지 않고 세 공개 시각 함수의 실제 반환값에 관측 wrapper만 연결한다.
    set(time_source_path "${NETSTORM_REPO}/cpppj/src/client/ClientTimeSource.cpp")
    set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${time_source_path}")
    file(READ "${time_source_path}" time_source)
    foreach(method IN ITEMS ClientMilliseconds ClientUnixSeconds AdvanceFixedClientTime)
        # 각 정의가 한 번일 때만 이름을 바꿔 원래 몸체와 결과를 그대로 실행한다.
        set(marker "${method}() {")
        string(REPLACE "${marker}" "" remaining "${time_source}")
        string(LENGTH "${time_source}" before_length)
        string(LENGTH "${remaining}" after_length)
        string(LENGTH "${marker}" marker_length)
        math(EXPR removed "${before_length} - ${after_length}")
        if(NOT removed EQUAL marker_length)
            message(FATAL_ERROR "시각 관측 정의가 정확히 한 번이어야 함: ${method}")
        endif()
        string(REPLACE "${marker}" "ObservedReal${marker}" time_source "${time_source}")
    endforeach()
    file(WRITE "${CMAKE_CURRENT_BINARY_DIR}/ClientTimeSourceScene.cpp" "${time_source}")
    target_sources(lan_scene_oracle PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/ClientTimeSourceScene.cpp" observed-time.cpp)
endif()
if(LAN_SCENE_RECORD_FRAMES)
    if(NOT LAN_SCENE_RECORD_TIME)
        message(FATAL_ERROR "프레임 관측에는 같은 실행의 시각 관측이 필요함")
    endif()
    # 이미 파일에 쓴 MCP 사본과 별도로 ClientMain 사본의 읽기 관측 두 지점만 추가한다.
    set(client_source_path "${NETSTORM_REPO}/cpppj/src/client/ClientMain.cpp")
    set_property(DIRECTORY APPEND PROPERTY CMAKE_CONFIGURE_DEPENDS "${client_source_path}")
    file(READ "${client_source_path}" scene_protocol)
    scene_replace_once([=[#include "client/ClientMain.h"]=] [=[#include "client/ClientMain.h"
#include "observed-frames.h" // 검사 사본의 현재 프레임 읽기 관측이다.]=])
    scene_replace_once([=[        *time_ = clock_->Capture(ClientMilliseconds());]=] [=[        *time_ = clock_->Capture(ClientMilliseconds());
        RecordObservedClientFrame(*this,0); // 실제 Capture 뒤/게임 갱신 전 상태만 읽는다.]=])
    scene_replace_once([=[        if (afterFrame) afterFrame(*this);]=] [=[        RecordObservedClientFrame(*this,1); // 실제 게임/표시 뒤/MCP 입력 처리 전 상태만 읽는다.
        if (afterFrame) afterFrame(*this);]=])
    scene_replace_once([=[        if (beforeInput) {]=] [=[        if (beforeInput) {
            RecordObservedClientFrame(*this,2); // MissionFrame 뒤/MCP 요청을 읽기 직전이다.]=])
    file(WRITE "${CMAKE_CURRENT_BINARY_DIR}/ClientMainScene.cpp" "${scene_protocol}")
    target_include_directories(lan_scene_oracle PRIVATE "${CMAKE_CURRENT_LIST_DIR}")
    target_sources(lan_scene_oracle PRIVATE "${CMAKE_CURRENT_BINARY_DIR}/ClientMainScene.cpp" observed-frames.cpp)
endif()
add_custom_command(TARGET lan_scene_oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_CPP_BUILD}/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:lan_scene_oracle>/NetstormSmacker.dll")
