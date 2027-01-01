// "Twisted Tide" 스테이지 자료의 해석과 시작 자료 작성이다. (2026-12-30 CP1595: 21차 캠페인)
#include "client/KeepIslandStages.h"
#include "client/SkirmishSetup.h"
#include "o/AiDifficulty.h"
#include "o/OriginalText.h"
#include "platform/Json.h"
#include <algorithm>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandData 형식의 함수 본문이 있다.
namespace netstorm::client {
namespace { // 이 파일의 JSON 읽기 도우미다.
using platform::Json;
// 없는 값을 조용히 0으로 쓰지 않도록 필요한 멤버를 확인하며 읽는다.
const Json& Member(const Json& owner,std::string_view key) { const auto& value=owner[key];if (value.IsNull()) throw std::runtime_error("Twisted Tide 자료에 값이 없습니다: "+std::string(key));return value; }
int Integer(const Json& owner,std::string_view key) { return static_cast<int>(Member(owner,key).AsInt()); } // 정수 멤버다.
double Real(const Json& owner,std::string_view key) { return Member(owner,key).AsDouble(); } // 실수 멤버다.
// 두 수로 된 칸이다.
KeepIslandCell Cell(const Json& value) { if (value.Items().size()!=2) throw std::runtime_error("Twisted Tide 칸 좌표 형식 오류");return {static_cast<int>(value.Items()[0].AsInt()),static_cast<int>(value.Items()[1].AsInt())}; }
// 겉모습 하나를 읽는다.
KeepIslandLook Look(const Json& value) {
    KeepIslandLook look;const auto& tint=Member(value,"tint").Items();if (tint.size()!=3) throw std::runtime_error("Twisted Tide 색 형식 오류");
    for (std::size_t index=0;index<3;++index) look.tint[index]=static_cast<int>(tint[index].AsInt()); // 세 색 성분이다.
    look.mix=Real(value,"mix");look.scale=Real(value,"scale");look.stretch=Real(value,"stretch");look.wobble=Real(value,"wobble");return look;
}
// 문자열 배열을 읽는다.
std::vector<std::string> Names(const Json& value) { std::vector<std::string> result;for (const auto& item:value.Items()) result.push_back(item.AsString());return result; }
// 이름과 정수로 된 객체를 읽는다.
std::vector<std::pair<std::string,int>> Numbers(const Json& value) { std::vector<std::pair<std::string,int>> result;for (const auto& [name,item]:value.Members()) result.emplace_back(name,static_cast<int>(item.AsInt()));return result; }
// 공통 규칙을 읽는다.
KeepIslandRules Rules(const Json& value) {
    KeepIslandRules rules;rules.killRewardPercent=Integer(value,"killRewardPercent");rules.hpPerWave=Real(value,"hpPerWave");rules.firstCountdown=Real(value,"firstCountdown");rules.nextCountdown=Real(value,"nextCountdown");
    const auto& spawn=Member(value,"spawn");rules.spawn={Real(spawn,"pace"),Real(spawn,"minGap"),std::max(1,Integer(spawn,"restEvery")),Real(spawn,"restSeconds"),Integer(spawn,"airSpread")};
    const auto& late=Member(value,"hpPerWaveLate");rules.lateAfter=Integer(late,"after");rules.latePercent=Real(late,"percent");
    const auto& upgrade=Member(value,"upgrade");rules.upgrade={Integer(upgrade,"maxLevel"),Real(upgrade,"percent"),Real(upgrade,"costPercent"),Real(upgrade,"rangePercent"),Integer(upgrade,"rangeMaxLevel"),Real(upgrade,"seconds"),Numbers(Member(upgrade,"linearDamage"))};
    for (const auto& item:Member(value,"difficultyHp").Items()) rules.difficultyHp.push_back(item.AsDouble()); // 다섯 난이도 순서다.
    for (const auto& item:Member(value,"difficultyMoney").Items()) rules.difficultyMoney.push_back(static_cast<int>(item.AsDouble())); // 다섯 난이도 순서다.
    if (rules.difficultyHp.size()!=5 || rules.difficultyMoney.size()!=5) throw std::runtime_error("Twisted Tide 난이도 배율과 시작 자금은 다섯 개여야 합니다");
    rules.prices=Numbers(Member(value,"prices"));rules.workshopLevels=Numbers(Member(value,"workshopLevels"));rules.forbidden=Names(Member(value,"forbidden"));rules.bridgeLook=Look(Member(value,"bridgeLook"));return rules;
}
// 스테이지 하나를 읽고 묶음이 가리키는 종류·단계·갈래가 있는지 확인한다.
KeepIslandStage Stage(const Json& value,const KeepIslandData& data) {
    KeepIslandStage stage;stage.id=Member(value,"id").AsString();stage.hiddenRows=Integer(value,"hiddenRows");stage.temple=Cell(Member(value,"temple"));
    const auto& island=Member(value,"island");stage.pattern=Integer(island,"pattern");stage.rotation=Integer(island,"rotation");stage.column=Integer(island,"column");stage.row=Integer(island,"row");stage.seed=Integer(island,"seed");
    const auto& workshops=Member(value,"workshops"); // 객체는 이름순으로 저장되므로 자료의 순서(썬·윈드·레인·썬더)로 다시 늘어놓아 유닛 번호가 다른 판본과 같은 순서가 되게 한다.
    // 정해진 순서(썬·윈드·레인·썬더)로 워크샾 배치 칸을 읽어 담는다.
    for (const auto* name:{"sunFactory","windFactory","rainFactory","thunderFactory"}) if (workshops.Has(name)) stage.workshops.emplace_back(name,Cell(workshops[name]));
    if (stage.workshops.size()!=workshops.Members().size()) throw std::runtime_error("Twisted Tide 모르는 워크샾");
    // 간헐천마다 칸과 매장량이다.
    for (const auto& item:Member(value,"geysers").Items()) { const auto& cells=item.Items();if (cells.size()!=3) throw std::runtime_error("Twisted Tide 간헐천 형식 오류");stage.geysers.push_back({static_cast<int>(cells[0].AsInt()),static_cast<int>(cells[1].AsInt()),static_cast<int>(cells[2].AsInt())}); }
    // 갈래마다 두 칸 이상의 꺾이는 점이다.
    for (const auto& path:Member(value,"paths").Items()) { std::vector<KeepIslandCell> cells;for (const auto& item:path.Items()) cells.push_back(Cell(item));if (cells.size()<2) throw std::runtime_error("Twisted Tide 경로 형식 오류");stage.paths.push_back(std::move(cells)); }
    for (const auto& item:Member(value,"stubs").Items()) stage.stubs.push_back(Cell(item)); // 곁가지 칸이다.
    // 웨이브마다 묶음 목록이다.
    for (const auto& wave:Member(value,"waves").Items()) {
        std::vector<KeepIslandGroup> groups;
        for (const auto& item:wave.Items()) { // 묶음 하나씩이다.
            KeepIslandGroup group{Member(item,"unit").AsString(),Integer(item,"tier"),Integer(item,"count"),Integer(item,"path"),Real(item,"gap"),Real(item,"delay")};
            if (!data.units.contains(group.unit) || group.tier<0 || group.tier>=static_cast<int>(data.tiers.size()) || group.path<0 || group.path>=static_cast<int>(stage.paths.size()) || group.count<1) throw std::runtime_error("Twisted Tide 웨이브 묶음 오류: "+stage.id);
            groups.push_back(std::move(group));
        }
        stage.waves.push_back(std::move(groups));
    }
    if (stage.id.empty() || stage.paths.empty() || stage.waves.empty()) throw std::runtime_error("Twisted Tide 스테이지 형식 오류");return stage;
}
// 구분자와 대소문자를 통일한 경로다.
std::string PathKey(std::string_view path) { auto key=o::AsciiLower(path);std::replace(key.begin(),key.end(),'\\','/');return key; }
}
const std::vector<KeepIslandGroup>& KeepIslandStage::Groups(int wave) const {
    const int count=static_cast<int>(waves.size());if (wave<count || !endless) return waves.at(static_cast<std::size_t>(wave));
    const int from=endless->repeatFrom-1;return waves.at(static_cast<std::size_t>(from+(wave-count)%(count-from)));
}
const KeepIslandStage* KeepIslandData::Find(std::string_view name) const { const auto wanted=o::AsciiLower(name);const auto found=std::find_if(stages.begin(),stages.end(),[&](const auto& stage) { return o::AsciiLower(stage.id)==wanted; });return found==stages.end() ? nullptr : &*found; }
// 형식 번호 1만 받는다.
std::shared_ptr<const KeepIslandData> ParseKeepIslandStages(std::span<const std::uint8_t> bytes,std::span<const std::uint8_t> endless) {
    const auto root=Json::Parse({reinterpret_cast<const char*>(bytes.data()),bytes.size()});if (!root || (*root)["format"].AsInt()!=1) throw std::runtime_error("Twisted Tide 스테이지 자료 형식 오류");
    auto data=std::make_shared<KeepIslandData>();data->rules=Rules(Member(*root,"rules"));
    for (const auto& [name,item]:Member(*root,"units").Members()) data->units.emplace(name,KeepIslandUnit{Member(item,"kind").AsString()=="air",Real(item,"hp"),Real(item,"speed"),Real(item,"damage"),Real(item,"value")}); // 적 종류다.
    for (const auto& item:Member(*root,"tiers").Items()) data->tiers.push_back({Real(item,"hp"),Real(item,"speed"),Real(item,"damage"),Real(item,"value"),Look(Member(item,"look"))}); // 단계다.
    for (const auto& item:Member(*root,"stages").Items()) data->stages.push_back(Stage(item,*data)); // 스테이지다.
    if (data->stages.empty()) throw std::runtime_error("Twisted Tide 스테이지가 없습니다");if (endless.empty()) return data;
    // 무한 모드의 자료는 스테이지 하나이며 되풀이 규칙이 웨이브 수 안에 있어야 한다. (2027-01-01 CP1612: CP-KYIS-9)
    const auto extra=Json::Parse({reinterpret_cast<const char*>(endless.data()),endless.size()});if (!extra || (*extra)["format"].AsInt()!=1) throw std::runtime_error("Twisted Tide 무한 모드 자료 형식 오류");
    const auto& item=Member(*extra,"stage");const auto& rule=Member(item,"endless");auto stage=Stage(item,*data);stage.endless=KeepIslandEndless{Integer(rule,"repeatFrom"),Real(rule,"hpPercent"),Integer(rule,"hpLimit")};
    if (stage.endless->repeatFrom<1 || stage.endless->repeatFrom>static_cast<int>(stage.waves.size()) || !(stage.endless->hpPercent>0) || stage.endless->hpLimit<=0) throw std::runtime_error("Twisted Tide 무한 모드 규칙 오류");
    data->stages.push_back(std::move(stage));return data;
}
// 이름이 keepisland1~7 꼴의 Twisted Tide 미션 이름인지 돌려준다.
bool IsKeepIslandMissionName(std::string_view name) { const auto text=o::AsciiLower(name);return text.size()==11 && text.starts_with("keepisland") && text.back()>='1' && text.back()<='7'; }
// 0은 아주 쉬움, 4는 아주 어려움이다.
int KeepIslandDifficultyIndex(std::uint32_t value) {
    switch (o::AiDifficultyFromValue(value)) { case o::AiDifficulty::VeryEasy:return 0;case o::AiDifficulty::Easy:return 1;case o::AiDifficulty::Hard:return 3;case o::AiDifficulty::VeryHard:return 4;default:return 2; }
}
// 타입 번호 순서로 이어 붙인다.
std::string KeepIslandTechnology(std::span<const o::RiftTypeRecord> types,const KeepIslandRules& rules) {
    std::string result;
    // 금지 유닛이 아닌, 만들 수 있는 종류만 고른다.
    for (const auto& type:types) {
        const auto name=o::AsciiLower(type.name);if (name.empty() || type.group==o::kTypeNoGroup || std::any_of(rules.forbidden.begin(),rules.forbidden.end(),[&](const auto& item) { return o::AsciiLower(item)==name; })) continue;
        if (!result.empty()) result+=';';result+=type.name;
    }
    return result;
}
// 시작 자금, 기술, 금지 목록을 담은 미션 Header 섹션 문자열을 만든다.
std::string BuildKeepIslandHeader(const KeepIslandRules& rules,std::string_view technology,int difficulty) {
    auto header="[Header]\nmissionType=\"Tutorial\"\nmissionNumber=1\nmyStartMoney="+std::to_string(rules.difficultyMoney.at(static_cast<std::size_t>(difficulty)))+"\nmyTech=\""+std::string(technology)+"\"\n";
    if (rules.forbidden.empty()) return header;header+="techAllowed=\"deny";for (const auto& name:rules.forbidden) header+=';'+name;return header+"\"\n"; // 금지 목록이 없으면 줄을 만들지 않는다.
}
// Territory 섹션의 첫 기록에 [패턴|회전, 소유자 1, 행/열, 씨앗, 0, 0]을 쓴다.
std::vector<std::uint8_t> MakeKeepIslandWorldFort(std::span<const std::uint8_t> baseFort,const KeepIslandStage& stage) {
    constexpr int kTerritorySection=6;auto fort=MakeSkirmishEmptyWorldFort(baseFort);if (fort.empty()) return fort;std::size_t position=2;
    for (int section=0;section<kTerritorySection;++section) position+=static_cast<std::size_t>(fort[position])|(static_cast<std::size_t>(fort[position+1])<<8); // 앞의 섹션을 길이만큼 건너뛴다.
    const std::array<std::uint8_t,6> record{static_cast<std::uint8_t>(stage.pattern|(stage.rotation<<6)),1,static_cast<std::uint8_t>(((stage.row-1)<<4)|(stage.column-1)),static_cast<std::uint8_t>(stage.seed),0,0};
    std::copy(record.begin(),record.end(),fort.begin()+static_cast<std::ptrdiff_t>(position+2));return fort;
}
// BOM을 앞에 유지한 채 머리말 문자열을 본문 앞에 끼워 넣는다.
std::vector<std::uint8_t> JoinKeepIslandScript(std::string_view header,std::span<const std::uint8_t> body) {
    const std::ptrdiff_t mark=body.size()>=3 && body[0]==0xef && body[1]==0xbb && body[2]==0xbf ? 3 : 0;std::vector<std::uint8_t> joined(body.begin(),body.begin()+mark);
    joined.insert(joined.end(),header.begin(),header.end());joined.insert(joined.end(),body.begin()+mark,body.end());return joined;
}
// 빈 월드 fort와 머리말을 덧붙인 스크립트를 돌려주는 파일 읽기 함수를 만든다.
o::ConfigInterface::FileReader MakeKeepIslandFileSource(const KeepIslandStage& stage,std::function<std::string()> header,std::vector<std::uint8_t> emptyWorld,std::string fortPath,o::ConfigInterface::FileReader read) {
    return [header=std::move(header),fort=std::move(emptyWorld),fortKey=PathKey(fortPath),stem="/"+o::AsciiLower(stage.id)+".",read=std::move(read)](std::string_view path)->std::optional<std::vector<std::uint8_t>> {
        const auto wanted=PathKey(path);if (wanted==fortKey) return fort;
        if (wanted.find(stem)==wanted.npos || wanted.ends_with(".fort")) return std::nullopt;const auto body=read(path);
        return body && !body->empty() ? std::optional(JoinKeepIslandScript(header(),*body)) : std::nullopt;
    };
}
}
