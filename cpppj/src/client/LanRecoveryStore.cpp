// pending 기록이 완료되기 전에는 Native를 열지 않고 같은 세대/976B만 완료 게시한다.
#define WIN32_LEAN_AND_MEAN // 복구 파일의 Win32 장치만 사용한다.
#define NOMINMAX // 표준 비교/수치 한도와 Win32 매크로의 충돌을 막는다.
#include <windows.h>
#include <bcrypt.h>
#include "client/LanRecoveryStore.h"
#include "platform/ErrorLog.h"
#include "platform/Utf8Path.h"
#include <algorithm>
#include <array>
#include <cerrno>
#include <cstdlib>
#include <mutex>
#include <stdexcept>

namespace netstorm::client { // 사용자 파일만 소유하며 Native FILE/World/게임 RNG는 소유하지 않는다.
namespace { // 같은 볼륨의 제한된 파일 거래와 사본 검증 장치다.
constexpr std::size_t kRecordMax=kLanRecoveryCapsuleMaxBytes+104; // 헤더72B/마지막SHA32B를 포함한다.
constexpr std::string_view kRecordMagic="NSLREC01"; // Native976B와 내부 NSLCAP01을 구별하는 기록 표식이다.
// 현재 OS 실패를 문자열 작업보다 먼저 보존한다.
[[noreturn]] void Fail(std::string text,DWORD error=::GetLastError()){throw std::runtime_error(std::move(text)+" (Win32 "+std::to_string(error)+")");}
// 동일 디렉터리의 명시 메타데이터 이름만 만든다.
std::filesystem::path Meta(const std::filesystem::path& native,const wchar_t* suffix){auto path=native;path+=suffix;return path;}
// 없음과 권한/장치 실패를 구별한다.
DWORD Attributes(const std::filesystem::path& path){const auto flags=::GetFileAttributesW(path.c_str());if(flags!=INVALID_FILE_ATTRIBUTES)return flags;const auto error=::GetLastError();if(error==ERROR_FILE_NOT_FOUND||error==ERROR_PATH_NOT_FOUND)return flags;Fail("복구 경로 조회 실패: "+platform::PathToUtf8(path),error);}
// 링크/디렉터리를 일반 파일로 읽거나 덮지 않는다.
bool FileExists(const std::filesystem::path& path){const auto flags=Attributes(path);if(flags==INVALID_FILE_ATTRIBUTES)return false;if(flags&(FILE_ATTRIBUTE_DIRECTORY|FILE_ATTRIBUTE_REPARSE_POINT))Fail("복구 일반 파일 종류 오류: "+platform::PathToUtf8(path),ERROR_ACCESS_DENIED);return true;}
// 단일 Win32 핸들은 예외에서도 한 번 반납한다.
struct Handle {
    HANDLE value=INVALID_HANDLE_VALUE; // 자기 디스크 핸들만 소유한다.
    explicit Handle(HANDLE input):value(input){} // 유효성 검사는 호출 위치의 OS 원인과 함께 한다.
    ~Handle(){if(value!=INVALID_HANDLE_VALUE)::CloseHandle(value);} // 실패 시 남은 잠금도 반납한다.
    Handle(const Handle&)=delete;Handle& operator=(const Handle&)=delete; // 이중 반납을 금지한다.
    void Close(){const auto selected=value;value=INVALID_HANDLE_VALUE;if(!::CloseHandle(selected))Fail("복구 파일 닫기 실패");} // 완료 쓰기는 실제 close 성공도 요구한다.
};
// 열린 실제 핸들에서도 링크/종류를 재검사한다.
void CheckHandle(HANDLE value,bool directory){FILE_ATTRIBUTE_TAG_INFO info{};if(!::GetFileInformationByHandleEx(value,FileAttributeTagInfo,&info,sizeof info)||(info.FileAttributes&FILE_ATTRIBUTE_REPARSE_POINT)||bool(info.FileAttributes&FILE_ATTRIBUTE_DIRECTORY)!=directory)Fail("복구 핸들 종류 오류",ERROR_ACCESS_DENIED);}
// 부모 이름/잠금 파일은 Native 본문 완료까지 유지한다.
struct DiskLock {
    Handle parent; // 같은 저장 디렉터리가 거래 도중 반납/교체되지 않게 고정한다.
    Handle lock; // 다른 새 게임 프로세스의 Native 쓰기도 함께 직렬화한다.
    // 저장 폴더를 고정하고 잠금 파일을 열어 다른 프로세스의 쓰기를 막는다.
    explicit DiskLock(const std::filesystem::path& native):parent(::CreateFileW(native.parent_path().c_str(),FILE_READ_ATTRIBUTES|FILE_LIST_DIRECTORY,FILE_SHARE_READ|FILE_SHARE_WRITE,nullptr,OPEN_EXISTING,FILE_FLAG_BACKUP_SEMANTICS|FILE_FLAG_OPEN_REPARSE_POINT,nullptr)),lock(INVALID_HANDLE_VALUE){
        if(parent.value==INVALID_HANDLE_VALUE)Fail("복구 부모 고정 실패");CheckHandle(parent.value,true);const auto name=Meta(native,L".lan.lock");FileExists(name);
        lock.value=::CreateFileW(name.c_str(),GENERIC_READ|GENERIC_WRITE|DELETE,0,nullptr,OPEN_ALWAYS,FILE_ATTRIBUTE_TEMPORARY|FILE_FLAG_DELETE_ON_CLOSE|FILE_FLAG_OPEN_REPARSE_POINT,nullptr);if(lock.value==INVALID_HANDLE_VALUE)Fail("다른 저장이 진행 중이거나 복구 잠금을 열 수 없습니다");CheckHandle(lock.value,false);
    } // lock은 parent보다 먼저 닫혀 경로 고정을 마지막까지 유지한다.
};
// 삭제 대상은 명시한 일반 파일 하나이며 부재는 정상이다.
void Remove(const std::filesystem::path& path){if(!FileExists(path))return;if(!::DeleteFileW(path.c_str()))Fail("복구 잔여 파일 삭제 실패: "+platform::PathToUtf8(path));}
// 파일 길이를 확인한 뒤 한정된 사본만 할당한다.
std::vector<std::uint8_t> ReadFileBytes(const std::filesystem::path& path,std::size_t limit){
    if(!FileExists(path))Fail("복구 파일 부재: "+platform::PathToUtf8(path),ERROR_FILE_NOT_FOUND);Handle file(::CreateFileW(path.c_str(),GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,FILE_FLAG_OPEN_REPARSE_POINT,nullptr));if(file.value==INVALID_HANDLE_VALUE)Fail("복구 파일 읽기 열기 실패");CheckHandle(file.value,false);LARGE_INTEGER length{};
    if(!::GetFileSizeEx(file.value,&length))Fail("복구 파일 길이 조회 실패");if(length.QuadPart<0||static_cast<std::uint64_t>(length.QuadPart)>limit)throw std::runtime_error("복구 파일 길이 상한 위반");std::vector<std::uint8_t> bytes(static_cast<std::size_t>(length.QuadPart));DWORD got{};
    if(!bytes.empty()&&(!::ReadFile(file.value,bytes.data(),static_cast<DWORD>(bytes.size()),&got,nullptr)||got!=bytes.size()))Fail("복구 파일 부분 읽기");file.Close();return bytes;
}
// 기록/Native digest는 공통 CNG SHA256의 정확한32BYTE다.
std::array<std::uint8_t,32> Hash(std::span<const std::uint8_t> bytes){
    const auto hex=platform::modding::ModLanSha256({reinterpret_cast<const char*>(bytes.data()),bytes.size()});std::array<std::uint8_t,32> result{};const auto nibble=[](char c){return unsigned(c<='9'?c-'0':c-'a'+10);}; // 공통 함수의 소문자 hex만 변환한다.
    for(std::size_t index=0;index<32;++index)result[index]=static_cast<std::uint8_t>(16*nibble(hex[index*2])+nibble(hex[index*2+1]));return result; // 각 digest 바이트 순서를 보존한다.
}
// 현재 Native writer가 출력하는 구조의 최소 안전 조건을 확인한다. bare Legacy에는 강제하지 않는다.
void CheckNative(std::span<const std::uint8_t> bytes){
    if(bytes.size()!=976)throw std::runtime_error("복구 Native 저장은 정확976B여야 합니다");const auto number=[&](std::size_t at){std::uint32_t value{};for(unsigned index=0;index<4;++index)value|=std::uint32_t(bytes[at+index])<<(index*8);return value;}; // Native 비정렬 DWORD를 조립한다.
    if(number(0)!=0xa004e||number(260)<1||number(260)>8||std::find(bytes.begin()+4,bytes.begin()+260,0)==bytes.begin()+260)throw std::runtime_error("복구 Native 버전/owner/Fort 이름 오류");
    for(std::uint32_t owner=1;owner<=8;++owner)if(number(272+(owner-1)*86)!=owner)throw std::runtime_error("복구 Native Player 순서 오류"); // 같은8행의 고정 index를 확인한다.
}
// 0은 Native 열기 전 무효화이며1/2/3만976B와 결합된 완료 기록이다.
enum class RecordKind:std::uint32_t { Pending=0,Ordinary=1,LanEmpty=2,LanMods=3 };
// 완료 Native 세대에 붙일 원문 자료이며 신뢰 JS/파일 경로는 저장하지 않는다.
struct Record {
    RecordKind kind=RecordKind::Pending; // 실제 저장 완료 전에는 복구하지 않는다.
    std::array<std::uint8_t,16> nonce{}; // OS 난수의 세대 값이며 게임 RNG를 호출하지 않는다.
    std::uint32_t nativeBytes=0; // Pending0/완료976만 허용한다.
    std::array<std::uint8_t,32> nativeHash{}; // 동일 Native976B의 해시다.
    std::vector<std::uint8_t> capsule; // 내부 NSLCAP01이며 일반 저장은 비운다.
};
// little endian DWORD와 제한 본문을 조립한다.
struct Out {
    std::vector<std::uint8_t> bytes; // 마지막 digest 이전의 본문이다.
    void Put(std::span<const std::uint8_t> value){if(value.size()>kRecordMax-32-bytes.size())throw std::runtime_error("복구 기록 상한 위반");bytes.insert(bytes.end(),value.begin(),value.end());} // 할당 전 전체 상한을 검사한다.
    void Number(std::uint32_t value){std::array<std::uint8_t,4> part{};for(unsigned i=0;i<4;++i)part[i]=static_cast<std::uint8_t>(value>>(i*8));Put(part);} // 호스트 정렬에 의존하지 않는다.
};
// 수신 사본을 빌리며 검사하지 않은 길이로 할당하지 않는다.
struct In {
    std::span<const std::uint8_t> bytes;std::size_t at=0; // 전체 본문과 마지막 확인 위치다.
    std::span<const std::uint8_t> Take(std::size_t count){if(count>bytes.size()-at)throw std::runtime_error("잘린 복구 기록");const auto part=bytes.subspan(at,count);at+=count;return part;} // 검증 범위 밖은 읽지 않는다.
    std::uint32_t Number(){const auto part=Take(4);std::uint32_t value{};for(unsigned i=0;i<4;++i)value|=std::uint32_t(part[i])<<(i*8);return value;} // 네BYTE를 정확히 조립한다.
};
// 알려진 내부 상태를 정규 이진 기록으로 조립하고 마지막 전체 digest를 붙인다.
std::vector<std::uint8_t> Encode(const Record& record){
    Out out;out.Put({reinterpret_cast<const std::uint8_t*>(kRecordMagic.data()),8});out.Number(1);out.Number(static_cast<std::uint32_t>(record.kind));out.Put(record.nonce);out.Number(record.nativeBytes);out.Put(record.nativeHash);out.Number(static_cast<std::uint32_t>(record.capsule.size()));out.Put(record.capsule);const auto digest=Hash(out.bytes);out.bytes.insert(out.bytes.end(),digest.begin(),digest.end());return std::move(out.bytes);
}
// 부분/교차 버전/비정규 필드 조합을 값으로 공개하지 않는다.
Record Decode(std::span<const std::uint8_t> bytes){
    if(bytes.size()<104||bytes.size()>kRecordMax)throw std::runtime_error("복구 기록 길이 오류");const auto body=bytes.first(bytes.size()-32);const auto digest=Hash(body);if(!std::equal(digest.begin(),digest.end(),bytes.last(32).begin()))throw std::runtime_error("복구 기록 SHA256 불일치");In in{body};const auto magic=in.Take(8);if(!std::equal(magic.begin(),magic.end(),kRecordMagic.begin())||in.Number()!=1)throw std::runtime_error("지원하지 않는 복구 기록");const auto kind=in.Number();if(kind>3)throw std::runtime_error("복구 기록 상태 오류");Record result;result.kind=static_cast<RecordKind>(kind);const auto nonce=in.Take(16);std::copy(nonce.begin(),nonce.end(),result.nonce.begin());result.nativeBytes=in.Number();const auto hash=in.Take(32);std::copy(hash.begin(),hash.end(),result.nativeHash.begin());const auto length=in.Number();if(length>kLanRecoveryCapsuleMaxBytes)throw std::runtime_error("복구 내부 자료 상한 위반");const auto payload=in.Take(length);result.capsule.assign(payload.begin(),payload.end());
    if(in.at!=body.size()||(kind==0&&(result.nativeBytes||length||result.nativeHash!=std::array<std::uint8_t,32>{}))||(kind!=0&&result.nativeBytes!=976)||(kind==1&&length)||(kind>=2&&!length))throw std::runtime_error("복구 기록 필드 조합 오류");return result;
}
// 시스템 공급자의 nonce만 사용하며 Native/모드 RNG 상태와 무관하다.
std::array<std::uint8_t,16> Nonce(){std::array<std::uint8_t,16> bytes{};const auto status=::BCryptGenRandom(nullptr,bytes.data(),static_cast<ULONG>(bytes.size()),BCRYPT_USE_SYSTEM_PREFERRED_RNG);if(status<0)throw std::runtime_error("복구 세대 OS 난수 실패: "+std::to_string(status));return bytes;}
// 중간 실패의 next/prev는 보존하여 metadata 부재를 Legacy로 오인하지 않게 한다.
void AtomicWrite(const std::filesystem::path& native,const Record& record){
    const auto main=Meta(native,L".lan"),next=Meta(native,L".lan.next"),previous=Meta(native,L".lan.prev");FileExists(main);FileExists(next);FileExists(previous);const auto bytes=Encode(record);Handle file(::CreateFileW(next.c_str(),GENERIC_WRITE,0,nullptr,CREATE_ALWAYS,FILE_ATTRIBUTE_NORMAL|FILE_FLAG_WRITE_THROUGH|FILE_FLAG_OPEN_REPARSE_POINT,nullptr));if(file.value==INVALID_HANDLE_VALUE)Fail("복구 임시 기록 열기 실패");CheckHandle(file.value,false);DWORD written{};
    if(!::WriteFile(file.value,bytes.data(),static_cast<DWORD>(bytes.size()),&written,nullptr)||written!=bytes.size())Fail("복구 임시 기록 부분 쓰기");if(!::FlushFileBuffers(file.value))Fail("복구 임시 기록 flush 실패");file.Close();Remove(previous); // 새 marker가 존재한 뒤에만 이전 backup을 반납한다.
    if(FileExists(main)){if(!::ReplaceFileW(main.c_str(),next.c_str(),previous.c_str(),0,nullptr,nullptr))Fail("복구 기록 교체 실패");}else if(!::MoveFileExW(next.c_str(),main.c_str(),MOVEFILE_WRITE_THROUGH))Fail("복구 최초 기록 게시 실패");
    if(ReadFileBytes(main,kRecordMax)!=bytes)throw std::runtime_error("복구 게시 기록 재조회 불일치");Remove(previous); // 정상 완료만 잔여물을 없애며 실패는 읽기에서 차단한다.
}
// 같은 부모의 미완료 artifact가 하나라도 있으면 완료 기록을 채택하지 않는다.
bool HasArtifacts(const std::filesystem::path& native){return FileExists(Meta(native,L".lan.next"))||FileExists(Meta(native,L".lan.prev"));}
// 파일과 별개로 로컬 진단만 기록한다. 진단 실패가 Native 예외를 만들지 않는다.
void LogFailure(std::string_view message)noexcept{try{platform::ErrorLog::Record(platform::LogLevel::kError,"LAN recovery",message);}catch(...){} }
// 같은 Native Session은 전투/seed/원문/경로를 바꾸지 않고 오류 중지만 추가한다.
void CheckContinuity(const std::optional<LanRecoveryCapsule>& previous,const std::optional<LanRecoveryCapsule>& current){
    if(bool(previous)!=bool(current))throw std::runtime_error("같은 Native Session의 일반/LAN 구성 변경");if(!current)return;auto oldBase=*previous,newBase=*current;oldBase.faultedIds.clear();newBase.faultedIds.clear();
    if(EncodeLanRecoveryCapsule(oldBase)!=EncodeLanRecoveryCapsule(newBase)||!std::includes(current->faultedIds.begin(),current->faultedIds.end(),previous->faultedIds.begin(),previous->faultedIds.end()))throw std::runtime_error("같은 Native Session의 전투/seed/원문/경로 또는 오류 중지 변경");
}
} // namespace

// 모든 세대/진단 접근은 같은 mutex로 보호하고 실제 Native 본문 동안에는 잡지 않는다.
struct LanRecoveryStore::State {
    const std::filesystem::path native; // Caller가 정한 절대 사용자 경로이며 변경하지 않는다.
    mutable std::mutex mutex; // 등록/guard/게시/반납의 메모리 순서만 직렬화한다.
    std::uint64_t serial=0; // 가장 최근 실제 Session의 게시 권한이다.
    bool disposed=false; // 반납 뒤 디렉터리/파일 생성도 금지한다.
    std::string failure; // 마지막 실제 파일/검증 실패다.
    explicit State(std::filesystem::path path):native(std::move(path)){} // 파일을 만들지 않는다.
    void Failed(std::string text){failure=std::move(text);LogFailure(failure);} // Native는 guard false/실패 관측으로만 연결한다.
};
// guard가 캡처한 원문/세대는 완료 때 현재 메뉴에서 다시 얻지 않는다.
struct LanRecoverySession::State {
    std::weak_ptr<LanRecoveryStore> owner; // Client/Store 반납 뒤 게시를 되살리지 않는다.
    std::uint64_t serial; // 동일 Native Session만 이 번호를 사용한다.
    LanRecoveryCapture capture; // 고정 전투 값의 공급자이며 일반 저장은 비운다.
    bool retired=false; // World 반납 뒤 guard/refresh/완료를 차단한다.
    bool preparing=false; // 공급자 callback 재진입/동시 context 교체를 파일 열기 전에 차단한다.
    std::mutex orphanMutex; // Store owner 만료 뒤 완료/소멸의 잠금 반납을 직렬화한다.
    std::shared_ptr<Binding> binding; // 실제 disk를 얻은 Hooks factory만 소유한다.
    std::uint64_t bindingAttempt=0; // 해당 factory의 정확한 begin 보고 번호다.
    std::unique_ptr<DiskLock> disk; // Native close와 완료 관측까지 같은 OS 잠금을 유지한다.
    std::optional<Record> pending; // 실제 Native 열기 전 게시한 nonce다.
    std::optional<LanRecoveryCapsule> captured; // 같은 guard에서 읽은 고정 자료 사본이다.
    std::optional<Record> last; // 이 Session이 마지막으로 정상 게시한 기록이다.
    std::optional<LanRecoveryCapsule> lastCapsule; // refresh가 다른 전투/seed/원문으로 바뀌지 못하게 한다.
    State(std::weak_ptr<LanRecoveryStore> parent,std::uint64_t id,LanRecoveryCapture source):owner(std::move(parent)),serial(id),capture(std::move(source)){} // 생성만으로 디스크를 읽지 않는다.
};
// 같은 Session에서 별도 Hooks가 거절돼도 원래 Native 거래를 완료/반납하지 못하게 한다.
struct LanRecoverySession::Binding {
    std::uint64_t attempt=0; // 이 factory의 관측 begin에서만 갱신한다.
};

// 절대 Native 이름만 고정하며 아직 경로를 만들지 않는다.
LanRecoveryStore::LanRecoveryStore(std::filesystem::path nativeFile):state_(std::make_unique<State>(std::move(nativeFile))){if(!state_->native.is_absolute()||state_->native.filename().empty())throw std::invalid_argument("복구 Native 경로는 절대 파일 이름이어야 합니다");}
LanRecoveryStore::~LanRecoveryStore(){Dispose();} // 늦은 callback은 weak owner/세대에서 중단한다.
// 등록은 메모리 세대만 바꾸며 이전 기록을 startup 읽기 전에 훼손하지 않는다.
std::shared_ptr<LanRecoverySession> LanRecoveryStore::NewSession(LanRecoveryCapture capture){std::scoped_lock lock(state_->mutex);if(state_->disposed||weak_from_this().expired())throw std::logic_error("반납했거나 shared owner가 없는 복구 저장소");if(++state_->serial==0)throw std::overflow_error("복구 Session 세대 소진");return std::shared_ptr<LanRecoverySession>(new LanRecoverySession(weak_from_this(),state_->serial,std::move(capture)));}
std::string LanRecoveryStore::LastFailure()const{std::scoped_lock lock(state_->mutex);return state_->failure;} // 파일/세대를 바꾸지 않는다.
void LanRecoveryStore::Dispose(){std::scoped_lock lock(state_->mutex);state_->disposed=true;} // 현재 Native I/O의 OS 잠금은 해당 Session 완료/소멸까지 유지한다.
// 명시 Reset All/삭제만 사용하는 정확한 이름이다.
std::vector<std::filesystem::path> LanRecoveryStore::MetadataPaths(const std::filesystem::path& native){if(!native.is_absolute()||native.filename().empty())throw std::invalid_argument("복구 삭제 경로는 절대 Native 파일이어야 합니다");return {Meta(native,L".lan"),Meta(native,L".lan.next"),Meta(native,L".lan.prev"),Meta(native,L".lan.lock")};}
void LanRecoveryStore::RemoveMetadata(const std::filesystem::path& native){const auto paths=MetadataPaths(native);if(Attributes(native.parent_path())==INVALID_FILE_ATTRIBUTES)return;DiskLock disk(native);for(std::size_t index=0;index<3;++index)FileExists(paths[index]);for(std::size_t index=0;index<3;++index)Remove(paths[index]);} // 삭제보다 먼저 거래 잠금을 얻고 자기 lock 파일은 delete-on-close로만 반납한다.
// 원래 CRT 삭제의 오류 상태를 메타데이터 조회/삭제가 덮지 않게 한다.
std::int32_t LanRecoveryStore::DeleteCheckpoint(const std::filesystem::path& native,const std::function<std::int32_t()>& deleteNative){
    if(!deleteNative)throw std::invalid_argument("Native 삭제 callback 없음");const auto paths=MetadataPaths(native);const int initialError=errno;const DWORD initialLast=::GetLastError();unsigned long initialDos=0;static_cast<void>(::_get_doserrno(&initialDos));
    if(Attributes(native.parent_path())==INVALID_FILE_ATTRIBUTES){static_cast<void>(::_set_doserrno(initialDos));errno=initialError;::SetLastError(initialLast);return deleteNative();}
    std::int32_t result=0;int error=0;DWORD last=0;unsigned long dos=0; // Native callback이 남긴 오류는 잠금 close 뒤 복원한다.
    {
        DiskLock disk(native);for(std::size_t index=0;index<3;++index)FileExists(paths[index]); // Native 삭제 전에 metadata 종류까지 모두 확인한다.
        static_cast<void>(::_set_doserrno(initialDos));errno=initialError;::SetLastError(initialLast);result=deleteNative();error=errno;last=::GetLastError();static_cast<void>(::_get_doserrno(&dos));
        if(!FileExists(native))for(std::size_t index=0;index<3;++index)Remove(paths[index]); // 실패하여 Native가 남으면 같은 복구 구성도 보존한다.
    }
    static_cast<void>(::_set_doserrno(dos));errno=error;::SetLastError(last);return result;
}

LanRecoverySession::LanRecoverySession(std::weak_ptr<LanRecoveryStore> owner,std::uint64_t serial,LanRecoveryCapture capture):state_(std::make_unique<State>(std::move(owner),serial,std::move(capture))){} // Store 등록 외의 생성은 허용하지 않는다.
LanRecoverySession::~LanRecoverySession(){Retire();} // 디스크 잠금은 State 소멸에서 한 번 닫힌다.
void LanRecoverySession::Retire(){if(const auto owner=state_->owner.lock()){std::scoped_lock lock(owner->state_->mutex);state_->retired=true;}else{std::scoped_lock lock(state_->orphanMutex);state_->retired=true;}} // Native 본문이 남아 있으면 잠금만 완료까지 유지한다.
void LanRecoverySession::SetCapture(LanRecoveryCapture capture){const auto owner=state_->owner.lock();if(!owner)throw std::logic_error("복구 Store owner 없음");std::scoped_lock lock(owner->state_->mutex);if(state_->retired||owner->state_->disposed||state_->serial!=owner->state_->serial||state_->disk||state_->preparing||state_->last)throw std::logic_error("반납/진행 중/저장 뒤 복구 context 변경");state_->capture=std::move(capture);} // 지연 callback은 메뉴의 새 context로 바꾸지 못한다.
// 실제 C1 파일 장치와 같은 observer/guard에 이 Session 수명을 캡처한다.
o::SavedStateWriteHooks LanRecoverySession::Hooks(Client& client,SavedStateWriteIoHooks io){const auto self=shared_from_this();const auto binding=std::make_shared<Binding>();return MakeSavedStateFileWriteHooks(client,[self,binding](const auto& report){self->Observe(report,binding);},std::move(io),[self,binding](const auto& path){return self->BeforeOpen(path,binding);});}

// 현재 lease/실제 경로를 확인한 다음 marker를 flush/게시해야 CRT open을 허용한다.
bool LanRecoverySession::BeforeOpen(const std::filesystem::path& path,const std::shared_ptr<Binding>& binding){
    const auto owner=state_->owner.lock();if(!owner)return false;auto& store=*owner->state_;LanRecoveryCapture capture;
    try{
        {std::scoped_lock lock(store.mutex);if(store.disposed||state_->retired||store.serial!=state_->serial||state_->disk||state_->preparing)return false;if(!binding->attempt)throw std::runtime_error("Native writer의 begin 관측이 없습니다");if(std::filesystem::absolute(path).lexically_normal()!=store.native.lexically_normal())throw std::runtime_error("복구 Native 실제 경로 불일치");capture=state_->capture;state_->preparing=true;}
        auto captured=capture?capture():std::optional<LanRecoveryCapsule>{}; // 사용자 공급자는 mutex 밖에서 같은 Session의 값만 캡처한다.
        if(captured)static_cast<void>(EncodeLanRecoveryCapsule(*captured)); // 잘못된 원문/seed/오류 선언은 디스크를 건드리기 전에 실패한다.
        std::scoped_lock lock(store.mutex);state_->preparing=false;if(store.disposed||state_->retired||store.serial!=state_->serial)return false;if(state_->last)CheckContinuity(state_->lastCapsule,captured);
        std::filesystem::create_directories(store.native.parent_path());FileExists(store.native);state_->binding=binding;state_->bindingAttempt=binding->attempt;state_->disk=std::make_unique<DiskLock>(store.native);Record pending;pending.nonce=Nonce();AtomicWrite(store.native,pending);state_->pending=std::move(pending);state_->captured=std::move(captured);return true;
    }catch(const std::exception& error){std::scoped_lock lock(store.mutex);state_->preparing=false;state_->pending.reset();state_->captured.reset();state_->disk.reset();state_->binding.reset();if(!store.disposed&&!state_->retired&&store.serial==state_->serial)store.Failed(std::string("Native 저장 준비 차단: ")+error.what());return false;}
    catch(...){std::scoped_lock lock(store.mutex);state_->preparing=false;state_->pending.reset();state_->captured.reset();state_->disk.reset();state_->binding.reset();if(!store.disposed&&!state_->retired&&store.serial==state_->serial)store.Failed("Native 저장 공급자의 비표준 예외");return false;}
}

// 완료는 같은 잠금/nonce와 현재 실제 파일/성공 관측이 모두 일치해야 게시한다.
void LanRecoverySession::Observe(const SavedStateWriteObservation& report,const std::shared_ptr<Binding>& binding){
    if(!report.finished){binding->attempt=report.attempt;return;}const auto owner=state_->owner.lock();
    if(!owner){std::scoped_lock lock(state_->orphanMutex);if(state_->binding==binding&&state_->bindingAttempt==report.attempt){state_->pending.reset();state_->captured.reset();state_->disk.reset();state_->binding.reset();}return;} // owner 소멸도 자기 거래만 완료 반납하며 게시하지 않는다.
    auto& store=*owner->state_;std::scoped_lock lock(store.mutex);if(!state_->disk||state_->binding!=binding||state_->bindingAttempt!=report.attempt)return;
    const bool current=!store.disposed&&!state_->retired&&store.serial==state_->serial;
    try{
        if(current&&state_->pending&&report.success&&report.path.lexically_normal()==store.native.lexically_normal()){
            if(HasArtifacts(store.native))throw std::runtime_error("Native 완료 전 복구 교체 잔여물 존재");const auto actualPending=Decode(ReadFileBytes(Meta(store.native,L".lan"),kRecordMax));if(actualPending.kind!=RecordKind::Pending||actualPending.nonce!=state_->pending->nonce)throw std::runtime_error("Native 완료의 복구 세대 불일치");
            const auto native=ReadFileBytes(store.native,976);CheckNative(native);if(native!=report.image)throw std::runtime_error("Native 완료 이미지/실제 파일 불일치");Record completed=*state_->pending;completed.nativeBytes=976;completed.nativeHash=Hash(native);completed.kind=RecordKind::Ordinary;
            if(state_->captured){completed.capsule=EncodeLanRecoveryCapsule(*state_->captured);completed.kind=state_->captured->frozen->packages.empty()?RecordKind::LanEmpty:RecordKind::LanMods;}
            auto nextCapsule=state_->captured;AtomicWrite(store.native,completed);state_->last=std::move(completed);state_->lastCapsule=std::move(nextCapsule);store.failure.clear();
        }else if(current&&state_->pending)store.Failed("Native 저장이 전체976B 정상 완료 조건을 만족하지 않아 pending 기록을 유지합니다.");
    }catch(const std::exception& error){if(current)store.Failed(std::string("Native 완료 게시 실패: ")+error.what());}
    catch(...){if(current)store.Failed("Native 완료 게시의 비표준 예외");}
    state_->pending.reset();state_->captured.reset();state_->disk.reset();state_->binding.reset(); // 반납/오류도 자기 factory의 잠금만 한 번 닫는다.
}

// 새 Native 쓰기 없이 마지막 checkpoint의 로컬 오류 중지만 단조 추가한다.
bool LanRecoverySession::Refresh(){
    const auto owner=state_->owner.lock();if(!owner)return false;auto& store=*owner->state_;LanRecoveryCapture capture;
    try{
        {std::scoped_lock lock(store.mutex);if(store.disposed||state_->retired||store.serial!=state_->serial||state_->disk||state_->preparing||!state_->last||!state_->lastCapsule)return false;state_->preparing=true;capture=state_->capture;}
        const auto fresh=capture?capture():std::optional<LanRecoveryCapsule>{}; // 다음 설치 목록이 아니라 같은 전투 공급자만 읽는다.
        std::scoped_lock lock(store.mutex);state_->preparing=false;if(store.disposed||state_->retired||store.serial!=state_->serial)return false;if(!fresh)throw std::runtime_error("일반 저장으로 복구 오류 상태를 덮을 수 없습니다");CheckContinuity(state_->lastCapsule,fresh);if(fresh->faultedIds==state_->lastCapsule->faultedIds)return true;
        DiskLock disk(store.native);if(HasArtifacts(store.native))throw std::runtime_error("복구 refresh의 미완료 교체 자료");const auto current=Decode(ReadFileBytes(Meta(store.native,L".lan"),kRecordMax));if(current.nonce!=state_->last->nonce||current.capsule!=state_->last->capsule||current.kind!=state_->last->kind)throw std::runtime_error("복구 refresh checkpoint 세대 변경");const auto native=ReadFileBytes(store.native,976);CheckNative(native);if(Hash(native)!=current.nativeHash)throw std::runtime_error("복구 refresh Native digest 변경");
        Record pending;pending.nonce=Nonce();AtomicWrite(store.native,pending);Record completed=current;completed.nonce=pending.nonce;completed.capsule=EncodeLanRecoveryCapsule(*fresh);auto nextCapsule=fresh;AtomicWrite(store.native,completed);state_->last=std::move(completed);state_->lastCapsule=std::move(nextCapsule);store.failure.clear();return true;
    }catch(const std::exception& error){std::scoped_lock lock(store.mutex);state_->preparing=false;if(!store.disposed&&!state_->retired&&store.serial==state_->serial)store.Failed(std::string("복구 오류 상태 갱신 실패: ")+error.what());return false;}
    catch(...){std::scoped_lock lock(store.mutex);state_->preparing=false;if(!store.disposed&&!state_->retired&&store.serial==state_->serial)store.Failed("복구 오류 상태 갱신의 비표준 예외");return false;}
}

// Native 사본을 함께 반환해 후속 reader가 검증한 checkpoint를 다른 파일 재조회와 섞지 않게 한다.
LanRecoveryRead LanRecoveryStore::Read(){
    std::scoped_lock lock(state_->mutex);LanRecoveryRead result;if(state_->disposed){result.error="반납한 복구 Store";return result;}
    try{
        const bool native=FileExists(state_->native),main=FileExists(Meta(state_->native,L".lan")),artifacts=HasArtifacts(state_->native);if(!native&&!main&&!artifacts){result.kind=LanRecoveryReadKind::Absent;return result;}
        DiskLock disk(state_->native);if(HasArtifacts(state_->native))throw std::runtime_error("복구 파일 교체의 미완료 next/prev 자료가 있습니다");if(!FileExists(Meta(state_->native,L".lan"))){result.kind=native?LanRecoveryReadKind::Legacy:LanRecoveryReadKind::Absent;return result;}
        const auto record=Decode(ReadFileBytes(Meta(state_->native,L".lan"),kRecordMax));if(record.kind==RecordKind::Pending)throw std::runtime_error("Native 저장 완료 전 pending 복구 세대입니다");result.nativeImage=ReadFileBytes(state_->native,976);CheckNative(result.nativeImage);if(Hash(result.nativeImage)!=record.nativeHash)throw std::runtime_error("Native 저장/별도 복구 digest가 다릅니다");result.capsule=record.capsule;
        if(record.kind==RecordKind::Ordinary)result.kind=LanRecoveryReadKind::Ordinary;
        else{
            const auto& cap=result.capsule;if(cap.size()<60)throw std::runtime_error("복구 내부 capsule 길이 오류");const auto body=std::span(cap).first(cap.size()-32);const auto digest=Hash(body);if(!std::equal(digest.begin(),digest.end(),cap.end()-32))throw std::runtime_error("복구 내부 capsule SHA256 불일치");In peek{body};const auto magic=peek.Take(8);constexpr std::string_view expected="NSLCAP01"; // 실행 자산 로더 선택 전에 형식/hasMods를 최소 검사한다.
            if(!std::equal(magic.begin(),magic.end(),expected.begin())||peek.Number()!=1||!peek.Number())throw std::runtime_error("복구 내부 capsule header 오류");const auto hasMods=peek.Number();if(hasMods>1||hasMods!=(record.kind==RecordKind::LanMods))throw std::runtime_error("복구 capsule 실행 자산 선언 불일치");result.kind=hasMods?LanRecoveryReadKind::LanMods:LanRecoveryReadKind::LanEmpty;
        }
        return result;
    }catch(const std::exception& error){result.kind=LanRecoveryReadKind::Blocked;result.nativeImage.clear();result.capsule.clear();result.error=error.what();return result;}
    catch(...){result.kind=LanRecoveryReadKind::Blocked;result.nativeImage.clear();result.capsule.clear();result.error="복구 읽기의 비표준 예외";return result;}
}
} // namespace netstorm::client
