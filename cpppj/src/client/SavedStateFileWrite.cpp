// 원본 File 쓰기를 같은 BaseFile 본체/Unicode CRT와 사용자 홈의 저장 파일에 연결한다.
#include "client/SavedStateFileWrite.h"
#include "client/ClientMain.h"
#include "client/ClientFortGlobals.h"
#include "client/ClientStaticStrings.h"
#include "client/SavedStateFiles.h"
#include "platform/Utf8Path.h"
#include "o/BaseFile.h"
#include <cerrno>
#include <cstdio>
#include <cstdlib>
#include <iostream>
#include <limits>
#include <memory>
#include <stdexcept>
#include <utility>
#ifdef _WIN32
#ifndef NOMINMAX
#define NOMINMAX // Win32 매크로가 표준 수치 한도/비교를 덮지 않게 한다.
#endif
#include <windows.h>
#endif

namespace netstorm::client { // 원문 파일 본문과 별도 확장 관찰을 분리한다.
namespace { // 한 Session의 동기 File 대여만 소유한다.
// 이 파일의 CRT 열기 직전 guard만 만들 수 있는 취소다. 일반 Native 예외와 혼동하지 않는다.
struct SavedStateGuardCancelled final:std::exception {
    const char* what()const noexcept override{return "Saved-state pre-open guard cancelled the write";} // 외부 직접 호출자도 std::exception으로 진단할 수 있다.
};
// 관찰자의 파일 작업/예외가 원문 CRT/Win32 오류 상태를 덮지 않게 한다.
struct SavedStateErrorScope {
    int error = errno; // 진입 시점의 실제 CRT errno다.
#ifdef _WIN32
    DWORD lastError = ::GetLastError(); // 진입 시점의 실제 Win32 오류다.
    unsigned long dosError = 0; // 진입 시점의 CRT DOS 오류다.
#endif
    // 현재 errno와 DOS 오류 값을 저장한다.
    SavedStateErrorScope() noexcept {
#ifdef _WIN32
        static_cast<void>(::_get_doserrno(&dosError));
#endif
    } // 조회한 오류 상태를 범위 끝까지 보존한다.
    // 저장해 둔 errno와 DOS 오류 값을 되돌린다.
    ~SavedStateErrorScope() {
#ifdef _WIN32
        static_cast<void>(::_set_doserrno(dosError));
#endif
        errno = error;
#ifdef _WIN32
        ::SetLastError(lastError);
#endif
    } // Native 호출이 남긴 원래 오류를 복원한다.
};
// 선택 관찰 장치의 예외를 원문 body의 성공/예외와 분리한다.
template<class Callback> void IgnoreObservationFailure(const Callback& callback) noexcept {
    const SavedStateErrorScope preserve;
    try { callback(); } catch (...) {} // 관찰 실패는 장치의 보고에서만 판정하고 Native 예외로 올리지 않는다.
}
// 실제 FILE과 관찰 사본은 같은 서비스 수명이며 외부 observer가 FILE을 소유하지 않는다.
struct SavedStateWriterFile {
    o::RawBaseFileState state{};o::RawBaseFileIOHooks io; // 현재 실제 FILE/키와 기존41a910/41b410의 장치다.
    SavedStateWriteObserver observer; // 시작/끝의 동기 값 관찰이며 임의 Native 장치를 전달하지 않는다.
    SavedStateWriteGuard guard; // 반납한 lease/게시 실패의 명시 차단이며 빈 정책은 기존 열기를 유지한다.
    SavedStateWriteIoHooks devices; // 빈 인자에는 실제 CRT를 넣고 검사에서만 명시 대체한다.
    SavedStateWriteObservation report; // 현재 시도의 누적 결과이며 성공 때만 image가 실제 전체 파일과 같다.
    std::filesystem::path userPath; // 경로 고리를 앞당기지 않고 시작에 알 수 있는 명시 사용자 경로다.
    std::uint64_t nextAttempt = 0; // 같은 장치의 시도 진단 번호이며 전역 세대는 observer가 발급한다.
    std::size_t attemptDepth = 0; // observer 재진입도 원문 파일 효과는 허용하되 같은 관찰 결과를 초기화/성공 재사용하지 않는다.
    bool observing = false; // factory에 관찰자가 없으면 사본/추가 CRT 조회도 수행하지 않는다.
    // 관찰자, 입출력 장치, 저장 경로, 감시 장치를 받아 저장 파일 작성기를 만든다.
    SavedStateWriterFile(SavedStateWriteObserver selected, SavedStateWriteIoHooks supplied, std::filesystem::path path,SavedStateWriteGuard gate)
        : observer(std::move(selected)), guard(std::move(gate)), devices(std::move(supplied)), userPath(std::move(path)) {
        // 빈 장치에만 실제 CRT를 채워 기존 호출자의 파일 동작을 보존한다.
        if (!devices.open) devices.open=[](const auto& name,auto mode) {
#ifdef _WIN32
            const std::wstring wide(mode.begin(),mode.end());return ::_wfopen(name.c_str(),wide.c_str());
#else
            const std::string narrow(mode);return std::fopen(name.c_str(),narrow.c_str());
#endif
        };
        if (!devices.write) devices.write=[](auto file,auto bytes,auto size,auto count) { return std::fwrite(bytes.data(),size,count,file); };
        if (!devices.error) devices.error=[](auto file) { return std::ferror(file); };
        if (!devices.close) devices.close=[](auto file) { return std::fclose(file); };
        o::ConstructBaseFile(state);
        io.open=[this](auto name,auto mode) {
            const auto path=platform::PathFromUtf8(name);SetPath(path);
            bool allowed=true; // guard가 없으면 기존 CRT 호출을 그대로 실행한다.
            if(guard){const SavedStateErrorScope preserve;allowed=guard(path);} // 정책의 파일/진단 효과는 Native TLS 오류 상태를 덮지 않는다.
            if(!allowed)throw SavedStateGuardCancelled{}; // 실제 FILE 생성/절삭 전에만 이 전용 취소가 발생한다.
            const auto file=devices.open(path,mode);
            if (observing && file) report.opened=true;
            return reinterpret_cast<std::uintptr_t>(file);
        }; // 원문 open 위치에서만 최종 실제 디스크 경로를 확정한다.
        io.write=[this](auto file,auto bytes,auto size,auto count) {
            RecordRequest(bytes,size,count);
            const auto written=devices.write(reinterpret_cast<FILE*>(file),bytes,size,count); // 원문과 같이 재시도하지 않는다.
            if (observing) { report.allWritesComplete=report.allWritesComplete && written==count;RecordError(reinterpret_cast<FILE*>(file)); }
        }; // 반환을 기록해도 원문 write의 반환/분기는 추가하지 않는다.
        io.close=[this](auto file) {
            RecordError(reinterpret_cast<FILE*>(file));
            const auto result=devices.close(reinterpret_cast<FILE*>(file));
            if (observing) { report.closed=true;report.closeResult=result; }
        }; // 오류 EOF도 원문처럼 정상 복귀하고 실제 File은 기존 본체가 반납한다.
    }
    ~SavedStateWriterFile() { o::DestructBaseFile(state,io); } // 미완성 열기/Session 반납의 잔여 FILE도 한 번 반납한다.
    // 관찰 사본의 경로 할당 실패는 원문 파일 작업을 중단시키지 않는다.
    void SetPath(const std::filesystem::path& path) noexcept {
        if (!observing) return;const SavedStateErrorScope preserve;
        try { report.path=path; } catch (...) { report.captureHealthy=false; }
    }
    // 실제 fwrite에 넘길 바이트만 순서대로 복제한다. 실패 뒤 부분 디스크 내용이라고 주장하지 않는다.
    void RecordRequest(std::span<const std::uint8_t> bytes,std::uint32_t size,std::uint32_t count) noexcept {
        if (!observing) return;const SavedStateErrorScope preserve;++report.writeCalls;
        const auto total=static_cast<std::uint64_t>(size)*count;
        if (total>bytes.size() || total>std::numeric_limits<std::size_t>::max()-report.requestedBytes) { report.captureHealthy=false;return; }
        report.requestedBytes+=static_cast<std::size_t>(total);
        try { report.image.insert(report.image.end(),bytes.begin(),bytes.begin()+static_cast<std::size_t>(total)); }
        catch (...) { report.captureHealthy=false; }
    }
    // FILE이 닫히기 전에만 오류를 조회하며 관찰 장치의 예외는 실패 상태로 흡수한다.
    void RecordError(FILE* file) noexcept {
        if (!observing) return;const SavedStateErrorScope preserve;++report.errorChecks;
        try { report.streamError=devices.error(file)!=0 || report.streamError; }
        catch (...) { report.captureHealthy=false; }
    }
    // callback은 현재 값만 빌린다. 시작 실패도 최종 성공 조건에서 제외한다.
    void Notify() noexcept {
        const SavedStateErrorScope preserve;
        try { observer(report); } catch (...) { report.observerHealthy=false;report.success=false; }
    }
    // 실제 원문 관문보다 앞에서 세대 무효화를 통지하되 파일/이름 고리를 열지 않는다.
    void Begin() noexcept {
        if (attemptDepth) { ++attemptDepth;report.captureHealthy=false;report.observerHealthy=false;report.success=false;return; } // 중첩 본문의 I/O는 같은 실패 관찰에 누적하고 새 성공 사건을 만들지 않는다.
        attemptDepth=1;
        report=SavedStateWriteObservation{};report.attempt=++nextAttempt;observing=true;SetPath(userPath);Notify();
    }
    // 원문 정상 꼬리와 부분 예외를 구별하고 전체976BYTE/모든 실제 CRT 성공만 게시한다.
    void End(bool normalReturn) noexcept {
        if (attemptDepth>1) { --attemptDepth;report.captureHealthy=false;report.observerHealthy=false;report.success=false;return; } // 내부 종료가 외부의 관측을 끄거나 내부 image로 외부 성공을 게시하지 못하게 한다.
        if (!attemptDepth) return;
        report.finished=true;report.normalReturn=normalReturn;
        report.success=normalReturn && report.opened && report.closed && report.allWritesComplete && !report.streamError
            && report.closeResult==0 && report.requestedBytes==976 && report.image.size()==976 && report.captureHealthy && report.observerHealthy;
        Notify();attemptDepth=0;observing=false;
    }
};
}
// Session과 검사가 같은 선택 관찰 경계를 통과한다. body 자체의 예외는 그대로 전파한다.
void ObserveSavedStateWrite(const o::SavedStateWriteHooks& hooks,const std::function<void()>& body) {
    if (hooks.observationBegin) IgnoreObservationFailure(hooks.observationBegin);
    try { body(); }
    catch (const SavedStateGuardCancelled&) {
        if (hooks.observationEnd) IgnoreObservationFailure([&] { hooks.observationEnd(false); });
        return; // 이전 Native 파일과 열기 뒤 복원 전역을 보존하며 성공으로 관측하지 않는다.
    }
    catch (...) {
        if (hooks.observationEnd) IgnoreObservationFailure([&] { hooks.observationEnd(false); });
        throw;
    }
    if (hooks.observationEnd) IgnoreObservationFailure([&] { hooks.observationEnd(true); });
}
// 경로 고리와 VFS 정책은 실제 open 위치에서 수행하고 이름/FILE을 미리 캐시하지 않는다.
o::SavedStateWriteHooks MakeSavedStateFileWriteHooks(Client& client,SavedStateWriteObserver observer,SavedStateWriteIoHooks io,SavedStateWriteGuard guard) {
    const bool observed=static_cast<bool>(observer);
    const auto path=observed ? client.UserSavedStateFile():std::filesystem::path{}; // 사용자 경로가 없으면 원래 open까지 경로 고리를 소비하지 않는다.
    const auto file=std::make_shared<SavedStateWriterFile>(std::move(observer),std::move(io),path,std::move(guard));o::SavedStateWriteHooks hooks;
    if (observed) { hooks.observationBegin=[file] { file->Begin(); };hooks.observationEnd=[file](bool normal) { file->End(normal); }; }
    hooks.currentFort=[&client] { return std::span<const std::uint8_t>(client.FortGlobals()->CurrentBytes()); };
    hooks.open=[&client,file](auto mode,auto create) {
        if (file->state.file) throw std::logic_error("저장상태 FILE 중복 열기");const auto path=SavedStateFilePath(client.GameDirectory(),client.StaticStrings()->FileNames(),client.UserSavedStateFile());
        client.Files().Open(file->state,platform::PathToUtf8(path),mode,create,file->io);
    };
    hooks.write=[file](auto bytes,auto offset) { o::WriteBaseFile(file->state,bytes,offset,file->io); };hooks.close=[file] { o::DestructBaseFile(file->state,file->io); };
    hooks.wallSeconds=[&client] { return client.WallSeconds(); };hooks.assertion=[](auto expression,auto line) { std::clog<<"저장상태 State.cpp 진단 "<<line<<": "<<expression<<'\n'; };return hooks;
}
}
