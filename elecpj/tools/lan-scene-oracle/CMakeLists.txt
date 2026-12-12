# 제품의 기존 Session 덤프를 읽기 전용 MCP 도구로 노출한 검사 실행본만 만든다.
cmake_minimum_required(VERSION 3.25)
project(NetstormLanSceneOracle LANGUAGES CXX RC)
get_filename_component(NETSTORM_REPO "${CMAKE_CURRENT_LIST_DIR}/../../.." ABSOLUTE)
set(NETSTORM_CPP_BUILD "${NETSTORM_REPO}/cpppj/build" CACHE PATH "기존 cpppj Release 빌드")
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
add_custom_command(TARGET lan_scene_oracle POST_BUILD COMMAND "${CMAKE_COMMAND}" -E copy_if_different "${NETSTORM_CPP_BUILD}/bin/Release/NetstormSmacker.dll" "$<TARGET_FILE_DIR:lan_scene_oracle>/NetstormSmacker.dll")
