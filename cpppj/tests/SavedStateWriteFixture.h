// 실제 Client/VFS/Native976B 파일 검사의 공통 fixture이며 게임 창을 시작하지 않는다.
#pragma once
// 실제 Client/VFS/CRT와 원문976BYTE writer를 통과해 선택 관찰의 성공/실패 경계를 검사한다.
#ifndef NOMINMAX
#define NOMINMAX // Win32 선언이 표준 비교/한도 이름을 덮지 않게 한다.
#endif
#include "TestSupport.h"
#include "client/SavedStateFileWrite.h"
#include "client/ClientMain.h"
#include "client/ClientFortGlobals.h"
#include "client/ClientStaticStrings.h"
#include "platform/UserDataRoot.h"
#include <array>
#include <atomic>
#include <cerrno>
#include <chrono>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <iterator>
#include <memory>
#include <stdexcept>
#include <string>
#include <vector>
#include <windows.h>

namespace { // 이 검사에서 새로 만든 경로만 쓰며 실제 게임 창/기존 자료를 열지 않는다.
using namespace netstorm; // 실제 Client/원문 writer를 같은 검사에서 연결한다.
std::atomic<std::uint64_t> nextObservationWork{}; // 같은 시각의 검사도 독립 디렉터리를 사용한다.
// 기존 검사 폴더를 재사용하거나 삭제하지 않는 한글 사용자 루트다.
std::filesystem::path ObservationWork() {
    const auto stamp=std::chrono::steady_clock::now().time_since_epoch().count();
    return std::filesystem::path(__FILE__).parent_path().parent_path()/"build/test-data"/("saved-state-observation-"+std::to_string(stamp)+'-'+std::to_string(++nextObservationWork))/L"한글 사용자";
}
// 원문 little endian 정수 필드만 정해진 Player 물리에 쓴다.
void ObservationPut(std::span<std::uint8_t> bytes,std::size_t offset,std::uint32_t value) {
    for (unsigned index=0;index<4;++index) bytes[offset+index]=static_cast<std::uint8_t>(value>>(index*8U)); // 같은4BYTE 외의 입력을 바꾸지 않는다.
}
// 실제 파일 결과를 그대로 읽고 성공 판정을 위한 길이/내용을 합성하지 않는다.
std::vector<std::uint8_t> ObservationImage(const std::filesystem::path& path) {
    std::ifstream file(path,std::ios::binary);CHECK(file.good());
    return {std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};
}
// 원문 부분 쓰기 예외와 관찰 예외가 서로 대체되지 않는지 구별한다.
struct ObservationNativeStop {};
// 관찰자가 일으킨 실패이며 Native 파일 경로에는 전파되면 안 된다.
struct ObservationObserverStop {};
// 창 없이 실제 Client와 현재 원문 globals/FILE 장치를 연결한다.
struct ObservationFixture {
    platform::UserDataRoot user{ObservationWork()}; // 이 검사만 소유한 명시 사용자 경로다.
    std::unique_ptr<client::Client> instance; // 반환 hooks보다 오래 살아 있는 실제 VFS/경로 소유자다.
    std::array<std::uint8_t,9*180> players{}; // writer가 매 레코드에서 다시 읽는 실제9행 물리다.
    std::array<std::uint8_t,64> handle{}; // 현재 사용자 이름과 NUL이다.
    std::array<std::uint8_t,64> previous{}; // 원문 저장 과정의 현재 출력 이름이다.
    std::uint32_t restoreOwner=0,restoreSubscriber=0; // 원문 부분 전역 갱신을 검사할 출력이다.
    bool missionPost=false,known=true; // 파일 전에 반환하는 원문 두 관문이다.
    double loginEnd=0; // 마지막 저장 DWORD의 현재 로그인 상태다.
    // 설치 옵션의 Client를 만들고 저장에 쓰일 이름과 플레이어별 입력을 채운다.
    ObservationFixture() {
        std::filesystem::create_directories(user.Saves());client::ClientOptions options;options.gameDirectory=user.Root()/"install";options.noAudio=true;options.userData=user;instance=std::make_unique<client::Client>(std::move(options));
        const std::string fort="ObservationFort",name="Observer";
        std::memcpy(instance->FortGlobals()->CurrentBytes().data(),fort.c_str(),fort.size()+1);std::memcpy(handle.data(),name.c_str(),name.size()+1);
        for (std::uint32_t owner=1;owner<=8;++owner) { // 원문이 조회할8행을 서로 다른 입력으로 채운다.
            auto row=std::span(players).subspan(owner*180,180);const auto playerName="Player"+std::to_string(owner);const std::string address="tcp,127.0.0.1:16899,cn";
            ObservationPut(row,0x2c,0x610000U+owner);std::memcpy(row.data()+12,playerName.c_str(),playerName.size()+1);std::memcpy(row.data()+0x30,address.c_str(),address.size()+1);
            ObservationPut(row,0x50,owner<=2 ? (owner==1 ? 9U:1U):0U);ObservationPut(row,0x58,owner*17U);
            for (std::size_t index=0;index<10;++index) row[0x6c+index]=static_cast<std::uint8_t>(owner+index); // Core10BYTE도 전부 다른 실제 입력이다.
        }
    } // Client 생성만 하고 Run/GUI/게임 루프는 시작하지 않는다.
    // 현재 값 getter와 실제 출력 참조를 원문 body에 직접 제공한다.
    o::SavedStateWriteGlobals Globals() {
        return {[this] { return missionPost; },[this] { return known; },[] { return false; },[] { return 2U; },[] { return 0xabcdef01U; },
            [this] { return std::span<const std::uint8_t>(handle); },[this] { return std::span<const std::uint8_t>(players); },restoreOwner,restoreSubscriber,previous,
            {[] { return 0x11223344U; },[] { return 7U; },[] { return 99U; }},loginEnd};
    }
    // 실제 파일 factory에 SP/시각의 명시 고정 입력만 추가한다.
    o::SavedStateWriteHooks Hooks(client::SavedStateWriteObserver observer={},client::SavedStateWriteIoHooks io={},client::SavedStateWriteGuard guard={}) {
        auto hooks=client::MakeSavedStateFileWriteHooks(*instance,std::move(observer),std::move(io),std::move(guard));hooks.diagnose=[] {};hooks.wallSeconds=[] { return 123456.0; };hooks.localSp=[] { return 1234.75F; };return hooks;
    }
    // 실제 Session과 같은 helper 안에서 원문 writer를 호출한다.
    void Run(const o::SavedStateWriteHooks& hooks) { client::ObserveSavedStateWrite(hooks,[&] { o::WriteSavedState(Globals(),hooks); }); }
};
}

