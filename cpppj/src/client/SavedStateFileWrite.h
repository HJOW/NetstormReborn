// 현재 Client의 사용자 저장 경로와 기존 VFS/FILE을 일반 저장상태 writer에 빌린다.
#pragma once
#include "o/RawSavedStateWrite.h"
#include <cstdio>
#include <filesystem>
#include <vector>
namespace netstorm::client { // 생성만으로 파일을 열거나 설치 폴더를 변경하지 않는다.
class Client; // 실제 Client는 반환 장치/Session보다 오래 살아야 한다.
// 원문 파일의 별도 관찰 결과다. 실패 때 image는 요청한 접두이며 성공 때만 실제976BYTE 파일과 같다.
struct SavedStateWriteObservation {
    std::uint64_t attempt = 0; // 같은 파일 장치 안의 시도 번호이며 외부 캡슐 저장소의 전역 세대를 대신하지 않는다.
    std::filesystem::path path; // 사용자 파일은 시작부터 알 수 있고 레거시 경로는 원래 open 위치에서만 확정한다.
    bool finished = false; // false는 세대 무효화를 위한 시작 사건, true는 정상/예외 종료 사건이다.
    bool opened = false; // 실제 CRT open이 유효한 FILE을 반환했는지 나타낸다.
    bool closed = false; // 실제 CRT close가 반환했는지 나타내며 반환0 여부는 별도다.
    bool normalReturn = false; // 원문 WriteSavedState가 예외 없이 반환했는지 나타낸다. 조기 반환도 true다.
    bool allWritesComplete = true; // 모든 실제 fwrite가 요청 element 개수 전체를 반환했는지 누적한다.
    bool streamError = false; // 매 fwrite 직후와 fclose 직전의 실제 ferror 비영을 누적한다.
    bool captureHealthy = true; // 관찰 사본/보조 오류 조회 실패를 원문 예외로 올리지 않고 실패 판정한다.
    bool observerHealthy = true; // 특히 시작 관찰 실패 뒤에는 완료 성공을 게시하지 않는다.
    int closeResult = EOF; // 마지막 실제 fclose 반환이며 열지 않은 시도는 EOF를 유지한다.
    std::size_t requestedBytes = 0; // 실제 CRT write에 요청한 총 바이트 수다.
    std::size_t writeCalls = 0; // 실제 CRT write 호출 수다. 정상 원문976BYTE는65회다.
    std::size_t errorChecks = 0; // 실제 FILE이 살아 있는 동안 수행한 ferror 관찰 횟수다.
    std::vector<std::uint8_t> image; // 실제 CRT에 전달한 바이트의 순서 사본이며 원문 입력을 바꾸지 않는다.
    bool success = false; // 정상본문/열기/완전쓰기/무오류/닫기0/976BYTE/관찰건강을 모두 만족해야 true다.
};
// 동기 관찰자가 보존하려면 값 사본을 만들어야 한다. 호출 예외는 Native 저장/예외에 전파하지 않는다.
using SavedStateWriteObserver = std::function<void(const SavedStateWriteObservation&)>;
// 실제 CRT open/truncate 바로 전에만 호출한다. false는 본문을 취소하며 관측 예외와 별개의 명시 정책이다.
using SavedStateWriteGuard = std::function<bool(const std::filesystem::path&)>;
// 집중 검사에서만 명시 주입하는 CRT 경계다. 빈 장치는 같은 실제 CRT 기본값을 사용한다.
struct SavedStateWriteIoHooks {
    std::function<FILE*(const std::filesystem::path&, std::string_view)> open; // Unicode CRT 파일 열기의 실제 경로/모드다.
    std::function<std::size_t(FILE*, std::span<const std::uint8_t>, std::uint32_t, std::uint32_t)> write; // fwrite의 실제 element 반환값을 제공한다.
    std::function<int(FILE*)> error; // 살아 있는 FILE의 실제 ferror이며 파일 위치를 바꾸지 않는다.
    std::function<int(FILE*)> close; // fclose를 한 번 수행하고 실제 반환값을 제공한다.
};
// 실제 Session과 집중 검사가 같은 경계를 쓴다. 전용 guard 취소만 반납하고 다른 body 예외는 보존한다.
void ObserveSavedStateWrite(const o::SavedStateWriteHooks& hooks, const std::function<void()>& body);
// SP 진단/현재 잔액은 Session이 추가한다. 관찰자가 없으면 파일 사본/ferror 관찰도 생략한다.
o::SavedStateWriteHooks MakeSavedStateFileWriteHooks(Client& client, SavedStateWriteObserver observer = {}, SavedStateWriteIoHooks io = {}, SavedStateWriteGuard guard = {}); // guard 거절은 ObserveSavedStateWrite에서만 정상 취소로 소비한다.
}
