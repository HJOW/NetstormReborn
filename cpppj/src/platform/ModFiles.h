// 사용자 Mods 디렉터리의 실제 파일을 잠긴 핸들로 읽고 공통 패키지와 같은 내용으로 검증한다.
#pragma once
#include "platform/ModPackage.h"
#include "platform/UserDataRoot.h"
#include <filesystem>
#include <string_view>

namespace netstorm::platform::modding { // 호스트 파일 읽기이며 guest에는 파일 API를 제공하지 않는다.
// 공통 id와 Windows 예약 이름/대소문자 별칭 제한을 검사한다. 파일을 만들거나 열지 않는다.
bool ModDirectoryIdAllowed(std::string_view id);
// Root/Mods/id의 manifest.json과 정적 모듈을 읽는다. 설치 폴더/원본 자료를 탐색하거나 쓰지 않는다.
ModPackageResult ReadModDirectory(const UserDataRoot& root, std::string_view id, const ModPackageValidator& validator);
// 사용자가 명시적으로 선택한 .nsmod.json 파일을 검증용으로만 읽는다. 설치나 entry 실행은 하지 않는다.
ModPackageResult ReadModPackageFile(const std::filesystem::path& path, const ModPackageValidator& validator);
} // namespace netstorm::platform::modding
