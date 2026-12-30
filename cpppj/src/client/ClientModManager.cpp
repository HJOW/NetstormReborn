// 관리 화면에서는 선언만 검증하고 모드 실행은 다음 미션의 독립 VM에 맡긴다.
#include "client/ClientModManager.h"
#include "client/ClientMain.h"
#include "client/ClientTimeSource.h"
#include "platform/PortableStartup.h"
#include "platform/ErrorLog.h"
#include <algorithm>
#include <fstream>
#include <iterator>
#include <stdexcept>
#include <tuple>
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <commdlg.h>

namespace netstorm::client::modding { // 네이티브 Options와 공통 패키지 저장의 연결부다.
namespace { // 고정 UI 문구와 명령 자료의 구별을 유지한다.
using namespace platform::modding; // 플랫폼 모드 값은 이 구현 안에서만 짧게 쓴다.
// 각 행은 같은 순서의 관리 문구이며 원문 언어 번호를 별도 함수로 고른다.
struct Words {
    std::string_view title, import, refresh, close, back; // 제목과 탐색 버튼이다.
    std::string_view on, off, enable, disable, remove; // 다음 미션 활성과 제거 동작이다.
    std::string_view removeQuestion, replace, replaceQuestion, cancel, empty; // 확인과 빈 목록 문구다.
    std::string_view next, error, version, author, description; // 적용 시점과 표시 자료의 이름이다.
};
// 지원 여섯 언어의 고정 문구를 돌려준다. 기타 원문 번호는 영어로 표시한다.
Words Text(std::uint32_t language) {
    switch (language) {
    case 7: return {"모드 관리", "파일 가져오기", "새로 고침", "닫기", "뒤로", "켜짐", "꺼짐", "켜기", "끄기", "삭제", "이 모드를 삭제하시겠습니까?", "교체", "설치된 같은 ID의 모드를 교체하시겠습니까?", "취소", "설치한 모드가 없습니다.", "변경 사항은 다음 미션부터 적용됩니다.", "오류", "버전", "제작자", "설명"};
    case 5: return {"Mod管理", "ファイルを読み込む", "更新", "閉じる", "戻る", "オン", "オフ", "有効にする", "無効にする", "削除", "このModを削除しますか？", "置き換える", "同じIDのModを置き換えますか？", "キャンセル", "Modはありません。", "変更は次のミッションから適用されます。", "エラー", "バージョン", "作者", "説明"};
    case 3: return {"Mods verwalten", "Datei importieren", "Aktualisieren", "Schließen", "Zurück", "An", "Aus", "Aktivieren", "Deaktivieren", "Löschen", "Diesen Mod löschen?", "Ersetzen", "Installierten Mod mit derselben ID ersetzen?", "Abbrechen", "Keine Mods installiert.", "Änderungen gelten ab der nächsten Mission.", "Fehler", "Version", "Autor", "Beschreibung"};
    case 2: return {"Gestion des mods", "Importer un fichier", "Actualiser", "Fermer", "Retour", "Activé", "Désactivé", "Activer", "Désactiver", "Supprimer", "Supprimer ce mod ?", "Remplacer", "Remplacer le mod installé du même ID ?", "Annuler", "Aucun mod installé.", "Les changements prennent effet à la prochaine mission.", "Erreur", "Version", "Auteur", "Description"};
    case 4: return {"Gestionar mods", "Importar archivo", "Actualizar", "Cerrar", "Volver", "Activado", "Desactivado", "Activar", "Desactivar", "Eliminar", "¿Eliminar este mod?", "Reemplazar", "¿Reemplazar el mod instalado con el mismo ID?", "Cancelar", "No hay mods instalados.", "Los cambios se aplican en la siguiente misión.", "Error", "Versión", "Autor", "Descripción"};
    default: return {"Manage Mods", "Import File", "Refresh", "Close", "Back", "On", "Off", "Enable", "Disable", "Remove", "Remove this mod?", "Replace", "Replace the installed mod with the same ID?", "Cancel", "No mods installed.", "Changes apply to the next mission.", "Error", "Version", "Author", "Description"};
    }
}
// 원문 HTML에는 entity escape가 없으므로 제어 문자와 명령 기호를 보이는 ASCII 코드 표기로 바꾼다.
// 사용자 자료는 태그/Config 치환/문체/~명령/$행으로 재해석될 수 없으며 길이와 줄 폭도 제한한다.
std::string Literal(std::string_view value, std::size_t limit = 180) {
    std::string result; std::size_t count = 0, column = 0, at = 0; // UTF-8 문자 수와 생성 줄의 폭/원문 위치다.
    // 검증된 UTF-8의 다음 문자 전체를 복사하며 오류 메시지의 잘못된 바이트는 물음표로 표시한다.
    for (; at < value.size() && count < limit; ++count) {
        const auto c = static_cast<unsigned char>(value[at]); std::size_t width = c < 0x80 ? 1 : c >= 0xc2 && c <= 0xdf ? 2 : c >= 0xe0 && c <= 0xef ? 3 : c >= 0xf0 && c <= 0xf4 ? 4 : 1;
        bool valid = c < 0x80 || (width > 1 && at + width <= value.size());
        // 연속 바이트 안에 ASCII 명령 기호가 섞인 잘못된 오류 문자열도 그대로 복사하지 않는다.
        for (std::size_t index = 1; valid && index < width; ++index) { const auto next=static_cast<unsigned char>(value[at+index]);valid=next>=0x80 && next<=0xbf; }
        if (valid && width >= 3) { const auto next=static_cast<unsigned char>(value[at+1]);valid=!(c==0xe0 && next<0xa0) && !(c==0xed && next>=0xa0) && !(c==0xf0 && next<0x90) && !(c==0xf4 && next>=0x90); }
        if (!valid) width = 1;
        if (column >= 36 && c != ' ') { result += "<br>"; column = 0; }
        if (c == '<' || c == '>' || c == '$' || c == '~' || c == '{' || c == '}' || c == 0) {
            constexpr char hex[] = "0123456789ABCDEF"; // 명령 기호의 안전한 코드 표시용 숫자다.
            result += "[U+00"; result += hex[c >> 4]; result += hex[c & 15]; result += ']'; column += 8;
        } else if (c == '\n') { result += "<br>"; column = 0; }
        else if (c == ' ') {
            const auto end=value.find_first_of(" \r\n\t",at+1);const auto word=value.substr(at+1,end==value.npos ? value.size()-at-1:end-at-1);
            const auto length=static_cast<std::size_t>(std::count_if(word.begin(),word.end(),[](unsigned char byte){return (byte&0xc0)!=0x80;})); // 다음 단어의 표시 문자 수를 센다.
            if(column && column+1+length>36){result+="<br>";column=0;}else if(column){result+=' ';++column;} // 라틴 언어는 단어 중간 대신 앞 공백에서 줄을 바꾼다.
        }
        else if (c < 0x20 || c == 0x7f) { result += ' '; ++column; }
        else { if (valid) result.append(value.substr(at, width)); else result+='?'; ++column; }
        at += width;
    }
    if (at < value.size()) result += "...";
    return result;
}
// 버튼 명령은 고정 동작과 검증된 ASCII ID만 사용하고 사용자 이름/설명은 넣지 않는다.
std::string Button(std::string_view label, std::string_view action, std::string_view id = {}) {
    return "$Button=" + std::string(label) + ",Tell,Patch1101.Mods(" + std::string(action) + (id.empty() ? "" : "," + std::string(id)) + ")\n";
}
// 신뢰 자산은 크기 제한 안의 일반 읽기만 하며 cwd/사용자 Mods를 탐색하지 않는다.
std::string ReadTrusted(const std::filesystem::path& path) {
    const auto size = std::filesystem::file_size(path);
    if (size > 4U * 1024U * 1024U) throw std::runtime_error("Mod runtime asset is too large");
    std::ifstream file(path, std::ios::binary); if (!file) throw std::runtime_error("Mod runtime asset is missing");
    std::string result(static_cast<std::size_t>(size), '\0'); file.read(result.data(), static_cast<std::streamsize>(result.size()));
    if (!file || file.peek() != std::char_traits<char>::eof()) throw std::runtime_error("Mod runtime asset changed while reading");
    return result;
}
// 검증 실패를 일반 관리 오류로 변환하고 불완전한 원문을 전달하지 않는다.
void RequirePackage(const ModPackageResult& package) { if (!package.succeeded) throw std::runtime_error(package.code + ": " + package.message); }
// 고정 대소문자의 요청 구문만 분리하고 ID는 파일 경계와 같은 규칙으로 검증한다.
std::pair<std::string, std::string> Request(std::string_view target) {
    constexpr std::string_view prefix = "Patch1101.Mods"; // Config登録と一致する明示管理対象だ。
    if (target == prefix) return {"list", ""};
    if (!target.starts_with(prefix) || target.size() < prefix.size() + 3 || target[prefix.size()] != '(' || target.back() != ')') throw std::runtime_error("Invalid mod management request");
    auto args = target.substr(prefix.size() + 1, target.size() - prefix.size() - 2); const auto comma = args.find(',');
    std::string action(args.substr(0, comma)), id(comma == args.npos ? "" : args.substr(comma + 1));
    if (!id.empty() && !ModDirectoryIdAllowed(id)) throw std::runtime_error("Invalid mod ID");
    return {std::move(action), std::move(id)};
}
} // namespace

// 10.78이고 사용자 폴더가 있으며 모드가 강제로 꺼지지 않아 모드 관리가 가능한지 돌려준다.
bool ModManagementAllowed(const Client& client) { return client.Edition() == o::OriginalEdition::Patch1078 && client.UserData() && !client.ModsForcedOff() && !FixedClientTimeEnabled(); }
// 지정한 언어의 모드 관리 메뉴 제목을 돌려준다.
std::string ModManagementLabel(std::uint32_t language) { return std::string(Text(language).title); }
// 모드 실행 자료가 없을 때 보여 줄 언어별 안내 창 본문을 만든다.
std::string ModManagementUnavailableBody(std::uint32_t language) {
    const auto text=Text(language); // 원문 오류 상세는 로그에 남기고 사용자에게 설치 자료 복구를 안내한다.
    const auto message=language==7 ? "모드 실행 자료가 없습니다. 배포 파일을 다시 압축 해제해 주세요." : language==5 ? "Modの実行ファイルがありません。配布ファイルを展開し直してください。" : language==3 ? "Mod-Dateien fehlen. Bitte das Spielarchiv erneut entpacken." : language==2 ? "Fichiers de mods manquants. Extrayez à nouveau l’archive du jeu." : language==4 ? "Faltan archivos de mods. Extraiga de nuevo el archivo del juego." : "Mod runtime assets are missing. Extract the game archive again.";
    return "<h2>"+std::string(text.title)+"</h2>\n<p>"+Literal(message)+"\n$Button="+std::string(text.close)+",Tell,Blank\n";
}
// 설정 초기화 때 모드 자료도 지워진다는 언어별 안내 문장을 돌려준다.
std::string ModResetNotice(std::uint32_t language) {
    switch (language) {
    case 7: return "설치한 모드 원문과 활성 설정, 모드 오류 기록도 삭제합니다.";
    case 5: return "インストールしたMod、設定、Modのエラー記録も削除します。";
    case 3: return "Installierte Mods, ihre Einstellungen und Fehler werden ebenfalls gelöscht.";
    case 2: return "Les mods installés, leurs réglages et leurs erreurs seront aussi supprimés.";
    case 4: return "También se eliminarán los mods instalados, sus ajustes y sus errores.";
    default: return "Installed mod sources, enable settings and mod errors will also be deleted.";
    }
}
// 메뉴 대상 문자열이 모드 관리 화면을 가리키는지 돌려준다.
bool IsModManagementTarget(std::string_view target) { return target == "Patch1101.Mods" || target.starts_with("Patch1101.Mods("); }
// 실행 파일 옆(개발 빌드는 소스 트리)에서 모드 API와 구문 분석기 원문을 읽어 온다.
ClientModSources LoadClientModSources() {
    const auto directory = platform::CurrentExecutableFile().parent_path(); auto assets = directory / "modding" / "v0"; auto parser = assets / "acorn.mjs";
    if (!std::filesystem::exists(assets / "mod-api.js")) {
        // 개발 빌드만 소스 트리의 자료를 쓴다. build/bin/<구성>과 CMake 프리셋의 build/<이름>/bin/<구성>을 모두 인정한다. (CP1576)
        auto build = directory.parent_path().parent_path(); // bin 폴더를 담은 빌드 폴더다.
        if (build.filename() != "build") build = build.parent_path();
        const auto project = build.parent_path(); // 소스 자료를 가진 cpppj 폴더 후보다.
        if (project.filename() != "cpppj" || directory.parent_path().filename() != "bin" || build.filename() != "build") throw std::runtime_error("Mod runtime assets are missing beside Netstorm.exe");
        assets = project / "assets" / "modding" / "v0"; parser = project / "third_party" / "acorn" / "acorn.mjs";
    }
    ClientModSources sources; sources.validation = {ReadTrusted(assets / "mod-api.js"), ReadTrusted(assets / "mod-package.js"), ReadTrusted(parser)};
    sources.runtime = {sources.validation.api, ReadTrusted(assets / "mod-math.js")}; return sources;
}
// 파일 선택 창으로 설치할 모드 파일을 고르게 하며 그동안 게임을 일시정지한다.
std::optional<std::filesystem::path> PickClientModFile(Client& client) {
    struct Pause { Client& client; explicit Pause(Client& value) : client(value) { client.PushGamePause(); } ~Pause() { client.PopGamePause(); } }; // OS 선택 대기 시간을 게임 시계에서 제외한다.
    Pause pause(client); std::vector<wchar_t> filename(32768); OPENFILENAMEW dialog{}; // 긴 한글 파일 이름도 선택할 수 있는 값 버퍼다.
    dialog.lStructSize = sizeof(dialog); dialog.hwndOwner = reinterpret_cast<HWND>(client.InputWindowHandle()); dialog.lpstrFile = filename.data(); dialog.nMaxFile = static_cast<DWORD>(filename.size());
    dialog.lpstrFilter = L"NetStorm Mod (*.nsmod.json)\0*.nsmod.json\0JSON (*.json)\0*.json\0\0"; dialog.Flags = OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR | OFN_DONTADDTORECENT;
    if (::GetOpenFileNameW(&dialog)) return std::filesystem::path(filename.data());
    if (const auto error = ::CommDlgExtendedError()) throw std::runtime_error("Mod file dialog failed: " + std::to_string(error));
    return std::nullopt;
}
ClientModManager::ClientModManager(platform::UserDataRoot user, ClientModSources sources, Configure configure, Picker picker)
    : store_(std::move(user), sources.validation), sources_(std::move(sources)), configure_(std::move(configure)), picker_(std::move(picker)) {}
void ClientModManager::Synchronize() { if (!disposed_ && configure_) configure_(store_.EnabledPackages(), sources_.runtime); }
void ClientModManager::Initialize() {
    if (initialized_ || disposed_) return; initialized_ = true;
    try { store_.Load(); Synchronize(); }
    catch (const std::exception& exception) { error_ = exception.what(); if (configure_) configure_({}, sources_.runtime); platform::ErrorLog::RecordException("Mod management load", std::current_exception()); }
}
// 초기 UI 실패와 달리 LAN 입장 요청에는 검증 실패를 그대로 전달한다.
std::shared_ptr<const ModLanSnapshot> ClientModManager::FreezeForLan() {
    if(disposed_)throw std::logic_error("MOD manager is disposed");
    store_.Load();auto snapshot=FreezeModLanSnapshot(store_.EnabledPackages(),sources_.runtime);initialized_=true;Synchronize();return snapshot;
}
void ClientModManager::Fault(const std::string& id, const std::string& expected, const std::string& error) {
    if (disposed_) return;
    try { if (store_.DisableIfPackage(id, expected, error)) Synchronize(); }
    catch (const std::exception& exception) { error_ = exception.what(); platform::ErrorLog::RecordException("Mod fault persistence", std::current_exception()); }
}
void ClientModManager::Dispose() { disposed_ = true; pending_.reset(); expected_.reset(); store_.Dispose(); configure_ = {}; picker_ = {}; }
void ClientModManager::CancelPending() { pending_.reset(); expected_.reset(); }

std::string ClientModManager::Handle(std::string_view target, std::uint32_t language) {
    if (disposed_) return {}; Initialize(); const auto words = Text(language); std::string action = "list", id;
    try {
        std::tie(action, id) = Request(target);
        if (action == "list" || action == "cancel" || action == "refresh") { pending_.reset(); expected_.reset(); action = "list"; if (target.ends_with("(refresh)")) { store_.Load(); Synchronize(); error_.clear(); } }
        else if (action == "import") {
            pending_.reset(); expected_.reset(); const auto picker = picker_; const auto path = picker ? picker() : std::nullopt;
            if (disposed_) return {}; action = "list";
            if (path) {
                auto package = ReadModPackageFile(*path, ModPackageValidator(sources_.validation)); RequirePackage(package); id = package.package["manifest"]["id"].AsString();
                const auto entries = store_.List(); const auto found = std::find_if(entries.begin(), entries.end(), [&](const auto& entry) { return entry.package.package["manifest"]["id"].AsString() == id; });
                if (found != entries.end()) { pending_ = std::move(package); expected_ = found->package.normalized; action = "replace"; }
                else { store_.Install(package.normalized); Synchronize(); action = "detail"; error_.clear(); }
            }
        } else if (action == "replaceConfirm") {
            if (!pending_ || !expected_ || pending_->package["manifest"]["id"].AsString() != id) throw std::runtime_error("Mod replacement confirmation expired");
            store_.Install(pending_->normalized, expected_); pending_.reset(); expected_.reset(); Synchronize(); error_.clear(); action = "detail";
        } else if (action == "enable" || action == "disable") { store_.SetEnabled(id, action == "enable"); Synchronize(); error_.clear(); action = "detail"; }
        else if (action == "removeConfirm") { store_.Remove(id); Synchronize(); error_.clear(); action = "list"; }
        else if (action != "detail" && action != "remove") throw std::runtime_error("Invalid mod management action");
    } catch (const std::exception& exception) { error_ = exception.what(); action = "list"; platform::ErrorLog::RecordException("Mod management action", std::current_exception()); }
    if (disposed_) return {};
    std::string body = "<h2>" + std::string(words.title) + "</h2>\n<p>" + Literal(words.next) + "<br>\n";
    if (!error_.empty()) body += "<p>" + std::string(words.error) + ": " + Literal(error_, 320) + "<br>\n";
    const auto entries = store_.List(); const auto found = std::find_if(entries.begin(), entries.end(), [&](const auto& entry) { return entry.package.package["manifest"]["id"].AsString() == id; });
    const bool replacement = action == "replace" && pending_ && expected_;
    if (replacement || ((action == "detail" || action == "remove") && found != entries.end())) {
        const auto& package = replacement ? pending_->package : found->package.package; const auto& manifest = package["manifest"];
        body += "<p>" + Literal(manifest["name"].AsString(), 70) + "<br>ID: " + id + "<br>" + std::string(words.version) + ": " + Literal(manifest["version"].AsString(), 48) + "<br>\n";
        if (manifest["author"].IsString()) body += std::string(words.author) + ": " + Literal(manifest["author"].AsString(), 70) + "<br>\n";
        if (manifest["description"].IsString()) body += std::string(words.description) + ": " + Literal(manifest["description"].AsString()) + "<br>\n";
        if (replacement) body += "<p>" + Literal(words.replaceQuestion) + "\n" + Button(words.replace, "replaceConfirm", id) + Button(words.cancel, "cancel");
        else if (action == "remove") body += "<p>" + Literal(words.removeQuestion) + "\n" + Button(words.remove, "removeConfirm", id) + Button(words.cancel, "detail", id);
        else {
            body += "<p>" + std::string(found->enabled ? words.on : words.off) + "<br>\n";
            if (found->lastError) body += std::string(words.error) + ": " + Literal(*found->lastError, 260) + "<br>\n";
            body += Button(found->enabled ? words.disable : words.enable, found->enabled ? "disable" : "enable", id) + Button(words.remove, "remove", id) + Button(words.back, "list");
        }
    } else {
        if (entries.empty()) body += "<p>" + std::string(words.empty) + "\n";
        // 공통 ASCII 검증을 마친 ID만 쓰며 이름/설명은 목록 명령의 라벨에 넣지 않는다.
        for (const auto& entry : entries) { const auto& manifest = entry.package.package["manifest"]; const auto entryId = manifest["id"].AsString(); body += "$Menu=" + entryId + " (" + std::string(entry.enabled ? words.on : words.off) + "),Tell,Patch1101.Mods(detail," + entryId + ")\n"; }
        body += Button(words.import, "import") + Button(words.refresh, "refresh");
    }
    body += "$Button=" + std::string(words.close) + ",Tell,Blank\n"; return body;
}
} // namespace netstorm::client::modding
