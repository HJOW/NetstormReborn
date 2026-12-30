// 파일 전체를0패딩하지 않고 기존 BaseFile의 실제 부분 읽기를 같은 원문 reader에 공급한다.
#include "client/SavedStateFileRead.h"
#include "client/ClientMain.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientCoreDataGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientFortGlobals.h"
#include "client/ClientStaticStrings.h"
#include "client/SavedStateFiles.h"
#include "client/CurrentAllocationBytes.h"
#include "client/FortSelection.h"
#include "o/RawSavedStateRead.h"
#include "o/RawPlayerCoreRecords.h"
#include "o/RawGameAuxState.h"
#include "o/BaseFile.h"
#include "o/RawBaseFileReadPolicy.h" // 실제 open 없이 원문 장치 이름 고리 효과만 재현한다.
#include "platform/Utf8Path.h"
#include <array>
#include <algorithm>
#include <bit>
#include <cstdio>
#include <iostream>
#include <stdexcept>
#include <utility>
#ifdef _WIN32
#ifndef NOMINMAX
#define NOMINMAX //Win32 매크로와 표준 타입/알고리즘의 충돌을 막는다.
#endif
#include <windows.h>
#endif

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ReadClientSavedState, ReadClientSavedStateImage 함수가 있다.
namespace netstorm::client {
namespace { // 동기 읽기의 실제 FILE만 소유하며 원문24BYTE ABI는 호스트 토큰과 구별한다.
// 저장 상태 파일을 읽는 동안의 FILE 상태와 입출력 장치를 담는 구조체이다.
struct SavedStateReaderFile {
    o::RawBaseFileState state{};o::RawBaseFileIOHooks io; // 같은 실제 File의 현재 포인터/읽기/반납 장치다.
    SavedStateReaderFile() { // 원문 ANSI 파일 열기만 Windows10/11 Unicode CRT로 바꾼다.
        o::ConstructBaseFile(state);io.open=[](auto name,auto mode) {
            const auto path=platform::PathFromUtf8(name);
#ifdef _WIN32
            const std::wstring wide(mode.begin(),mode.end());return reinterpret_cast<std::uintptr_t>(::_wfopen(path.c_str(),wide.c_str()));
#else
            const std::string text(mode);return reinterpret_cast<std::uintptr_t>(std::fopen(path.c_str(),text.c_str()));
#endif
        };
        io.read=[](auto file,auto bytes,auto size,auto count) { static_cast<void>(std::fread(bytes.data(),size,count,reinterpret_cast<FILE*>(file))); }; // 부분 읽기 뒤 나머지 입력 BYTE는 그대로 둔다.
        io.close=[](auto file) { static_cast<void>(std::fclose(reinterpret_cast<FILE*>(file))); }; // 원문의 미사용 fclose 반환을 새 실패로 해석하지 않는다.
    }
    ~SavedStateReaderFile() { o::DestructBaseFile(state,io); } // 미완성 Open/예외의 잔여 파일도 실제 한 번 반납한다.
};
// 안내 조회는 같은 원문 reader의 출력만 독립 보관하여 현재 Fort와 재접속 자료를 바꾸지 않는다.
std::int32_t InspectSavedStateWithHooks(std::span<std::uint8_t> scratch,o::SavedStateReadHooks hooks) {
    std::array<std::uint8_t,9*180> players{}; // 원문 고정8행과 Player0을 받아들일 조회 전용 물리다.
    std::array<std::uint8_t,256> previous{}; // 조회 중 버려지는 이전 이름이며 실제 Client 이름은 빌리지 않는다.
    std::uint32_t owner=0xffffffffU,subscriber{};std::array<std::uint32_t,3> tail{}; // 원문 reader의 복구 번호와 세 꼬리 출력이다.
    hooks.pending=[](auto) {};hooks.metadata=[](auto,auto,auto) {};hooks.initializeCore=o::InitializePlayerCore; // 안내는 이름 선택/장기 메타데이터 쓰기를 예약하지 않는다.
    o::SavedStateReadGlobals globals;
    globals.owner=[&]()->std::uint32_t& { return owner; };globals.subscriber=[&]()->std::uint32_t& { return subscriber; };globals.previousHandle=[&] { return std::span(previous); };
    globals.players=[&] { return std::span(players); };globals.tail={[&]()->std::uint32_t& { return tail[0]; },[&]()->std::uint32_t& { return tail[1]; },[&]()->std::uint32_t& { return tail[2]; }};
    return o::ReadSavedState(scratch,globals,hooks);
}
// 실제 재접속과 안내 조회가 같은 디스크/이미지 reader 본문을 사용하되 출력 소유자를 구별한다.
std::int32_t ReadClientSavedStateWithHooks(Client& client,std::span<std::uint8_t> scratch,o::SavedStateReadHooks hooks,SavedStateReadPurpose purpose) {
    if (purpose==SavedStateReadPurpose::Inspect) return InspectSavedStateWithHooks(scratch,std::move(hooks));
    hooks.pending=[&client](auto name) { const std::string source(name);SetPendingFortName(client.FortGlobals()->PendingBytes(),{reinterpret_cast<const std::uint8_t*>(source.c_str()),source.size()+1},[] { std::clog<<"저장상태 pending 이름 점 진단\n"; }); };
    hooks.initializeCore=o::InitializePlayerCore;hooks.metadata=[&client](auto owner,auto subscriber,auto core) { client.CoreDataGlobals()->StoreMetadata(owner,subscriber,core); };
    auto& local=*client.LocalStateGlobals();o::SavedStateReadGlobals globals;
    globals.owner=[&local]()->std::uint32_t& { return local.RestoreOwner(); };globals.subscriber=[&local]()->std::uint32_t& { return local.RestoreSubscriber(); };globals.previousHandle=[&local] { return local.PreviousHandle(); };
    globals.players=[&client] { return client.PlayerRecords()->Records(); };globals.tail={[&client]()->std::uint32_t& { return client.GameplayGlobals()->GameAux()->SpellCount(); },[&local]()->std::uint32_t& { return local.SourceType(); },[&local]()->std::uint32_t& { return local.GameTicks(); }};
    return o::ReadSavedState(scratch,globals,hooks);
}
// 전체 길이 관문을 통과한 이미지의 비정렬 Native DWORD만 읽는다.
std::uint32_t SavedStateImageNumber(std::span<const std::uint8_t> image,std::size_t offset) {
    std::uint32_t value{}; // Native little endian 네 BYTE를 합성할 출력이다.
    for(std::size_t index=0;index<4;++index) value|=std::uint32_t(image[offset+index])<<(index*8); // 인접 필드는 읽지 않는다.
    return value;
}
// Store가 확인한 사본도 독립 공개 reader 경계에서 전체 구조를 먼저 검사한다.
void ValidateSavedStateImage(std::span<const std::uint8_t> image) {
    if(image.size()!=976) throw std::invalid_argument("저장상태 이미지는 정확976BYTE여야 합니다");
    const auto owner=SavedStateImageNumber(image,260); // 원문 restoreOwner의 고정 위치다.
    if(SavedStateImageNumber(image,0)!=0xa004eU || owner<1 || owner>8 || std::find(image.begin()+4,image.begin()+260,std::uint8_t{})==image.begin()+260) throw std::invalid_argument("저장상태 이미지의 버전/owner/Fort 이름 오류");
    for(std::uint32_t row=1;row<=8;++row) { // Native writer가 순서대로 기록한 고정8행만 허용한다.
        if(SavedStateImageNumber(image,272+(row-1)*86)!=row) throw std::invalid_argument("저장상태 이미지의 Player 순서 오류");
    }
}
}
// 부재 관문 전에는 scratch/Player를 읽거나 초기화하지 않으며 존재할 때만 실제 하위를 요구한다.
std::int32_t ReadClientSavedState(Client& client,SavedStateReadPurpose purpose) {
    const auto path=platform::PathToUtf8(SavedStateFilePath(client.GameDirectory(),client.StaticStrings()->FileNames(),client.UserSavedStateFile()));std::array<std::uint8_t,o::kSavedStateReadScratchBytes> scratch;SavedStateReaderFile file;o::SavedStateReadHooks hooks;
    hooks.path=[&path] { return std::span<const std::uint8_t>(reinterpret_cast<const std::uint8_t*>(path.c_str()),path.size()+1); };
    hooks.exists=[&scratch](auto name) {
        const auto actual=platform::PathFromUtf8(name);
#ifdef _WIN32
        const bool exists=::GetFileAttributesW(actual.c_str())!=INVALID_FILE_ATTRIBUTES; // 원문은 디렉터리도 비영이며 이후 실제 open이 실패할 수 있다.
#else
        std::error_code error;const bool exists=std::filesystem::exists(actual,error);
#endif
        if (exists) CurrentAllocationBytes(scratch);return exists ? 1:0; // 짧은 읽기에 남는 입력을 명시 현재 CRT BYTE로 공급하며 원본32비트 stack 배치 일치는 주장하지 않는다.
    };
    hooks.open=[&client,&file](auto name,auto,auto mode,auto create) { client.Files().Open(file.state,name,mode,create,file.io);return 1U; }; //1은 이 지역 File 대여 식별자이며 실제 FILE 포인터를DWORD로 절삭한 값이 아니다.
    hooks.read=[&file](auto token,auto bytes,auto offset) { if (token!=1 || !file.state.file) throw std::logic_error("저장상태 reader의 실제 File 대여 없음");o::ReadBaseFile(file.state,bytes,std::bit_cast<std::int32_t>(offset),file.io);return 0U; }; // 원문 부모는 반환 길이를 검사하지 않는다.
    hooks.close=[&file](auto token,auto) { if (token!=1) throw std::logic_error("저장상태 reader File 반납 식별자 오류");o::DestructBaseFile(file.state,file.io); };
    return ReadClientSavedStateWithHooks(client,scratch,std::move(hooks),purpose);
}
// 검증된976BYTE를 고정하고 같은 Native reader의 read 요청마다 원문 순서대로 공급한다.
std::int32_t ReadClientSavedStateImage(Client& client,std::span<const std::uint8_t> image,SavedStateReadPurpose purpose) {
    ValidateSavedStateImage(image);std::array<std::uint8_t,976> stable;std::copy(image.begin(),image.end(),stable.begin()); // 출력과 입력이 겹쳐도 호출 중 검증된 본문을 변경하지 않는다.
    const auto path=platform::PathToUtf8(SavedStateFilePath(client.GameDirectory(),client.StaticStrings()->FileNames(),client.UserSavedStateFile())); // 유효 입력만 Legacy와 같은 위치에서004b5470의 경로 고리를 작성한다.
    std::array<std::uint8_t,o::kSavedStateReadScratchBytes> scratch{};std::size_t position{};o::SavedStateReadHooks hooks; // 전체 입력을 공급하므로 Legacy의 미작성 stack 입력은 필요하지 않다.
    hooks.path=[&path] { return std::span<const std::uint8_t>(reinterpret_cast<const std::uint8_t*>(path.c_str()),path.size()+1); }; // 원문 reader에 같은 NUL 포함 경로를 공급하되 파일을 다시 조회하지 않는다.
    hooks.exists=[](auto) { return 1; }; // 검증된 사본의 존재 관문에는 OS/VFS 조회가 필요하지 않다.
    hooks.open=[&client](auto name,auto,auto,auto) { static_cast<void>(o::ReadBaseFileDevice(name,client.StaticStrings()->FileNames()));return 1U; }; // Legacy open의459900 고리만 같은 위치에서 소비하며 CRT/파일 검색은 실행하지 않는다.
    hooks.read=[&stable,&position](auto token,auto target,auto offset) {
        if(token!=1 || offset!=0xffffffffU || position>stable.size() || target.size()>stable.size()-position) throw std::logic_error("저장상태 이미지의 Native read 범위 위반");
        std::copy_n(stable.begin()+position,target.size(),target.begin());position+=target.size();return 0U;
    }; // 같은 Native 필드 폭을 차례로 공급하며 원문 reader의 미사용 반환값을 보존한다.
    hooks.close=[](auto,auto) {}; // 지역 배열의 동기 대여에는 파일 반납 효과가 없다.
    return ReadClientSavedStateWithHooks(client,scratch,std::move(hooks),purpose);
}
}
