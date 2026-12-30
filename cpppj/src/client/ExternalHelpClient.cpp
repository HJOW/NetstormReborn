// 원본 ANSI 실행 대신 Windows10/11의 UTF-8 경로와 W API를 사용한다.
#define NOMINMAX
#include "client/ExternalHelpClient.h"
#include "client/HelpLinkPolicy.h"
#include "client/ClientMain.h"
#include "o/OriginalText.h"
#include "platform/ErrorLog.h"
#include <windows.h>
#include <shellapi.h>
#include <limits>
#include <stdexcept>
#include <string>
#include <vector>
namespace netstorm::client { // 원문 실행 정책은 유지하고 OS 문자/핸들 경계만 현대화한다.
namespace { // UTF-8 현재 설정과 원본 CP1252 링크를 별개로 변환한다.
std::wstring Wide(std::string_view value) { //원본 A API와 달리 한글 설치/설정 경로를 손실 없이 W API에 전달한다.
    value=value.substr(0,value.find('\0'));if (value.empty()) return {};if (value.size()>static_cast<std::size_t>(std::numeric_limits<int>::max())) throw std::length_error("Help 실행 UTF-8 길이 범위");
    const auto count=MultiByteToWideChar(CP_UTF8,MB_ERR_INVALID_CHARS,value.data(),static_cast<int>(value.size()),nullptr,0);if (!count) throw std::invalid_argument("Help 실행 경로의 UTF-8 형식");
    std::wstring result(static_cast<std::size_t>(count),L'\0');if (MultiByteToWideChar(CP_UTF8,MB_ERR_INVALID_CHARS,value.data(),static_cast<int>(value.size()),result.data(),count)!=count) throw std::runtime_error("Help 실행 경로 W 변환 실패");return result;
}
std::string Decode(std::string_view value) { return o::DecodeOriginalText({reinterpret_cast<const std::uint8_t*>(value.data()),value.size()}); } // 자산 링크만 원본 CP1252에서 변환하며 설정 명령은 이미 UTF-8이다.
}
// desktop 부모와 open/SHOW5 인수는 원문과 같고 URL의 성공 판정도32초과다.
bool OpenWindowsHelpUrl(std::string_view utf8) { const auto value=Wide(utf8);return reinterpret_cast<std::uintptr_t>(ShellExecuteW(GetDesktopWindow(),L"open",value.c_str(),nullptr,nullptr,5))>32U; }
// 원본의 비대기 CreateProcess와 같은 현재 작업 폴더/환경을 쓰며 숨김/추가 인용 규칙을 넣지 않는다.
bool StartWindowsHelpCommand(std::string_view utf8) {
    const auto value=Wide(utf8);std::vector<wchar_t> line(value.begin(),value.end());line.push_back(L'\0');STARTUPINFOW startup{};startup.cb=static_cast<DWORD>(sizeof(startup));PROCESS_INFORMATION process{};
    const bool created=CreateProcessW(nullptr,line.data(),nullptr,nullptr,FALSE,0,nullptr,nullptr,&startup,&process)!=FALSE;
    if (created) { CloseHandle(process.hThread);CloseHandle(process.hProcess); } //원본이 남기던 핸들은 Win10/11 반복 Help 실행의 자원 누적을 막기 위해 즉시 반납한다. 자식은 종료시키지 않는다.
    return created;
}
// 도움말 링크 하나를 연다. 안전한 주소(IsSafeHelpLink)만 Windows에 넘기고, 사용자가 설정 파일에 직접 정한 프로토콜 명령만 실행한다. 그 밖의 링크는 기록만 남긴다.
// 문자열은 RawMenuControls와 같은 방법으로 나누고 외부로 넘기는 경계에서만 UTF-8로 바꾼다. 원본은 정해지지 않은 프로토콜이면 링크 본문을 그대로 실행했다. 남이 만든 글의 링크로 프로그램이 실행될 수 있어 막았다. (2026-12-30 CP1599: 소스 점검 S1)
void OpenClientExternalHelp(Client& client,std::string_view originalBytes) {
    originalBytes=originalBytes.substr(0,originalBytes.find('\0'));const auto address=ParseHelpLinkAddress(originalBytes);ExternalHelpHooks hooks;
    hooks.pathSpec=[&client](auto key) { return client.Configuration().PathSpec(key); };bool configured=false;hooks.readString=[&client,&address,&configured](auto key,auto& value) { const bool read=client.Configuration().ReadString(key,value);const auto first=value.find_first_not_of(' ');configured=read && first!=std::string::npos && value[first]!='{' && std::string_view(value).substr(first)!=address.protocol;return read; }; // 기본 설정의 "프로토콜:" 값은 명령이 아니다.
    hooks.shellOpen=[](auto url) { return IsSafeHelpLink(url) && OpenWindowsHelpUrl(url); };hooks.launch=[&configured](auto command) { if (configured) static_cast<void>(StartWindowsHelpCommand(command));else platform::ErrorLog::Record(platform::LogLevel::kWarning,"help-link",std::string("열지 않은 도움말 링크: ")+std::string(command)); }; //원본 void 실행 부모처럼 OS 시작 실패도 다른 성공 경로로 바꾸지 않는다.
    OpenExternalHelpLink(client.Edition(),Decode(originalBytes),Decode(address.protocol),Decode(address.body),hooks); //이 정책은 자산이 필요 없으므로 창/자산 초기화 전에도 같은 실행 판본을 읽는다.
}
}
