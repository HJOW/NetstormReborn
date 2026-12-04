// 실제 CPP 메뉴 공장의 자식 기하/현재 조회·serial 입력·부분 생성/반납을 창 없이 관측한다.
#include "client/RawMenuControls.h"
#include "client/RawButtonControls.h"
#include "client/MultiplayerOptionsWindow.h"
#include "client/RawTextEntryControls.h"
#include "client/GameAssets.h"
#include "client/BitmapFont.h"
#include <algorithm>
#include <bit>
#include <filesystem>
#include <iomanip>
#include <iostream>
#include <map>
#include <sstream>
#include <unordered_set>
namespace { // 원문 장치의 독립 입력만 구성하며 결과/배치는 제품이 계산한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 제품의 두 이름공간을 짧게 쓴다.
// 실제 문자열/숨은 BYTE의 전체16진수를 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // NUL과 미작성 꼬리를 지우지 않는다.
// trace 문자열을 줄 구분자와 분리한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 같은 보호 자산/글꼴을 한 번 읽으며 검사에서는 쓰지 않는다.
struct Assets {
    std::filesystem::path root; o::BaseFileSystem files;c::GameAssets game;c::FontStore fonts; // 같은 archive와 실제 글꼴 저장소다.
    Assets():root(std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"originals"),files(root),game(Register(),o::OriginalEdition::Patch1078),fonts(files,"Arial"){} // 생성도 화면/창을 만들지 않는다.
    const o::BaseFileSystem& Register() { files.RegisterArchive(root/"netstorm.tarc");return files; } // 게임 자산보다 먼저 읽기 archive만 등록한다.
    c::PaletteColorTable Palette() const { std::array<std::uint32_t,256> logical{};for(unsigned index=0;index<256;++index){const auto color=game.Palette().Color(static_cast<std::uint8_t>(index));logical[index]=color.red|(std::uint32_t(color.green)<<8)|(std::uint32_t(color.blue)<<16);}return c::BuildPaletteColorTable(logical,o::OriginalEdition::Patch1078); } // 제품 팔레트 계산을 그대로 부른다.
};
// 파생 메뉴가 소유한 같은 노드와 편집 노드만 공개 API에서 조회한다.
c::GumpCreateNode* Node(c::RawMenuControls& menus,std::uint32_t token) { if(auto* node=menus.Node(token))return node;if(auto* entries=menus.TextEntryControls())return entries->Node(token);return nullptr; }
// 외부 화면 루트와 창 내 역할만 식별하고 호스트 포인터 숫자는 링크 의미로 바꾼다.
std::string Role(const std::map<std::uint32_t,std::string>& roles,std::uint32_t token,std::uint32_t screen) { if(!token)return "none";if(token==screen)return "screen";const auto found=roles.find(token);return found==roles.end()?"other":found->second; }
// 한 사례의 실제 공장/입력/갱신과 현재 모든 자식을 관측한다.
void Run(Assets& assets,const std::string& name) {
    const int width=name=="ratio640"?640:name.starts_with("ratio1280")?1280:1024,height=name=="ratio640"?480:name=="ratio1280x720"?720:name=="ratio1280x800"?800:name=="ratio1280x960"?960:name=="ratio1280x1024"?1024:768;
    c::RawButtonControls buttons(o::OriginalEdition::Patch1078);c::RawMenuHooks hooks;hooks.readInt=[](auto,std::int32_t& value){value=0;};hooks.sound=[](auto){};hooks.command=[](auto,auto,auto){};hooks.poll=[](auto){return c::InputEvent{c::InputCode::kRelease,0,0};};hooks.cursor=[](auto){};hooks.gameSeconds=[] {return 0.0;};hooks.wallSeconds=[] {return 0.0;};
    auto& menus=buttons.EnableMenus(assets.game,assets.fonts,std::move(hooks));const auto palette=assets.Palette();menus.SetPalette(palette);const auto& type=assets.game.Find("fortGump");const auto frame=assets.game.FrameIndex(type,"A00",0);const auto metrics=assets.game.Shapes().SquidMetrics(type.block,frame);buttons.SetControls({}, {},width,height,{static_cast<std::uint32_t>(type.block+70),static_cast<std::uint32_t>(frame),metrics.width,metrics.height,c::ButtonColors(palette)});
    std::string trace,fort="LocalFort",player=name=="unnamed"?"Unnamed":name=="unnamed-case"?"uNnAmEd":"Local Host",server="127.0.0.1";unsigned fortReads{};std::uint32_t token{},handled{};bool failed=false;
    if(name=="unnamed-nul")player=std::string("Unnamed\0Tail",12); // C문자열 비교와 현재 표시 입력의 길이를 구별한다.
    // 현재 번역/값의 호출 순서만 기록한다.
    c::MultiplayerOptionsWindowContext context;context.editor.now=[] {return 0.0;};
    context.translate=[&](auto text){trace+="T"+Hex(text)+";";if(name=="missing-format"&&text.find("%s")!=text.npos)return std::string("NO MARKER");if(name=="translated"&&text=="Connect!")return std::string("Connect to Server");if(name=="translated"&&text=="Cancel")return std::string("Go Back");return std::string(text);};
    context.fortName=[&]{++fortReads;const auto value=name=="getter-change"&&fortReads>1?std::string("ChangedFort"):fort;trace+="F"+Hex(value)+";";return value;};context.playerName=[&]{trace+="P"+Hex(player)+";";return player;};context.serverName=[&]{trace+="N"+Hex(server)+";";return server;};context.rememberFort=[&](auto value){trace+="R"+Hex(value)+";";};context.special=[&]{trace+="X;";return name=="special";};
    context.action=[&](auto action){trace+="A"+std::to_string(static_cast<unsigned>(action))+";";if(name=="action-failure")throw 1;if(name=="action-refresh")menus.RefreshMultiplayerOptions(token);};
    if(name=="missing-fort")context.fortName={};if(name=="missing-player")context.playerName={};if(name=="missing-server")context.serverName={};if(name=="missing-remember")context.rememberFort={};if(name=="missing-translate")context.translate={};if(name=="missing-action")context.action={};
    if(name=="missing-clock")context.editor.now={};if(name=="no-special")context.special={}; // 생략 가능한 외곽 장치의 실제 분기를 관측한다.
    try {
        auto secondContext=context;token=menus.ShowMultiplayerOptions(std::move(context));if(name=="double")token=menus.ShowMultiplayerOptions(std::move(secondContext));
        if(name=="refresh"||name=="refresh3"){fort="NextFort";player="Opponent Bot";server="localhost";for(unsigned repeat=0;repeat<(name=="refresh3"?3U:1U);++repeat)menus.RefreshMultiplayerOptions(token);} // 같은 노드의 현재값만 바꾼다.
        if(name=="event-c8"||name=="event-6d")handled=menus.Handle(token,name=="event-c8"?0x020000c8U:0x0200006dU,0,0);
        if(name.starts_with("choose-")||name=="subscriber"||name=="connect"||name=="cancel"||name=="wrong-serial"||name=="high-bits"||name=="action-failure"||name=="action-refresh"){
            const auto& root=*static_cast<c::MultiplayerOptionsWindowNode*>(menus.Node(token));const auto selected=name=="choose-name"?root.arrows[1]:name=="choose-server"?root.arrows[2]:name=="choose-protocol"?root.arrows[3]:name=="subscriber"?root.subscriber:name=="connect"||name=="action-failure"?root.connect:name=="cancel"?root.cancel:root.arrows[0];handled=menus.Handle(token,name=="high-bits"?0x8200002cU:0x0200002cU,name=="wrong-serial"?0xffffffffU:buttons.GumpSerial(selected),17);
        }
    }catch(...){failed=true;}
    if(!token)for(std::uint32_t candidate=1;candidate<2048;++candidate){auto* node=Node(menus,candidate);if(node&&node->vtable==0x00515c88U){token=candidate;break;}} // 부분 생성도 공개 실제 노드에서 찾는다.
    std::array<std::uint32_t,15> tokens{};const auto* root=token?static_cast<c::MultiplayerOptionsWindowNode*>(menus.Node(token)):nullptr;
    if(root){tokens={token,root->decoration,root->title,root->entry,root->labels[0],root->labels[1],root->labels[2],root->labels[3],root->arrows[0],root->arrows[1],root->arrows[2],root->arrows[3],root->connect,root->cancel,root->subscriber};}
    const std::array<std::string,15> names{"window","decoration","title","entry","label0","label1","label2","label3","arrow0","arrow1","arrow2","arrow3","connect","cancel","subscriber"};std::map<std::uint32_t,std::string> roles;for(unsigned index=0;index<tokens.size();++index)if(tokens[index])roles.emplace(tokens[index],names[index]); // 살아 있는 역할만 대응시킨다.
    std::cout<<"case\t"<<name<<'\t'<<failed<<'\t'<<handled<<'\t'<<(trace.empty()?"-":Hex(trace))<<'\n';
    for(unsigned index=0;index<tokens.size();++index){const auto* node=Node(menus,tokens[index]);std::cout<<"node\t"<<names[index]<<'\t'<<(node?1:0);if(node){std::cout<<'\t'<<node->vtable<<'\t'<<node->flags<<'\t'<<node->depth<<'\t'<<node->secondaryDepth<<'\t'<<node->alignFlags<<'\t'<<node->command<<'\t'<<node->serial-root->serial;for(const auto value:{node->x,node->y,node->width,node->height,node->scale,node->baseWidth,node->baseHeight})std::cout<<'\t'<<std::bit_cast<std::uint32_t>(value);for(auto link:{node->parent,node->child,node->previous,node->next})std::cout<<'\t'<<Role(roles,link,buttons.RootToken());for(auto word:node->textContext)std::cout<<'\t'<<word;}std::cout<<'\n';} // 원문의 같은 필드만 관측한다.
    auto* entry=root&&root->entry?menus.TextEntryControls()->Node(root->entry):nullptr;std::cout<<"entry\t"<<(entry?1:0);if(entry){std::array<char,256> bytes;bytes.fill(static_cast<char>(0xaa));menus.TextEntryControls()->Backend().CopyText(root->entry,bytes);std::cout<<'\t'<<entry->maxLength<<'\t'<<entry->multiline<<'\t'<<Hex({reinterpret_cast<const std::uint8_t*>(bytes.data()),bytes.size()});}std::cout<<'\n';
}
}
// 실제 공장의 독립 입력을 고정 순서로 호출하며 화면/게임은 실행하지 않는다.
int main() { try{Assets assets;for(const auto name:{"normal","ratio640","ratio1280x720","ratio1280x800","ratio1280x960","ratio1280x1024","unnamed","unnamed-case","unnamed-nul","special","no-special","translated","getter-change","refresh","refresh3","event-c8","event-6d","double","choose-fort","choose-name","choose-server","choose-protocol","subscriber","connect","cancel","wrong-serial","high-bits","action-failure","action-refresh","missing-format","missing-fort","missing-player","missing-server","missing-remember","missing-translate","missing-action","missing-clock"})Run(assets,name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
