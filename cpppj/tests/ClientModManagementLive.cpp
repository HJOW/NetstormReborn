// 실제 Options/HTML/Windows 파일 선택기를 통과하는 고정 목적 모드 관리 검사다.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include "client/ClientMain.h"
#include "client/ClientModManager.h"
#include "client/ClientMods.h"
#include "client/ClientTimeSource.h"
#include "client/UberGump.h"
#include "platform/ErrorLog.h"
#include <windows.h>
#include <commdlg.h>
#include <atomic>
#include <chrono>
#include <fstream>
#include <iostream>
#include <iterator>
#include <mutex>
#include <thread>

namespace { // 검사 자신이 생성한 사용자 루트와 현재 프로세스의 창만 조작한다.
using namespace netstorm; // 실제 제품 Client/JSON의 공통 접두어다.
using namespace client; // 원래 입력 큐와 창을 사용한다.
using namespace platform::modding; // 제품 Store/검증기를 사용한다.
using platform::Json; // 값 사본으로 결과를 기록한다.
// 고정 원문과 새 검사 산출물의 바이트를 읽는다.
std::string Read(const std::filesystem::path& path) { std::ifstream file(path,std::ios::binary);if(!file)throw std::runtime_error("검사 파일 읽기 실패");return {std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()}; }
// 새 검사 폴더에만 자료를 쓴다.
void Write(const std::filesystem::path& path,std::string_view text) { std::filesystem::create_directories(path.parent_path());std::ofstream file(path,std::ios::binary);file<<text;if(!file)throw std::runtime_error("검사 결과 쓰기 실패"); }
// 검사 준비도 실제 고정 신뢰 자산을 사용한다.
client::modding::ClientModSources Sources() { const auto root=std::filesystem::path(NETSTORM_MOD_MANAGEMENT_ROOT);client::modding::ClientModSources value;value.validation={Read(root/"cpppj/assets/modding/v0/mod-api.js"),Read(root/"cpppj/assets/modding/v0/mod-package.js"),Read(root/"cpppj/third_party/acorn/acorn.mjs")};value.runtime={value.validation.api,Read(root/"cpppj/assets/modding/v0/mod-math.js")};return value; }
// 외부 JavaScript 인자를 받지 않고 이 도구에 고정한 원문만 준비한다.
std::string Package(std::string id,std::string version="1.0.0",bool fail=false) {
    const auto source=fail ? "export default ns=>{ns.on('tick',()=>{throw new Error('isolated-ui-fault');});};" : "export default ns=>{ns.log('info','live-"+version+"-register');ns.on('sessionStart',()=>ns.log('info','live-"+version+"-start'));ns.on('tick',()=>ns.log('info','live-"+version+"-tick'));};";
    return Json::MakeObject().Set("format","netstorm-mod-package").Set("formatVersion",1).Set("manifest",Json::MakeObject().Set("id",id).Set("name","관리 GUI "+id).Set("version",version).Set("apiVersion","0.1.0").Set("entry","main.js").Set("description","실제 가져오기/교체/오류 격리 검사")).Set("modules",Json::MakeObject().Set("main.js",source)).Dump();
}
// 실제 저장 파일에서 한 ID를 읽되 AST/실행을 다시 수행하지 않는다.
std::optional<Json> Entry(const platform::UserDataRoot& user,std::string_view id) {
    if(!std::filesystem::exists(ModStatePath(user)))return {};const auto state=Json::Parse(Read(ModStatePath(user)));if(!state)throw std::runtime_error("저장 JSON 손상");
    // 파일에 저장된 원문 문자열을 그대로 비교한다.
    for(const auto& entry:(*state)["mods"].Items()){const auto package=Json::Parse(entry["package"].AsString());if(package && (*package)["manifest"]["id"].AsString()==id)return entry;}return {};
}
// 실제 설치 버전과 다음 미션 활성 상태를 단언한다.
void Expect(const platform::UserDataRoot& user,std::string_view version,bool enabled) { const auto entry=Entry(user,"ui.good");if(!entry || (*entry)["enabled"].AsBool()!=enabled || (*Json::Parse((*entry)["package"].AsString()))["manifest"]["version"].AsString()!=version)throw std::runtime_error("실제 설치 버전/활성 불일치"); }
ScreenPoint pointer{100,100}; // 메뉴의 현재 커서 폴링도 마지막 실제 클릭 위치와 일치시킨다.
// 기존 입력 FIFO에 실제 누름/뗌만 넣는다.
void Press(Client& client,std::uint32_t code,int x=100,int y=100) { pointer={x,y};client.Input().Push(code,x,y);client.Input().Push(code|InputCode::kRelease,x,y); }
// 화면에 실제 존재하는 현재 버튼/메뉴 행만 클릭한다.
bool Click(Client& client,std::string_view label) { const auto point=client.Menu()->ControlPoint(label);if(!point)return false;Press(client,InputCode::kLeftButton,point->x,point->y);return true; }
// 여섯 언어의 실제 고정 버튼 이름이며 입력 명령은 만들지 않는다.
struct Labels { std::string options,import,close,on,enable,disable,replace,cancel,remove,reset; }; // 동일 순서의 화면 문구다.
// 강제 비활성 실행 중 저장 파일의 모든 실제 읽기를 OS 공유 잠금으로 거부한다.
struct ReadLock {
    HANDLE value=INVALID_HANDLE_VALUE; // 검사 자신이 만든 mods.json의 독점 핸들이다.
    void Release(){if(value!=INVALID_HANDLE_VALUE){::CloseHandle(value);value=INVALID_HANDLE_VALUE;}} // 비교 전에 자기 잠금을 반납한다.
    ~ReadLock(){Release();} // 예외/종료에서도 핸들을 남기지 않는다.
};
// 관리 문구와 기존 번역 카탈로그의 Options/Reset All 표시 이름이다.
Labels Words(unsigned language) {
    switch(language){
    case 7:return {"옵션","파일 가져오기","닫기","꺼짐","켜기","끄기","교체","취소","삭제","설정 초기화"};
    case 5:return {"オプション","ファイルを読み込む","閉じる","オフ","有効にする","無効にする","置き換える","キャンセル","削除","すべてリセット"};
    case 3:return {"Optionen","Datei importieren","Schließen","Aus","Aktivieren","Deaktivieren","Ersetzen","Abbrechen","Löschen","Alles zurücksetzen"};
    case 2:return {"Options","Importer un fichier","Fermer","Désactivé","Activer","Désactiver","Remplacer","Annuler","Supprimer","Tout réinitialiser"};
    case 4:return {"Opciones","Importar archivo","Cerrar","Desactivado","Activar","Desactivar","Reemplazar","Cancelar","Eliminar","Restablecer todo"};
    default:return {"Options","Import File","Close","Off","Enable","Disable","Replace","Cancel","Remove","Reset All"};}
}
// 현재 프로세스/UI 스레드의 실제 파일 선택기에만 고정 파일 이름/취소를 보낸다.
class FileDialogs {
public:
    FileDialogs(DWORD uiThread,std::vector<std::optional<std::filesystem::path>> choices):choices_(std::move(choices)),thread_([this,uiThread](std::stop_token stop){HWND previous=nullptr;
        // GetOpenFileNameW의 중첩 메시지 루프를 별도 스레드에서 관찰한다.
        while(!stop.stop_requested()){
            HWND dialog=nullptr;::EnumThreadWindows(uiThread,[](HWND window,LPARAM parameter)->BOOL{wchar_t name[32]{};::GetClassNameW(window,name,32);if(std::wstring_view(name)==L"#32770" && ::IsWindowVisible(window) && (::GetDlgItem(window,0x480)||::GetDlgItem(window,0x47c))) *reinterpret_cast<HWND*>(parameter)=window;return TRUE;},reinterpret_cast<LPARAM>(&dialog));
            if(!dialog)previous=nullptr;
            if(dialog && dialog!=previous){previous=dialog;const auto index=handled_.load();{std::lock_guard guard(mutex_);trace_.Push(Json::MakeObject().Set("class","#32770").Set("thread",static_cast<std::uint32_t>(uiThread)).Set("ownProcess",true).Set("index",index).Set("cancel",index<choices_.size()&&!choices_[index]));}if(index>=choices_.size()){failed_=true;::PostMessageW(dialog,WM_COMMAND,IDCANCEL,0);}else if(!choices_[index]){++handled_;::PostMessageW(dialog,WM_COMMAND,IDCANCEL,0);}else{
                const auto filename=choices_[index]->wstring();DWORD_PTR result=0;::SendMessageTimeoutW(dialog,CDM_SETCONTROLTEXT,0x480,reinterpret_cast<LPARAM>(filename.c_str()),SMTO_ABORTIFHUNG,1000,&result);::SetDlgItemTextW(dialog,0x47c,filename.c_str());++handled_;::PostMessageW(dialog,WM_COMMAND,IDOK,0);
            }}std::this_thread::sleep_for(std::chrono::milliseconds(15));
        }}) {}
    std::size_t Handled()const{return handled_;} // 실제 발견하여 입력한 선택기 수다.
    bool Failed()const{return failed_;} // 예정하지 않은 OS 선택기를 구별한다.
    Json Trace()const{std::lock_guard guard(mutex_);return trace_;} // 실제 OS 선택기의 관찰 사본이다.
private:
    std::vector<std::optional<std::filesystem::path>> choices_; // 고정 검사 파일 또는 취소다.
    std::atomic<std::size_t> handled_{0}; // UI 스레드가 읽는 완료 개수다.
    std::atomic<bool> failed_{false}; // 원하지 않은 별도 창을 조작하지 않고 실패한다.
    mutable std::mutex mutex_; // UI 스레드의 관찰 사본과 선택기 기록을 직렬화한다.
    Json trace_=Json::MakeArray(); // 실제 관찰한 네이티브 선택기의 종류/취소 여부다.
    std::jthread thread_; // 소멸 시 취소/합류하여 Client보다 오래 접근하지 않는다.
};
} // namespace

// 사용법: game-dir user-root result.json language-number import|list|mission|fault|reload|reset|forced|fixed. 전용 사용자 루트만 지정한다.
int main(int argc,char** argv){
    try{
        if(argc!=6){std::cerr<<"game-dir user-root result.json language-number import|list|mission|fault|reload|reset|forced|fixed\n";return 2;}
        const auto game=std::filesystem::absolute(argv[1]);const platform::UserDataRoot user(std::filesystem::absolute(argv[2]));const auto output=std::filesystem::absolute(argv[3]);const auto language=static_cast<unsigned>(std::stoul(argv[4]));const std::string mode=argv[5];const auto words=Words(language);
        if(mode!="import"&&mode!="list"&&mode!="mission"&&mode!="fault"&&mode!="reload"&&mode!="reset"&&mode!="forced"&&mode!="fixed")return 2;
        if(mode!="list"&&language!=0)return 2; // 여섯 언어 목록 외의 고정 순서는 영어 UI 전용이다.
        std::filesystem::create_directories(output.parent_path());platform::ErrorLog::Configure(user.Logs(),"11.01");platform::ErrorLog::CaptureStandardStreams();
        const auto first=output.parent_path()/L"한글 원문 1.nsmod.json",second=output.parent_path()/L"한글 원문 2.nsmod.json";Write(first,Package("ui.good"));Write(second,Package("ui.good","2.0.0"));
        if(mode=="list"){ModStore store(user,Sources().validation);store.Load();if(!store.List().empty())throw std::runtime_error("목록 검사 루트가 비어 있지 않음");for(int index=1;index<=8;++index)store.Install(Package("ui.mod"+std::to_string(index)));} // 최대 목록8개를 실제 파일로 준비한다.
        if(mode=="fault"){ModStore store(user,Sources().validation);store.Load();store.SetEnabled("ui.good",true);store.Install(Package("ui.bad","1.0.0",true));store.SetEnabled("ui.bad",true);} // 실제 미션의 한 모드 오류가 다른 실행기를 끄지 않는지 검사한다.
        if(mode=="forced"||mode=="fixed")Write(ModStatePath(user),"must-not-read-invalid-state"); // 읽으면 검증 오류가 나는 원문이다.
        const auto originalState=std::filesystem::exists(ModStatePath(user))?Read(ModStatePath(user)):std::string{};const auto originalTime=std::filesystem::exists(ModStatePath(user))?std::filesystem::last_write_time(ModStatePath(user)):std::filesystem::file_time_type{}; // 취소/재실행의 불필요한 저장도 감지한다.
        ReadLock readLock;if(mode=="forced"||mode=="fixed"){readLock.value=::CreateFileW(ModStatePath(user).c_str(),GENERIC_READ,0,nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);if(readLock.value==INVALID_HANDLE_VALUE)throw std::runtime_error("강제 비활성 읽기 잠금 실패");}
        if(mode=="reset"){Write(user.CustomMaps()/"keep.fort","custom map");Write(user.Logs()/"keep.log","keep log");} // 초기화가 보존해야 하는 자료다.
        ClientOptions options;options.gameDirectory=game;options.userData=user;options.noAudio=true;options.forceWindow=true;options.frameLimit=3000;options.screenshot=output.parent_path()/"exit.bmp";
        const std::string locale=language==7?"korean":language==5?"japanese":language==3?"german":language==2?"french":language==4?"spanish":"english";
        options.settings="WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;startInFullScreen=0;SCREENW=1024;SCREENH=768;sleepPerLoop=4;currentLanguage="+locale+";languageNumber="+std::to_string(language);
        if(mode=="mission"||mode=="fault"||mode=="reload")options.mission="Tutorial2";
        if(mode=="forced")options.forceModsOff=true; // CLI 고정 입력/오라클이 실제로 설정하는 같은 플래그다.
        if(mode=="fixed")EnableFixedClientTime({16}); // 고정 시각 실행은 별도 플래그 없이도 같은 저장 관문을 닫는다.
        Client client(std::move(options));FileDialogs dialogs(::GetCurrentThreadId(),mode=="import"?std::vector<std::optional<std::filesystem::path>>{first,std::nullopt,second,second,second}:std::vector<std::optional<std::filesystem::path>>{});
        int step=0;std::size_t frame=0;Json trace=Json::MakeArray();auto changed=std::chrono::steady_clock::now();bool sawTwo=false;double firstGame=0; // 오류 전 두 VM과 재개 뒤 실제 경과를 기록한다.
        // 현재 실제 창/저장/실행 수를 함께 남기며 다음 단계를 시작한다.
        const auto advance=[&](Client& current,std::string name){trace.Push(Json::MakeObject().Set("step",step).Set("name",name).Set("frame",frame).Set("active",current.Menu()->Mods().Runner().ActiveCount()).Set("dialogs",dialogs.Handled()));current.Capture(output.parent_path()/(name+".bmp"));Write(output.parent_path()/(name+".tsv"),current.Menu()->Report());++step;changed=std::chrono::steady_clock::now();};
        client.inspectPoll=[](std::uint32_t code)->std::optional<InputEvent>{return InputEvent{code ? code|InputCode::kRelease:0,pointer.x,pointer.y};}; // 원래 폴링의 커서 위치와 클릭 사건을 일치시키며 보유 키는 없다.
        client.beforeInput=[&](Client& current){if((mode=="mission"||mode=="fault"||mode=="reload")&&(step==0||(mode=="mission"&&step==7)))for(const auto label:{"OK","MORE","Go!"})if(Click(current,label))break;}; // 미션 시작의 기존 브리핑만 진행한다.
        client.afterFrame=[&](Client& current){++frame;if(dialogs.Failed())throw std::runtime_error("예정하지 않은 파일 선택기");if(std::chrono::steady_clock::now()-changed>std::chrono::seconds(18)){Write(output.parent_path()/"timeout.tsv",current.Menu()->Report());throw std::runtime_error("GUI 단계 시간 초과: "+std::to_string(step));}
            if(step>0 && mode!="forced" && mode!="fixed" && std::chrono::steady_clock::now()-changed<std::chrono::milliseconds(50))return; // 원본 하위 메뉴의 확장 Idle 두 번과 입력 반납을 기다린다.
            if(mode=="forced"||mode=="fixed"){
                if(step==0&&Click(current,words.options))advance(current,"forced-options");
                else if(step==1&&current.Menu()->ControlPoint(words.reset)){if(current.Menu()->ControlPoint(client::modding::ModManagementLabel(language))||current.Menu()->Mods().Runner().ActiveCount())throw std::runtime_error("강제 비활성 모드 메뉴/VM 노출");advance(current,"forced-no-mods");current.RequestClose();}return;
            }
            if(mode=="fault"||mode=="reload"){
                const auto active=current.Menu()->Mods().Runner().ActiveCount();if(active==2)sawTwo=true;const auto bad=Entry(user,"ui.bad");
                if(step==0&&active==1&&!current.Paused()&&bad&&!(*bad)["enabled"].AsBool()&&(*bad)["lastError"].IsString()){
                    Expect(user,"2.0.0",true);if((*bad)["lastError"].AsString().find("isolated-ui-fault")==std::string::npos)throw std::runtime_error("실제 모드 오류 원인 누락");if(mode=="fault"&&!sawTwo)throw std::runtime_error("오류 이전 두 VM 시작 누락");
                    advance(current,"fault-isolated");if(mode=="reload"){if(sawTwo||Read(ModStatePath(user))!=originalState||std::filesystem::last_write_time(ModStatePath(user))!=originalTime)throw std::runtime_error("재실행이 꺼진 모드를 평가/저장함");current.RequestClose();}else Press(current,27);
                }else if(step==1&&Click(current,words.options))advance(current,"fault-options");
                else if(step==2&&Click(current,client::modding::ModManagementLabel(language)))advance(current,"fault-mods");
                else if(step==3&&Click(current,"ui.bad (Off)"))advance(current,"fault-detail");
                else if(step==4&&current.Menu()->ControlPoint(words.enable)){advance(current,"fault-error-visible");current.RequestClose();}
                return;
            }
            if(mode=="mission"){
                if(step==0&&current.Menu()->Mods().Runner().ActiveCount()==1&&!current.Paused()){Expect(user,"2.0.0",true);firstGame=current.Time().game;advance(current,"mission-start");Press(current,27);}
                else if(step==1&&Click(current,words.options))advance(current,"mission-options");
                else if(step==2&&Click(current,client::modding::ModManagementLabel(language)))advance(current,"mission-mods");
                else if(step==3&&Click(current,"ui.good ("+(language==0?std::string("On"):std::string("켜짐"))+")"))advance(current,"mission-detail");
                else if(step==4&&Click(current,words.disable))advance(current,"mission-disable-click");
                else if(step==5&&current.Menu()->ControlPoint(words.enable)){Expect(user,"2.0.0",false);if(current.Menu()->Mods().Runner().ActiveCount()!=1)throw std::runtime_error("현재 VM이 설정 변경으로 반납됨");advance(current,"current-retained");Click(current,words.close);}
                else if(step==6&&!current.Paused()&&current.Time().game>firstGame+1.5){if(current.Menu()->Mods().Runner().ActiveCount()!=1)throw std::runtime_error("현재 VM 유지 실패");advance(current,"resumed-old-runtime");current.Menu()->StartMission("Tutorial2");}
                else if(step==7&&current.Menu()->HasWorld()&&!current.Paused()&&current.Menu()->Mods().Runner().ActiveCount()==0){advance(current,"next-mission-disabled");current.RequestClose();}
                return;
            }
            if(step==0&&Click(current,words.options))advance(current,"options");
            else if(step==1&&Click(current,mode=="reset"?words.reset:client::modding::ModManagementLabel(language)))advance(current,"opened");
            else if(mode=="reset"){
                if(step==2&&current.Menu()->ControlPoint(words.cancel)){advance(current,"reset-warning");Click(current,words.cancel);}
                else if(step==3&&Click(current,words.options)){if(Read(ModStatePath(user))!=originalState)throw std::runtime_error("초기화 취소가 모드 파일을 바꿈");advance(current,"reset-cancelled");}
                else if(step==4&&Click(current,words.reset))advance(current,"reset-reopened");
                else if(step==5&&Click(current,words.reset))advance(current,"reset-confirmed");
            }else if(mode=="list"&&step==2&&current.Menu()->ControlPoint(words.import)){
                for(int index=1;index<=8;++index)if(!current.Menu()->ControlPoint("ui.mod"+std::to_string(index)+" ("+words.on+")"))throw std::runtime_error("실제 목록8개 중 누락");advance(current,"list-eight");current.RequestClose(); // 실제로 보이는8개 행이 클릭 대상으로 존재해야 한다.
            }else if(mode=="import"){
                if(step==2&&Click(current,words.import))advance(current,"import-click");
                else if(step==3&&current.Menu()->ControlPoint(words.enable)){Expect(user,"1.0.0",false);advance(current,"import-off");Click(current,words.enable);}
                else if(step==4&&current.Menu()->ControlPoint(words.disable)){Expect(user,"1.0.0",true);advance(current,"enabled");Click(current,words.close);}
                else if(step==5&&Click(current,words.options))advance(current,"reopen-options");
                else if(step==6&&Click(current,client::modding::ModManagementLabel(language)))advance(current,"reopen-list");
                else if(step==7&&Click(current,words.import))advance(current,"picker-cancel-click");
                else if(step==8&&dialogs.Handled()==2&&current.Menu()->ControlPoint(words.import)){Expect(user,"1.0.0",true);advance(current,"picker-cancelled");Click(current,words.import);}
                else if(step==9&&current.Menu()->ControlPoint(words.replace)){Expect(user,"1.0.0",true);advance(current,"replace-preview");Click(current,words.cancel);}
                else if(step==10&&current.Menu()->ControlPoint(words.import)){Expect(user,"1.0.0",true);advance(current,"replace-cancelled");Click(current,words.import);}
                else if(step==11&&current.Menu()->ControlPoint(words.replace)){advance(current,"replace-confirm");Click(current,words.replace);}
                else if(step==12&&current.Menu()->ControlPoint(words.enable)){Expect(user,"2.0.0",false);advance(current,"replaced-off");Click(current,words.remove);}
                else if(step==13&&current.Menu()->ControlPoint(words.cancel)){advance(current,"remove-preview");Click(current,words.cancel);}
                else if(step==14&&current.Menu()->ControlPoint(words.enable)){Expect(user,"2.0.0",false);advance(current,"remove-cancelled");Click(current,words.remove);}
                else if(step==15&&current.Menu()->ControlPoint(words.cancel)){advance(current,"remove-confirm");Click(current,words.remove);}
                else if(step==16&&current.Menu()->ControlPoint(words.import)){if(Entry(user,"ui.good"))throw std::runtime_error("삭제 뒤 항목 잔존");advance(current,"removed");Click(current,words.import);}
                else if(step==17&&current.Menu()->ControlPoint(words.enable)){Expect(user,"2.0.0",false);advance(current,"reimport-off");Click(current,words.enable);}
                else if(step==18&&current.Menu()->ControlPoint(words.disable)){Expect(user,"2.0.0",true);advance(current,"ready-for-restart");current.RequestClose();}
            }
        };
        const auto exit=client.Run();const bool success=exit==0&&(mode=="import"?step==19:mode=="list"?step==3:mode=="mission"?step==8:mode=="fault"?step==5:mode=="reload"?step==1:mode=="forced"||mode=="fixed"?step==2:step==6&&client.SettingsResetPending());
        if(mode=="forced"||mode=="fixed"){readLock.Release();if(Read(ModStatePath(user))!=originalState||std::filesystem::last_write_time(ModStatePath(user))!=originalTime)throw std::runtime_error("강제 비활성 실행의 모드 저장 변경");const auto log=platform::ErrorLog::CurrentFile();if(!log.empty()&&Read(log).find("Startup mods")!=std::string::npos)throw std::runtime_error("강제 비활성에서 시작 모드 자료를 조회함");}
        if(mode=="reset"&&success){const auto state=Json::Parse(Read(ModStatePath(user)));if(!state||!(*state)["mods"].Items().empty()||std::filesystem::file_size(user.OptionsFile())||!std::filesystem::is_empty(ModRootPath(user))||Read(user.CustomMaps()/"keep.fort")!="custom map"||Read(user.Logs()/"keep.log")!="keep log")throw std::runtime_error("실제 초기화/종료 뒤 파일 범위 불일치");}
        Write(output,Json::MakeObject().Set("success",success).Set("mode",mode).Set("language",language).Set("steps",step).Set("frames",frame).Set("dialogs",dialogs.Handled()).Set("nativeDialogs",dialogs.Trace()).Set("sawTwo",sawTwo).Set("trace",trace).Dump());std::cout<<"mod-management "<<mode<<" language="<<language<<" step="<<step<<" frames="<<frame<<" dialogs="<<dialogs.Handled()<<'\n';return success?0:2;
    }catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
}
