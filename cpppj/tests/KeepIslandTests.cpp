// 21차 캠페인 "Twisted Tide"의 자료·웨이브·문구·업그레이드·겉모습 규칙을 게임 실행 없이 검사한다. 같은 자료를 읽는 webpj의 keep-island.test.mjs와 같은 기대값을 쓴다.
// 실제 월드의 배치·이동·승패는 cpppj/tools/cpp_keep_island_run.py와 dotnetpj의 확인 도구가 본다. (2026-12-30 CP1595)
#include "TestSupport.h"
#include "client/KeepIslandDistortion.h"
#include "client/KeepIslandText.h"
#include "client/KeepIslandWorld.h"
#include "client/KoreanResources.h"
#include "client/ProductPresentation.h"
#include "o/BaseFile.h"
#include "o/OriginalText.h"
#include <cmath>
#include <filesystem>
#include <set>

using namespace netstorm::client;
using netstorm::o::Sid;

namespace { // 이 파일의 검사 도우미다.
// 저장소 루트를 위쪽 폴더에서 찾는다.
std::filesystem::path Repository() { for (auto path=std::filesystem::current_path();;path=path.parent_path()) { if (std::filesystem::exists(path/"assets/keep-your-island/stages.json")) return path;if (path==path.parent_path()) return {}; } }
// 네 판본이 같이 읽는 실제 자료다.
const KeepIslandData& Data() { static const auto data=ParseKeepIslandStages(netstorm::o::ReadFileBytes(Repository()/"assets/keep-your-island/stages.json"));return *data; }
// 무한 모드까지 읽은 실제 자료다. (2027-01-01 CP1612: CP-KYIS-9)
const KeepIslandData& Full() { static const auto data=ParseKeepIslandStages(netstorm::o::ReadFileBytes(Repository()/"assets/keep-your-island/stages.json"),netstorm::o::ReadFileBytes(Repository()/"assets/keep-your-island/endless.json"));return *data; }
// 한 묶음이다. 이름은 시험에 필요 없어 a를 쓴다.
KeepIslandGroup Group(int count=1,int path=0,double gap=1,double delay=0) { return {"a",0,count,path,gap,delay}; }
// 소수 셋째 자리로 맞춘 출현 시각이다.
std::vector<double> Times(std::vector<KeepIslandGroup> groups,const KeepIslandSpawnRules& rules) { std::vector<double> result;for (const auto& item:KeepIslandSpawnList(groups,rules)) result.push_back(std::round(item.at*1000)/1000);return result; }
}

// 여섯 스테이지의 웨이브 수·적 수·경로가 계약과 같아야 한다. 적 수는 dotnetpj·webpj 확인 도구의 기대 처치 수와 같다.
TEST_CASE(KeepIsland_StagesMatchContract) {
    const auto& data=Data();CHECK(data.stages.size()==6 && data.tiers.size()==5 && data.units.size()==9 && (data.rules.difficultyMoney==std::vector<int>{3000,2500,2000,1500,1000}) && data.rules.killRewardPercent==25);
    constexpr std::array<int,6> kWaves{10,20,40,30,20,40},kEnemies{285,747,1728,1290,501,2322},kPaths{1,1,1,2,1,4};
    for (std::size_t index=0;index<6;++index) { // 스테이지마다 웨이브·적·갈래를 센다.
        // 스테이지의 모든 웨이브에 든 적 수를 합한다.
        const auto& stage=data.stages[index];int enemies=0;for (const auto& wave:stage.waves) for (const auto& group:wave) enemies+=group.count;
        CHECK(stage.id=="KeepIsland"+std::to_string(index+1) && static_cast<int>(stage.waves.size())==kWaves[index] && enemies==kEnemies[index] && static_cast<int>(stage.paths.size())==kPaths[index]);
        CHECK(stage.workshops.size()==4 && stage.workshops.front().first=="sunFactory" && !KeepIslandCells(stage.paths).empty());
    }
    CHECK(data.Find("KEEPISLAND3")==&data.stages[2] && !data.Find("KeepIsland7") && IsKeepIslandMissionName("keepisland6") && IsKeepIslandMissionName("KeepIsland7") && !IsKeepIslandMissionName("KeepIsland8") && !IsKeepIslandMissionName("KeepIsland0") && !IsKeepIslandMissionName("KeepIsland"));
    CHECK(KeepIslandDifficultyIndex(4)==0 && KeepIslandDifficultyIndex(1)==1 && KeepIslandDifficultyIndex(0)==2 && KeepIslandDifficultyIndex(3)==3 && KeepIslandDifficultyIndex(5)==4);
}
// 자료의 시각을 1.5배로 늘리고 같은 길은 0.6초 이상 띄우며 10마리마다 1초를 더 쉰다.
TEST_CASE(KeepIsland_SpawnPacing) {
    const auto& rules=Data().rules.spawn;const auto list=Times({Group(21)},rules);CHECK(list[0]==0 && list[1]==1.5 && list[9]==13.5 && list[10]==16 && list[19]==29.5 && list[20]==32);
    CHECK((Times({Group(),Group()},rules)==std::vector<double>{0,0.6}) && (Times({Group(),Group(1,1)},rules)==std::vector<double>{0,0}));
    // 실제 웨이브 160개에서 수가 그대로이고 같은 길의 간격과 쉬는 시간이 지켜진다.
    for (const auto& stage:Data().stages) for (const auto& wave:stage.waves) {
        // 웨이브마다 생성 목록을 만들어 수와 시간 간격을 확인한다.
        const auto spawns=KeepIslandSpawnList(wave,rules);std::map<int,double> last;std::size_t count=0;for (const auto& group:wave) count+=static_cast<std::size_t>(group.count);CHECK(spawns.size()==count);
        // 같은 길의 간격은 0.6초 이상이고 10마리 묶음 사이에는 1초를 쉬는지 확인한다.
        for (std::size_t index=0;index<spawns.size();++index) { const auto& item=spawns[index];if (last.contains(item.path)) CHECK(item.at-last[item.path]>0.599);last[item.path]=item.at;if (index) CHECK(item.at-spawns[index-1].at>=(index%10 ? 0 : 0.999)); }
    }
}
// 첫 카운트다운 180초, 다음부터 30초이며 전멸 뒤에만 넘어간다. 신전이 무너지면 바로 지고, 이긴 뒤에는 바뀌지 않는다.
TEST_CASE(KeepIsland_WaveProgress) {
    KeepIslandStage stage;stage.waves={{Group(2)},{Group(2)}};const auto& rules=Data().rules;int spawned=0;KeepIslandWaves waves(stage,rules,[&](const auto&) { ++spawned; });
    CHECK(waves.Countdown()==180);waves.Advance(179);CHECK(waves.Phase()==KeepIslandPhase::Countdown);waves.Advance(1);CHECK(waves.Phase()==KeepIslandPhase::Wave);waves.Advance(5);CHECK(spawned==2 && waves.Remaining()==2);
    waves.EnemyKilled();waves.Advance(0);CHECK(waves.Phase()==KeepIslandPhase::Wave);waves.EnemyArrived();waves.Advance(0);CHECK(waves.Phase()==KeepIslandPhase::Countdown && waves.Wave()==1 && waves.Countdown()==30 && waves.Kills()==1);
    CHECK(waves.StartNow() && !waves.StartNow());waves.Advance(3);waves.EnemyKilled();waves.EnemyKilled();waves.Advance(0);CHECK(waves.Phase()==KeepIslandPhase::Won && waves.Kills()==3);waves.TempleLost();CHECK(waves.Phase()==KeepIslandPhase::Won);
    KeepIslandWaves lost(stage,rules,[](const auto&) {});lost.StartNow();lost.Advance(1);lost.TempleLost();CHECK(lost.Phase()==KeepIslandPhase::Lost && lost.Finished());lost.EnemyKilled();CHECK(lost.Phase()==KeepIslandPhase::Lost);
    constexpr std::array<std::pair<int,double>,8> kHp{{{0,1},{1,1.06},{4,1.24},{5,1.32},{9,1.64},{19,2.44},{29,3.24},{39,4.04}}};for (const auto& [wave,scale]:kHp) CHECK_NEAR(KeepIslandWaveHp(wave,rules),scale,1e-9); /* 다섯째까지 6%씩, 그 뒤로 8%씩 는다. */ CHECK(KeepIslandClock(754.9)=="12:35" && KeepIslandClock(0)=="0:00" && KeepIslandClock(0.1)=="0:01");
}
// 꺾이는 점은 두 번 넣어 제자리에서 돌고, 갈래가 겹치는 칸은 한 번만 센다.
TEST_CASE(KeepIsland_RouteAndCells) {
    const std::vector<KeepIslandCell> path{{1,1},{1,3},{4,3}};const auto route=BuildKeepIslandRoute(path);CHECK(route.points.size()==4 && route.points[1].y==3 && route.points[2].x==1 && route.points[3].x==4 && (route.directions==std::vector<std::int32_t>{4,4,2,2}));
    CHECK(KeepIslandCells({{{1,1},{1,3}},{{0,3},{1,3}}}).size()==4);
}
// 머리말은 BOM 뒤에 들어가고 금지 유닛은 시작 기술과 허용 목록에서 빠진다. 가상 파일은 자기 스테이지의 대본과 월드만 내준다.
TEST_CASE(KeepIsland_StartFiles) {
    const auto& data=Data();std::vector<netstorm::o::RiftTypeRecord> types(3);types[0].name="bulf";types[0].group=1;types[1].name="rainFence";types[1].group=6;types[2].name="island";
    const auto header=BuildKeepIslandHeader(data.rules,KeepIslandTechnology(types,data.rules),2);CHECK(header.find("myTech=\"bulf\"")!=header.npos && header.find("myStartMoney=2000\n")!=header.npos && header.find("techAllowed=\"deny;")!=header.npos && header.find(";rainFence")!=header.npos);
    const std::array<std::uint8_t,4> body{0xef,0xbb,0xbf,'A'};const auto joined=JoinKeepIslandScript("H",body);CHECK((joined==std::vector<std::uint8_t>{0xef,0xbb,0xbf,'H','A'}));
    constexpr std::array<int,5> kMoney{3000,2500,2000,1500,1000};for (int level=0;level<5;++level) CHECK(BuildKeepIslandHeader(data.rules,"",level).find("myStartMoney="+std::to_string(kMoney[static_cast<std::size_t>(level)])+"\n")!=std::string::npos); // 난이도마다 시작 자금이 다르다.
    std::string mark="H";const auto source=MakeKeepIslandFileSource(data.stages[0],[&mark] { return mark; },{1,2},"\\D\\KeepIsland1.fort",[](auto) { return std::optional(std::vector<std::uint8_t>{'B'}); });
    CHECK((source("d/keepisland1.fort")==std::nullopt) && (*source("\\d\\KEEPISLAND1.FORT")==std::vector<std::uint8_t>{1,2}) && (*source("\\D\\KeepIsland1.korean")==std::vector<std::uint8_t>{'H','B'}) && !source("\\D\\other.korean") && !source("\\D\\KeepIsland2.korean"));
    mark="N";CHECK((*source("\\D\\KeepIsland1.korean")==std::vector<std::uint8_t>{'N','B'})); // 다시 시작하면 머리말을 새로 만든다. (2026-12-30 CP1601)
}
// 섬 기록 하나만 있는 월드 fort다. 원본 바탕 요새가 있을 때만 확인한다.
TEST_CASE(KeepIsland_WorldFort) {
    const auto path=Repository()/"assets/game-data/d/FWOS9.fort";if (!std::filesystem::exists(path)) return;const auto& stage=Data().stages[0];const auto fort=MakeKeepIslandWorldFort(netstorm::o::ReadFileBytes(path),stage);CHECK(!fort.empty());
    std::size_t position=2;for (int section=0;section<6;++section) position+=static_cast<std::size_t>(fort[position]|(fort[position+1]<<8)); // Territory 앞을 건너뛴다.
    CHECK(fort[position+2]==(stage.pattern|(stage.rotation<<6)) && fort[position+3]==1 && fort[position+4]==(((stage.row-1)<<4)|(stage.column-1)) && fort[position+5]==stage.seed && fort[position+8]==0);
    CHECK(MakeKeepIslandWorldFort({},stage).empty());
}
// 표시 줄·승리 창·Tell 대상의 글이다. 여섯 언어의 목록 대본에 네 문구가 모두 있고 스테이지 대본마다 승리 자리표시와 완료 기록이 있다.
TEST_CASE(KeepIsland_TextInSixLanguages) {
    netstorm::o::ConfigRegistry registry;const auto root=Repository()/"assets/keep-your-island";
    for (const std::string language:{"english","korean","japanese","german","french","spanish"}) { // 배포하는 여섯 언어다.
        const auto texts=ReadKeepIslandTexts(registry,netstorm::o::ReadFileBytes(root/language/("KeepIsland."+language)));CHECK(texts.wave.find("%1")!=texts.wave.npos && texts.wave.find("%2")!=texts.wave.npos && texts.countdown.find("%1")!=texts.countdown.npos && texts.enemies.find("%1")!=texts.enemies.npos && !texts.nextWave.empty());
        // 스테이지 6개의 본문에 결과 자리표시자와 승패 구역이 있는지 확인한다.
        for (int number=1;number<=6;++number) { const auto bytes=netstorm::o::ReadFileBytes(root/language/("KeepIsland"+std::to_string(number)+"."+language));const std::string text(bytes.begin(),bytes.end());CHECK(text.find("%KEEP_TIME%")!=text.npos && text.find("%KEEP_KILLS%")!=text.npos && text.find("Done{mission.fileName}=1")!=text.npos && text.find("[Failed]")!=text.npos); }
    }
    const KeepIslandTexts texts{.wave="W %1/%2",.countdown="C %1",.enemies="E %1",.nextWave="N"};KeepIslandStage stage;stage.waves={{Group(3)}};KeepIslandWaves waves(stage,Data().rules,[](const auto&) {});CHECK(KeepIslandStatusText(waves,texts)=="W 1/1\nC 3:00");
    waves.StartNow();waves.Advance(0);CHECK(KeepIslandStatusText(waves,texts)=="W 1/1\nE 3");waves.EnemyKilled();CHECK(FillKeepIslandResult("%KEEP_TIME% %KEEP_KILLS%",waves,"Succeeded",texts)=="0:00 1<br>\n");waves.TempleLost();CHECK(KeepIslandStatusText(waves,texts).empty());
    CHECK(ParseKeepIslandUpgradeTarget("Patch1101.KeepIslandUpgrade(321)")==Sid{321} && !ParseKeepIslandUpgradeTarget("Patch1101.KeepIslandUpgrade()") && !ParseKeepIslandUpgradeTarget("Patch1101.KeepIslandUpgrade(70000)") && !ParseKeepIslandUpgradeTarget("Patch1101.KeepIslandUpgrade(1)x"));
    const auto row=KeepIslandUpgradeRow({9},KeepIslandUpgradeState{1,2,500,KeepIslandUpgradeReason::Money});CHECK(row && row->cost==500 && !row->affordable && row->target=="Patch1101.KeepIslandUpgrade(9)" && !KeepIslandUpgradeRow({9},KeepIslandUpgradeState{3,3,500,KeepIslandUpgradeReason::Max}) && !KeepIslandUpgradeRow({9},{}));
}
// 승패 창에 이번 판의 실적이 들어간다. 먼저 적은 금액이 남고, 패배 창은 단추 앞에 줄을 더하며 다른 창은 그대로다. 기대값은 dotnetpj의 같은 시험과 같다. (2027-01-01 CP1612: CP-KYIS-8)
TEST_CASE(KeepIsland_ResultTexts) {
    KeepIslandTexts texts;texts.playTime="시간 %1";texts.kills="적 %1";texts.money="돈 %1";texts.reached="웨이브 %1";texts.best="최고 %1";texts.endless="7 끝";texts.endlessBest="7 끝 (%1)";
    KeepIslandStage stage;stage.waves={{Group()}};KeepIslandWaves won(stage,Data().rules,[](const auto&) {}),lost=won;
    for (auto* waves:{&won,&lost}) { waves->StartNow();waves->Advance(65);waves->EnemyKilled();waves->SettleMoney(7);CHECK(!waves->Money()); } // 승패가 나기 전에는 적지 않는다.
    won.Advance(0);won.SettleMoney(1234.9);won.SettleMoney(5);CHECK(won.Money()==1234);CHECK(FillKeepIslandResult("%KEEP_TIME% / %KEEP_KILLS%",won,"succeeded",texts)=="1:05 / 1<br>\n돈 1234");
    lost.TempleLost();lost.SettleMoney(1234.9);CHECK(FillKeepIslandResult("졌다\n$Button=계속,Tell,TryAgain\n",lost,"Failed",texts)=="졌다\n<p>\n시간 1:05<br>\n적 1<br>\n돈 1234<br>\n웨이브 1\n$Button=계속,Tell,TryAgain\n");
    CHECK(FillKeepIslandResult("$Button=x",lost,"Failed",texts,12).find("웨이브 1<br>\n최고 12\n$Button")!=std::string::npos && FillKeepIslandResult("$Button=x",lost,"TryAgain",texts)=="$Button=x");
    const std::string list="$Checked=6 여섯,MissionBegin,KeepIsland6,0,1\n\n$Button=뒤로,Tell,UCampaign";const auto added=AddKeepIslandEndless(list,texts,false,0);
    CHECK(added=="$Checked=6 여섯,MissionBegin,KeepIsland6,0,1\n$Checked=7 끝,MissionBegin,KeepIsland7,0,0\n\n$Button=뒤로,Tell,UCampaign" && AddKeepIslandEndless(added,texts,true,9)==added);
    CHECK(AddKeepIslandEndless(list,texts,true,9).find("$Checked=7 끝 (9),MissionBegin,KeepIsland7,0,1\n")!=std::string::npos && AddKeepIslandEndless("빈 창",texts,true,9)=="빈 창" && AddKeepIslandEndless(list,{},true,9)==list);
}
// 무한 모드의 문구가 여섯 언어에 있고 승리 창은 없다. 목록 줄은 쉼표로 나누므로 이름에 쉼표가 없어야 한다. (2027-01-01 CP1612: CP-KYIS-9)
TEST_CASE(KeepIsland_EndlessTexts) {
    netstorm::o::ConfigRegistry registry;const auto root=Repository()/"assets/keep-your-island";KeepIslandWaves waves(Full().stages.back(),Full().rules,[](const auto&) {});
    for (const std::string language:{"english","korean","japanese","german","french","spanish"}) { // 배포하는 여섯 언어다.
        const auto texts=ReadKeepIslandTexts(registry,netstorm::o::ReadFileBytes(root/language/("KeepIsland."+language)));
        for (const auto* text:{&texts.playTime,&texts.kills,&texts.money,&texts.reached,&texts.best,&texts.waveEndless,&texts.endlessBest}) CHECK(text->find("%1")!=text->npos); // 숫자가 들어갈 자리다.
        CHECK(texts.endless.starts_with("7 ") && (texts.endless+texts.endlessBest).find(',')==std::string::npos && KeepIslandStatusText(waves,texts).find('1')!=std::string::npos && KeepIslandStatusText(waves,texts).find("/")==std::string::npos);
        const auto bytes=netstorm::o::ReadFileBytes(root/language/("KeepIsland7."+language));const std::string body(bytes.begin(),bytes.end());CHECK(body.find("[Failed]")!=body.npos && body.find("[Succeeded]")==body.npos);
    }
}
// 무한 모드는 자료 뒤에 31~40번째를 되풀이하고 HP가 웨이브마다 5% 복리로 늘며 이기지 않는다. 값은 다른 세 판본의 같은 시험과 같다. (2027-01-01 CP1612: CP-KYIS-9)
TEST_CASE(KeepIsland_EndlessStage) {
    const auto& stage=Full().stages.back();const auto& rules=Full().rules;CHECK(Full().stages.size()==7 && stage.id=="KeepIsland7" && stage.waves.size()==40 && stage.paths.size()==2 && stage.endless && stage.endless->repeatFrom==31 && stage.endless->hpPercent==5 && stage.endless->hpLimit==1000000000);
    CHECK(&stage.Groups(39)==&stage.waves[39] && &stage.Groups(40)==&stage.waves[30] && &stage.Groups(49)==&stage.waves[39] && &stage.Groups(50)==&stage.waves[30]);
    CHECK(KeepIslandStageWaveHp(stage,39,rules)==4.04);CHECK_NEAR(KeepIslandStageWaveHp(stage,40,rules),4.04*1.05,1e-12);CHECK_NEAR(KeepIslandStageWaveHp(stage,99,rules),75.46,0.005);CHECK(KeepIslandStageWaveHp(Data().stages[2],39,rules)==4.04);
    int alive=0;KeepIslandWaves waves(stage,rules,[&](const auto&) { ++alive; });CHECK(waves.WaveCount()==0);
    // 웨이브마다 나온 적을 모두 없앤다.
    for (int wave=0;wave<60;++wave) {
        int wanted=0;for (const auto& group:stage.Groups(wave)) wanted+=group.count;CHECK(waves.Wave()==wave && waves.StartNow());waves.Advance(600);CHECK(alive==wanted);
        for (;alive>0;--alive) waves.EnemyKilled(); // 한 마리씩 집계한다.
        waves.Advance(0);CHECK(waves.Phase()==KeepIslandPhase::Countdown);
    }
    waves.TempleLost();waves.SettleMoney(99.9);CHECK(waves.Phase()==KeepIslandPhase::Lost && waves.Money()==99 && waves.Wave()==60);
    // 되풀이할 웨이브가 자료 밖이면 읽지 않는다.
    const auto bytes=netstorm::o::ReadFileBytes(Repository()/"assets/keep-your-island/endless.json");std::string text(bytes.begin(),bytes.end());text.replace(text.find("\"repeatFrom\": 31"),16,"\"repeatFrom\": 41");bool refused=false;
    try { static_cast<void>(ParseKeepIslandStages(netstorm::o::ReadFileBytes(Repository()/"assets/keep-your-island/stages.json"),{reinterpret_cast<const std::uint8_t*>(text.data()),text.size()})); } catch (const std::runtime_error&) { refused=true; }CHECK(refused);
}
// 캠페인 목록의 맨 아래(Back 앞)에 구분선과 새 캠페인이 언어별 파일로 놓인다.
TEST_CASE(KeepIsland_CampaignListEntry) {
    const auto body=ProductTellBody("UCampaign","$Menu=A,Tell,B\n$Button=Back,Tell,Blank\n",7);const auto skirmish=body.find("Patch1101.Skirmish"),line=body.find("offical5sep.korean"),island=body.find("KeepIsland.korean"),back=body.find("$Button=");
    CHECK(skirmish!=body.npos && skirmish<line && line<island && island<back);CHECK(ProductTellBody("UCampaign","$Button=Back,Tell,Blank\n",3).find("KeepIsland.german")!=body.npos && ProductTellBody("UCampaign","$Button=Back,Tell,Blank\n",0).find("KeepIsland.english")!=body.npos);
}
// 개발 실행은 저장소의 자료를 찾고 다른 이름과 상위 폴더는 받지 않는다.
TEST_CASE(KeepIsland_DevelopmentFiles) {
    const netstorm::o::BaseFileSystem files(std::filesystem::temp_directory_path());const std::vector<std::filesystem::path> roots{Repository()};
    CHECK(FindKeepIslandFile(files,roots,"\\D\\KeepIsland3.korean") && FindKeepIslandFile(files,roots,"\\d\\keepisland.English") && FindKeepIslandFile(files,roots,kKeepIslandDataPath) && FindKeepIslandFile(files,roots,kKeepIslandEndlessPath) && FindKeepIslandFile(files,roots,"\\D\\KeepIsland7.korean"));
    CHECK(!FindKeepIslandFile(files,roots,"\\D\\KeepIsland8.korean") && !FindKeepIslandFile(files,roots,"\\D\\KeepIsland1.fort") && !FindKeepIslandFile(files,roots,"\\D\\KeepIsland/../stages.json") && !FindKeepIslandFile(files,roots,"\\D\\xlat.korean"));
}
// 새 업그레이드 정책의 수치다: 힘과 가격은 20%씩 복리로 10레벨까지, 사거리는 10%씩 3레벨까지만 늘어난다. (2026-12-30 CP1596)
TEST_CASE(KeepIsland_UpgradePolicy) {
    const auto& rules=Data().rules.upgrade;CHECK(rules.maxLevel==10 && rules.percent==20 && rules.costPercent==20 && rules.rangePercent==10 && rules.rangeMaxLevel==3 && rules.seconds==4);
    CHECK_NEAR(KeepIslandPowerScale(3,rules.percent),1.44,1e-9);CHECK_NEAR(KeepIslandPowerScale(10,rules.percent),5.159780352,1e-9);constexpr std::array<int,9> kPrices{400,480,576,691,829,995,1194,1433,1720}; // 건설 가격 400의 단계별 가격이다.
    for (int level=1;level<10;++level) CHECK(std::floor(400*KeepIslandPowerScale(level,rules.costPercent)+0.5)==kPrices[static_cast<std::size_t>(level-1)]); // 계약에 적은 예와 같다.
    CHECK(KeepIslandRangeScale(1,10,3)==1 && KeepIslandRangeScale(2,10,3)==1.1 && KeepIslandRangeScale(3,10,3)==1.2 && KeepIslandRangeScale(10,10,3)==1.2);
    CHECK((rules.linearDamage==std::vector<std::pair<std::string,int>>{{"thunderFence",5}}));CHECK_NEAR(KeepIslandLinearScale(2,5),1.05,1e-9);CHECK_NEAR(KeepIslandLinearScale(10,5),1.45,1e-9);CHECK(KeepIslandLinearScale(10,0)==1); // 아크 스파이어의 공격력은 원래 값의 5%씩만 는다. (2026-12-30 CP1601)
}
// 색표는 투명 번호를 지키고, 섞는 비율이 1이면 모든 색이 색조에 가장 가까운 색 하나로 모인다.
TEST_CASE(KeepIsland_TintMap) {
    std::array<std::uint32_t,256> logical{};for (std::uint32_t index=0;index<256;++index) logical[index]=index*0x010101U; // 회색 256단계다.
    KeepIslandLook look;look.tint={100,100,100};look.mix=1;const auto map=KeepIslandTintMap(logical,look);CHECK(map[0]==100 && map[200]==100 && map[255]==255);look.mix=0;CHECK(KeepIslandTintMap(logical,look)[77]==77);CHECK(look.Flat());
}
