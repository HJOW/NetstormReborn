// 18차 「향상된 에셋 사용」의 묶음 검사·PNG 해독과, 두 배 표시층이 논리 화면을 바꾸지 않고 위치가 어긋나지 않는지 확인한다.
// dotnetpj의 EnhancedLayerTests와 같은 조건이다. (2026-12-30 CP1594, CP-ENH-1·2)
#include "TestSupport.h"
#include "client/EnhancedLayer.h"
#include "client/FrameInterpolation.h"
#include "client/GumpDraw.h"
#include "client/MenuTitleColor.h"
#include "client/Renderer.h"
#include "client/ScreenPresentation.h"
#include "client/VFXTransform.h"
#include "client/GifImage.h"
#include "platform/Json.h"
#include "platform/ModLanConfig.h"
#include "platform/Png.h"
#include <algorithm>
#include <filesystem>
#include <fstream>
#include <numeric>
#include <random>
#include <set>
using namespace netstorm::client;
// 표준 파일 시스템 네임스페이스의 짧은 별칭이다.
namespace fs=std::filesystem;

namespace { // 작은 SHP·묶음과 두 배 화면 비교 도구다.
using Bytes=std::vector<std::uint8_t>;
using Colors=std::vector<std::uint32_t>;
constexpr int kWidth=61,kHeight=47,kPitch=64; // 행 간격이 폭과 다른 시험 화면이다.
const fs::path kRoot=fs::path(__FILE__).parent_path().parent_path().parent_path(); // 저장소 위치다.
// 값을 little endian 2바이트로 바이트열 끝에 덧붙인다.
void Put16(Bytes& out,unsigned value) { out.push_back(static_cast<std::uint8_t>(value));out.push_back(static_cast<std::uint8_t>(value>>8)); }
// 값을 little endian 4바이트로 바이트열 끝에 덧붙인다.
void Put32(Bytes& out,std::uint32_t value) { Put16(out,value&0xffff);Put16(out,value>>16); }
// 바이트열의 SHA-256 해시 문자열을 돌려준다.
std::string Hash(const Bytes& bytes) { return netstorm::platform::modding::ModLanSha256({reinterpret_cast<const char*>(bytes.data()),bytes.size()}); }
// 파일 전체를 이진 모드로 읽어 바이트열로 돌려준다.
Bytes ReadAll(const fs::path& path) { std::ifstream input(path,std::ios::binary);return {std::istreambuf_iterator<char>(input),{}}; }
// 바이트열을 이진 파일로 써서 저장한다.
void WriteAll(const fs::path& path,const Bytes& bytes) { std::ofstream(path,std::ios::binary).write(reinterpret_cast<const char*>(bytes.data()),static_cast<std::streamsize>(bytes.size())); }
// 색 번호 그림을 한 칸짜리 토큰으로만 적는다. 해독 규칙은 묶음과 같다.
Bytes Encode(const IndexedImage& image) {
    Bytes out;
    for (std::size_t y=0;y<image.height;++y) { // 행마다 끝 0을 적는다.
        // 한 행의 픽셀마다 불투명 여부 토큰과 색 번호를 한 쌍씩 적는다.
        for (std::size_t x=0;x<image.width;++x) { const auto at=y*image.width+x;out.push_back(image.opacity[at] ? 3 : 1);out.push_back(image.opacity[at] ? image.indices[at] : 1); }
        out.push_back(0);
    }
    return out;
}
// 투명 칸이 섞인 7×5, 12×9 그림 두 장이 든 SHP 파일이다.
Bytes ShapeFile() {
    std::mt19937 random(7);std::vector<Bytes> records;
    for (const auto [width,height,left,top]:{std::array{7,5,-3,-2},std::array{12,9,-5,-8}}) { // 프레임마다 헤더와 행 토큰을 만든다.
        IndexedImage image{std::size_t(width),std::size_t(height)};
        // 크기와 원점이 다른 두 프레임의 난수 그림을 만들어 레코드로 모은다.
        for (int i=0;i<width*height;++i) { image.indices.push_back(static_cast<std::uint8_t>(1+random()%199));image.opacity.push_back(random()%4 ? 255 : 0); }
        // 프레임 경계 네 값을 8바이트 머리 뒤에 4바이트씩 붙인다.
        Bytes record(8);for (const int value:{left,top,left+width-1,top+height-1}) Put32(record,static_cast<std::uint32_t>(value));
        const auto pixels=Encode(image);record.insert(record.end(),pixels.begin(),pixels.end());records.push_back(record);
    }
    Bytes file;Put32(file,0x30312e31);Put32(file,static_cast<std::uint32_t>(records.size()));auto offset=static_cast<std::uint32_t>(8+records.size()*8);
    // 파일 머리 뒤에 각 레코드의 시작 오프셋 표를 적는다.
    for (const auto& record:records) { Put32(file,offset);Put32(file,0);offset+=static_cast<std::uint32_t>(record.size()); }
    // 오프셋 표 뒤에 레코드 본문을 차례로 이어 붙인다.
    for (const auto& record:records) file.insert(file.end(),record.begin(),record.end());
    return file;
}
// 각 픽셀을 2×2로 복제한 NSEP다. recolor면 왼쪽 위 칸만 색 250으로 바꿔 두 배 그림을 실제로 썼는지 구별한다.
Bytes Doubled(const ShapeDatabase& database,bool recolor=false) {
    const auto count=database.Blocks()[0].frames.size();Bytes head{'N','S','E','P'},body;Put32(head,1);Put32(head,2);Put32(head,static_cast<std::uint32_t>(count));
    for (std::size_t frame=0;frame<count;++frame) { // 프레임마다 항목과 자료를 적는다.
        const auto image=database.Decode(0,frame);IndexedImage large{image.width*2,image.height*2};
        // 원본 픽셀을 2×2로 복제하고 recolor면 각 칸의 왼쪽 위만 색 250으로 바꾼다.
        for (std::size_t y=0;y<large.height;++y) for (std::size_t x=0;x<large.width;++x) { const auto from=y/2*image.width+x/2;large.indices.push_back(recolor && x%2==0 && y%2==0 ? 250 : image.indices[from]);large.opacity.push_back(image.opacity[from]); }
        const auto payload=Encode(large);Put16(head,0);Put16(head,static_cast<unsigned>(frame));Put32(head,static_cast<std::uint32_t>(16+count*24+body.size()));Put32(head,static_cast<std::uint32_t>(payload.size()));
        Put32(head,0);Put32(head,0);Put16(head,static_cast<unsigned>(large.width));Put16(head,static_cast<unsigned>(large.height));body.insert(body.end(),payload.begin(),payload.end());
    }
    head.insert(head.end(),body.begin(),body.end());return head;
}
// 임시 묶음 폴더다. 끝나면 이 시험이 만든 폴더만 지운다.
struct Pack {
    // 임시 묶음에 담을 NSEP 바이트와 원천 셰이프 파일 바이트이다.
    fs::path folder;Bytes shapes,source;
    // 난수 이름의 임시 폴더에 NSEP 파일과 그 해시를 적은 목록을 만든다.
    explicit Pack(Bytes nsep,Bytes file):folder(fs::temp_directory_path()/("nsenh-"+std::to_string(std::random_device{}()))),shapes(std::move(nsep)),source(std::move(file)) { fs::create_directories(folder);WriteAll(folder/"shapes.nsep",shapes);Manifest("shapes.nsep",Hash(shapes)); }
    // 이 시험이 만든 임시 묶음 폴더를 통째로 지운다.
    ~Pack() { std::error_code error;fs::remove_all(folder,error); }
    void Manifest(const std::string& path,const std::string& hash) { // 출력 한 파일과 셰이프 원천만 적은 목록이다.
        const auto text="{\"formatVersion\":1,\"scale\":2,\"sources\":[{\"path\":\"d/_shapes.shp\",\"sha256\":\""+Hash(source)+"\"}],\"outputs\":[{\"path\":\""+path+"\",\"sha256\":\""+hash+"\"}],\"gif\":[]}";WriteAll(folder/"manifest.json",Bytes(text.begin(),text.end()));
    }
    // 임시 폴더의 묶음을 읽어 향상된 에셋을 돌려주며 실패 이유는 reason에 담는다.
    std::shared_ptr<EnhancedAssets> Load(std::string& reason) const { return EnhancedAssets::Load(folder,[this](auto path)->std::optional<Bytes> { if (path=="d/_shapes.shp") return source;return {}; },reason); }
    // 묶음을 읽어 돌려주고 실패하면 이유를 담은 예외를 던진다.
    std::shared_ptr<EnhancedAssets> Load() const { std::string reason;auto assets=Load(reason);if (!assets) throw std::runtime_error(reason);return assets; }
};
// 색 번호마다 구별되는 팔레트의 논리 화면과 그 두 배 층이다.
struct Surface {
    // 논리 화면의 색 번호 버퍼와 두 배 표시층, 팔레트를 담는다.
    Bytes pixels=Bytes(kPitch*kHeight);EnhancedLayer layer;std::array<std::uint32_t,256> palette{};
    // 팔레트의 모든 색 번호가 서로 다른 값이 되도록 채운다.
    Surface() { for (std::uint32_t i=0;i<256;++i) palette[i]=i*7%256|(i*13%256)<<8|i<<16; }
    // 현재 화면과 표시층을 합성한 두 배 크기 색 배열을 돌려준다.
    Colors Compose(const MenuTitleLayer* title=nullptr) const { Colors out;layer.Compose(pixels,kPitch,kWidth,kHeight,palette,title,out);return out; }
    Colors Replicate() const { Colors out;for (int y=0;y<kHeight*2;++y) for (int x=0;x<kWidth*2;++x) out.push_back(palette[pixels[static_cast<std::size_t>(y/2)*kPitch+x/2]]|0xff000000U);return out; } // 논리 화면을 2×2로 키운 색이다.
    // 잠근 동안 그리기를 실행한다.
    template<class Draw> void With(Draw draw) { auto* outer=layer.Enter(pixels,kPitch,kHeight);draw(std::span<std::uint8_t>(pixels));EnhancedLayer::Exit(outer); }
};
constexpr ScreenRect kFull{0,0,kWidth,kHeight}; // 시험 화면 전체다.
// 던진 예외가 runtime_error 계열인지 확인한다.
template<class Call> bool Throws(Call call) { try { call(); }catch (const std::exception&) { return true; }return false; }
}

// 일반·색표·그림자·뒤집기·배율 그리기, 채우기, 스크롤, 층이 모르는 직접 쓰기를 섞어도 논리 화면은 꺼짐과 같고 두 배 화면은 어긋나지 않는다.
TEST_CASE(EnhancedLayer_MixedDrawingKeepsLogicalPixelsAndPlacement) {
    // 난수로 고른 그리기 4000번을 적용하며 두 화면이 어긋나지 않는지 확인한다.
    const ShapeDatabase database(ShapeFile());const Pack pack(Doubled(database),ShapeFile());Surface off,on;on.layer.Use(pack.Load());std::mt19937 random(20261230);ColorMap table{};for (int i=0;i<256;++i) table[i]=static_cast<std::uint8_t>(i*5+3);
    const auto pick=[&](int from,int to) { return from+static_cast<int>(random()%static_cast<unsigned>(to-from)); };
    for (int step=0;step<4000;++step) { // 같은 난수 순서를 두 화면에 똑같이 적용한다.
        const int kind=pick(0,9),x=pick(-8,kWidth+8),y=pick(-8,kHeight+8),frame=pick(0,2),dx=pick(-6,7),dy=pick(-6,7),width=pick(0,20),height=pick(0,20);const auto color=static_cast<std::uint8_t>(pick(0,256));
        // 표시층이 꺼진 화면과 켜진 화면에 같은 그리기를 실행한다.
        for (auto* surface:{&off,&on}) surface->With([&](std::span<std::uint8_t> pixels) {
            const auto image=database.Decode(0,frame);const auto& shape=database.Blocks()[0].frames[frame];GumpDrawState state;SetGumpDrawClip(state,kFull);const GumpPixelTarget target(pixels,kPitch,kHeight,state);
            switch (kind) {
            case 0:DrawIndexedImage(pixels,kPitch,kHeight,image,x,y,kFull);break;
            case 1:DrawIndexedImage(pixels,kPitch,kHeight,image,x,y,kFull,&table);break;
            case 2:DrawIndexedImage(pixels,kPitch,kHeight,image,x,y,kFull,&table,true);break;
            case 3:DrawTranslatedVfxImage(pixels,kPitch,kHeight,image,shape,{x,y},0x10000,0x10000,kFull,table);break;
            case 4:DrawScaledVfxImage(pixels,kPitch,kHeight,image,shape,{x,y},-0x10000,0x10000,kFull);break;
            case 5:target.Fill({x,y,x+width,y+height},color);break;
            case 6:ScrollScreenPixels(pixels,kPitch,kWidth,kHeight,3,2,kWidth-5,kHeight-4,dx,dy);if (surface->layer.Enabled()) surface->layer.Scroll(kWidth,kHeight,3,2,kWidth-5,kHeight-4,dx,dy);break;
            case 7:if (x>=0 && x<kWidth && y>=0 && y<kHeight) pixels[static_cast<std::size_t>(y)*kPitch+x]=color;break;
            default:target.Lines(std::array{GumpLine{{x,y},{x+width,y},color}});break;
            }
        });
        if (step%50==0) { CHECK(off.pixels==on.pixels);CHECK(on.Replicate()==on.Compose()); }
    }
    CHECK(off.pixels==on.pixels);CHECK(on.Replicate()==on.Compose());
    // 배율을 바꾼 그림은 두 배 표본이 논리 표본과 다를 수 있으므로 논리 화면이 같은지만 본다.
    for (auto* surface:{&off,&on}) surface->With([&](std::span<std::uint8_t> pixels) { for (int i=0;i<40;++i) DrawScaledVfxImage(pixels,kPitch,kHeight,database.Decode(0,1),database.Blocks()[0].frames[1],{i,i},0x18000,0x8000+i*0x400,kFull,i%2 ? &table : nullptr); });
    CHECK(off.pixels==on.pixels);
}

// 두 배 그림이 실제로 쓰이고, 층이 모르는 쓰기는 그 칸만 논리 색으로 돌아가며, 끄면 논리 화면만 남는다. 독립 버퍼에 그릴 때는 층을 건드리지 않는다.
TEST_CASE(EnhancedLayer_ShowsDoubledPixelsUntilOverwritten) {
    const ShapeDatabase database(ShapeFile());const Pack pack(Doubled(database,true),ShapeFile());Surface screen;screen.layer.Use(pack.Load());const auto image=database.Decode(0,0);
    const auto solid=static_cast<int>(std::find_if(image.opacity.begin(),image.opacity.end(),[](auto value) { return value!=0; })-image.opacity.begin());const int px=10+solid%7,py=10+solid/7;const auto at=static_cast<std::size_t>(py)*2*kWidth*2+px*2;
    screen.With([&](auto pixels) { DrawIndexedImage(pixels,kPitch,kHeight,image,10,10,kFull); });const auto special=screen.Compose()[at];
    CHECK(special==(screen.palette[250]|0xff000000U) && special!=screen.Replicate()[at] && screen.Compose()[at+1]==screen.Replicate()[at+1]);
    screen.With([&](auto) { Bytes other(kPitch*kHeight);DrawIndexedImage(other,kPitch,kHeight,image,11,11,kFull); });CHECK(screen.Compose()[at]==special);
    screen.pixels[static_cast<std::size_t>(py)*kPitch+px]^=1;CHECK(screen.Compose()[at]==screen.Replicate()[at]);
    screen.layer.Use(nullptr);CHECK(!screen.layer.Enabled() && screen.Compose()==screen.Replicate());
}

// 출처가 없거나 원천이 다른 SHP의 그림은 바꾸지 않는다. 저장소를 복사하면 같은 원천이다.
TEST_CASE(EnhancedShapes_OnlyReplaceVerifiedSource) {
    const ShapeDatabase database(ShapeFile());EnhancedShapes shapes(Doubled(database),{},Hash(ShapeFile()));CHECK(shapes.Count()==2 && shapes.Find(database.Decode(0,1)) && shapes.Find(ShapeDatabase(database).Decode(0,0)));
    auto changed=ShapeFile();changed.push_back(0);const ShapeDatabase other(changed);CHECK(!shapes.Find(other.Decode(0,1)));CHECK(!shapes.Find(IndexedImage{7,5,Bytes(35),Bytes(35)}));
    std::uint32_t source{};{ const ShapeDatabase temporary(ShapeFile());source=temporary.Decode(0,0).shapeSource;CHECK(ShapeDatabase::SourceBytes(source).bytes.size()==ShapeFile().size()); }CHECK(!ShapeDatabase::SourceBytes(source).owner); // 반납한 저장소의 바이트는 읽지 않는다.
    auto broken=Doubled(database);broken[8]=1;CHECK(Throws([&] { EnhancedShapes bad(broken,{},""); }));broken=Doubled(database);broken.resize(60);CHECK(Throws([&] { EnhancedShapes bad(broken,{},""); }));
}

// 묶음은 모든 파일의 SHA-256과 셰이프 원천이 맞을 때만 읽고, 아니면 이유를 알려 준다.
TEST_CASE(EnhancedAssets_RejectsAnyDifference) {
    const auto file=ShapeFile();Pack pack(Doubled(ShapeDatabase(file)),file);std::string reason;CHECK(pack.Load(reason)->Shapes().Count()==2 && reason.empty() && EnhancedAssets::Exists(pack.folder));
    const auto starts=[&](std::string_view expected) { return reason.starts_with(expected); };
    CHECK(!EnhancedAssets::Load(pack.folder,[](auto)->std::optional<Bytes> { return Bytes{0}; },reason) && starts("원천 셰이프가 묶음과 다름"));
    auto damaged=pack.shapes;damaged.back()^=1;WriteAll(pack.folder/"shapes.nsep",damaged);CHECK(!pack.Load(reason) && reason=="묶음 파일 손상: shapes.nsep");
    fs::remove(pack.folder/"shapes.nsep");CHECK(!pack.Load(reason) && reason=="묶음 파일 없음: shapes.nsep");
    pack.Manifest("../x","");CHECK(!pack.Load(reason) && reason=="묶음 밖 경로: ../x");
    WriteAll(pack.folder/"manifest.json",{'{'});CHECK(!pack.Load(reason) && !reason.empty());
    fs::remove(pack.folder/"manifest.json");CHECK(!pack.Load(reason) && reason=="묶음 없음" && !EnhancedAssets::Exists(pack.folder));
}

// 저장소의 실제 묶음은 게임 자료의 모든 셰이프와 커서에 두 배 그림을 주고, 안내 그림과 구름도 읽는다.
TEST_CASE(EnhancedAssets_RealPackCoversGameData) {
    const auto game=kRoot/"assets/game-data";const auto source=[&](std::string_view path)->std::optional<Bytes> { const auto file=game/fs::path(std::string(path));if (!fs::is_regular_file(file)) return {};return ReadAll(file); };
    std::string reason;const auto assets=EnhancedAssets::Load(kRoot/"assets/enhanced/pack-2x",source,reason);CHECK(assets && reason.empty());CHECK(EnhancedAssets::Directory(game)==kRoot/"assets/enhanced/pack-2x" && EnhancedAssets::Directory(game/"")==kRoot/"assets/enhanced/pack-2x");
    const ShapeDatabase database(ReadAll(game/"d/_shapes.shp"));std::size_t found{};
    for (std::size_t block=0;block<database.Blocks().size();++block) for (std::size_t frame=0;frame<database.Blocks()[block].frames.size();++frame) { // 그림이 있는 모든 프레임이다.
        if (database.Blocks()[block].frames[frame].IsSpecial()) continue;const auto image=database.Decode(block,frame);const auto* shape=assets->Shapes().Find(image);CHECK(shape && shape->width==static_cast<int>(image.width)*2 && shape->height==static_cast<int>(image.height)*2);++found;
    }
    CHECK(found==assets->Shapes().Count() && found==3692);
    for (std::uint32_t number=3;number<=20;++number) { IndexedImage cursor{32,32,Bytes(1024),Bytes(1024)};cursor.shapeSource=kEnhancedCursorSource;cursor.shapeFrame=number;const auto* shape=assets->Shapes().Find(cursor);CHECK(shape && shape->width==64 && std::all_of(shape->indices.begin(),shape->indices.end(),[](auto index) { return index==0 || index==255; })); } // 커서 18개다.
    auto* picture=assets->Picture("d\\BULF.GIF");CHECK(picture && picture->Width()==1280 && picture->Height()==960 && picture->Palette().size()==256);CHECK(!assets->Picture("d/none.gif"));
    CHECK(picture->Scaled(1280,960).data()==picture->Colors().data() && picture->Scaled(1920,1440).size()==1920U*1440U);
    const auto original=DecodeBackgroundGif(*source("d/gifcloud.gif"));const auto cells=assets->Cells("d/gifcloud.gif",original.indices.size());CHECK(cells.size()==original.indices.size());
    const std::set<int> used(original.indices.begin(),original.indices.end());CHECK(std::all_of(cells.begin(),cells.end(),[&](auto cell) { return used.contains(cell&255) && used.contains(cell>>8&255) && used.contains(cell>>16&255) && used.contains(cell>>24); }));
}

// PNG 해독은 직접 만든 고정 부호 PNG를 왕복하고 손상을 거부한다. 동적 부호와 필터는 실제 묶음 시험이 확인한다.
TEST_CASE(PngDecode_RoundTripAndCorruption) {
    // 그라데이션과 난수가 섞인 RGBA를 만들어 PNG 왕복을 검사한다.
    Bytes rgba;std::mt19937 random(3);for (int i=0;i<67*31*4;++i) rgba.push_back(static_cast<std::uint8_t>(i%300<150 ? i/9 : random()));auto png=netstorm::platform::EncodePngRgba(67,31,rgba);const auto image=netstorm::platform::DecodePngRgba(png);
    CHECK(image.width==67 && image.height==31 && std::equal(rgba.begin(),rgba.end(),reinterpret_cast<const std::uint8_t*>(image.colors.data())));
    png[png.size()-14]^=1;CHECK(Throws([&] { netstorm::platform::DecodePngRgba(png); }));png.resize(40);CHECK(Throws([&] { netstorm::platform::DecodePngRgba(png); }));
    CHECK(Throws([&] { netstorm::platform::ZlibDecompress(netstorm::platform::ZlibCompress(rgba),rgba.size()-1); })); // 예상보다 큰 결과는 할당하지 않는다.
}

// RGB 그림은 화면 팔레트가 그림의 팔레트와 같은 번호에서만 쓰고, 투명 칸과 다른 그리기로 덮인 칸은 논리 색을 쓴다. 타이틀 RGB는 팔레트와 무관하다.
TEST_CASE(EnhancedLayer_PictureFollowsPaletteAndCoverage) {
    const auto file=ShapeFile();const Pack pack(Doubled(ShapeDatabase(file)),file);Surface screen;screen.layer.Use(pack.Load());Colors colors(64);std::iota(colors.begin(),colors.end(),0xff101010U);colors[1]=0;EnhancedPicture picture(8,8,colors,{screen.palette.begin(),screen.palette.end()});
    // 팔레트에 없는 색의 그림을 덮을 논리 화면 영역을 색 번호 9로 채운 뒤 두 배 그림을 올린다.
    screen.With([&](auto pixels) { for (int y=6;y<10;++y) std::fill_n(pixels.begin()+y*kPitch+10,4,std::uint8_t{9});screen.layer.Cover({10,6,14,10});screen.layer.DrawPicture(pixels,picture,10,6,4,4,{10,6,14,10}); });
    const std::size_t at=6*2*kWidth*2+20;auto shown=screen.Compose();CHECK(shown[at]==colors[0] && shown[at+1]==screen.Replicate()[at+1] && shown[at+kWidth*2]==colors[8]);
    const auto saved=screen.palette[9];screen.palette[9]=0x010203;CHECK(screen.Compose()==screen.Replicate());screen.palette[9]=saved; // 번개처럼 팔레트가 바뀐 동안에는 논리 색을 따른다.
    screen.With([&](auto pixels) { GumpDrawState state;SetGumpDrawClip(state,kFull);GumpPixelTarget(pixels,kPitch,kHeight,state).Fill({11,6,12,7},9); });shown=screen.Compose();CHECK(shown[at]==colors[0] && shown[at+2]==screen.Replicate()[at+2]); // 같은 색으로 덮어도 그림이 비치지 않는다.
    // 타이틀의 두 배 BMP는 줄이지 않고 표시하고, UI가 덮은 칸은 논리 색으로 돌아간다.
    MenuTitleImage title{8,8,colors};title.colors[1]=0xff00ff00U;MenuTitleLayer layer;layer.Bind(screen.pixels,kPitch,kHeight);MenuTitleScope scope(layer);
    screen.With([&](auto pixels) { GumpDrawState state;SetGumpDrawClip(state,kFull);GumpPixelTarget target(pixels,kPitch,kHeight,state);target.TitleImage(title,{30,20},4);target.Fill({31,20,32,21},static_cast<std::uint32_t>(pixels[20*kPitch+31])); });
    const std::size_t first=20*2*kWidth*2+60;shown=screen.Compose(&layer);CHECK(shown[first]==title.colors[0] && shown[first+1]==title.colors[1] && shown[first+kWidth*2]==title.colors[8] && shown[first+2]==screen.Replicate()[first+2]);
}

// 두 배 구름은 원본 버퍼의 이동을 그대로 따라간다. 최근접 두 배 그림이면 항상 논리 화면의 정확한 두 배다.
TEST_CASE(EnhancedLayer_CloudCellsFollowRotation) {
    // 난수 색 번호로 채운 64×64 구름 원본 버퍼를 만든다.
    const auto file=ShapeFile();const Pack pack(Doubled(ShapeDatabase(file)),file);Surface screen;screen.layer.Use(pack.Load());std::mt19937 random(3);Bytes buffer(64*64);for (auto& value:buffer) value=static_cast<std::uint8_t>(random());
    // 원본 버퍼의 색 번호마다 구별되는 두 배 칸 색을 만든다.
    Colors cells;for (const auto value:buffer) cells.push_back(value*0x01010101U);std::vector<std::int32_t> origin(buffer.size());std::iota(origin.begin(),origin.end(),0);
    for (int step=0;step<200;++step) { buffer.back()=buffer.front();origin.back()=origin.front();const auto from=1+random()%2999,length=1+random()%999;std::copy_n(buffer.begin()+from,length,buffer.begin()+from-1);std::copy_n(origin.begin()+from,length,origin.begin()+from-1); } // 원본처럼 일부 구간만 한 칸씩 민다.
    // 원본 버퍼 창을 화면에 복사하고 같은 위치의 두 배 칸을 표시층에 그리는 람다를 만든다.
    const auto draw=[&](const Colors& doubled) { screen.With([&](auto pixels) { for (int y=6;y<kHeight-5;++y) for (int x=0;x<50;++x) pixels[static_cast<std::size_t>(y)*kPitch+x]=buffer[static_cast<std::size_t>(y)*64+x+3];screen.layer.DrawCells(pixels,doubled,origin,6*64+3,64,{0,6,50,kHeight-5}); }); };
    draw(cells);CHECK(screen.Compose()==screen.Replicate());for (auto& cell:cells) cell=(cell&0xffffff00U)|7;draw(cells);CHECK(screen.Compose()!=screen.Replicate()); // 두 배 칸을 실제로 표시한다.
}

// 넓이 평균 축소는 단색을 바꾸지 않고, 정수 배에서는 정확한 평균이다. 커서는 논리 좌표의 두 배 자리에 놓인다.
TEST_CASE(EnhancedLayer_ReductionAndCursorOverlay) {
    EnhancedResample resample;const Colors flat(64,0xffc86432U);const auto reduced=resample.Reduce(flat,8,8,6,6);CHECK(reduced.size()==36 && std::all_of(reduced.begin(),reduced.end(),[](auto color) { return color==0xffc86432U; }));
    CHECK(resample.Reduce(Colors{0xff000000U,0xff080808U,0xff080808U,0xff000000U},2,2,1,1)[0]==0xff040404U);CHECK(Throws([&] { resample.Reduce(Colors(4),2,2,3,2); }));
    Surface screen;auto shown=screen.Compose();const auto before=shown;const IndexedImage cursor{2,2,{3,4,5,6},{255,255,255,0}};screen.layer.DrawCursor(cursor,-1,3,screen.palette,kWidth,kHeight,shown);const std::size_t row=6*kWidth*2;
    CHECK(shown[row]==(screen.palette[4]|0xff000000U) && shown[row+kWidth*2+1]==shown[row] && shown[row+2]==before[row+2] && shown[row+kWidth*4]==before[row+kWidth*4]);
}

// 두 배 중간 그림은 논리 중간 그림과 같은 방법·같은 이동을 쓴다. 짝수 이동이면 논리 결과의 정확한 두 배다.
TEST_CASE(FrameInterpolation_ScaledMidpointFollowsLogicalMotion) {
    // 가로로 긴 난수 원본을 만들어 카메라 이동 그림의 재료로 쓴다.
    constexpr int width=96,height=64;std::mt19937 random(7);Bytes wide((width+16)*height);for (auto& value:wide) value=static_cast<std::uint8_t>(random());std::array<std::uint32_t,256> palette{};for (auto& color:palette) color=random()&0xffffffU;
    const auto window=[&](int left) { Bytes image;for (int y=0;y<height;++y) image.insert(image.end(),wide.begin()+y*(width+16)+left,wide.begin()+y*(width+16)+left+width);return image; }; // 카메라 이동 전후의 그림이다.
    // 그림을 가로세로 두 배로 복제해 두 배 화면의 기대값을 만든다.
    const auto twice=[&](std::span<const std::uint32_t> image) { Colors result;for (int y=0;y<height*2;++y) for (int x=0;x<width*2;++x) result.push_back(image[static_cast<std::size_t>(y/2)*width+x/2]);return result; };
    FrameInterpolation frames;Colors output;frames.Push(window(0),width,width,height,palette);const auto first=twice(frames.Current());frames.ScaledMidpoint({},first,2,output);CHECK(output==first); // 첫 그림은 이력이 없다.
    frames.Push(window(8),width,width,height,palette);const auto second=twice(frames.Current());frames.ScaledMidpoint(first,second,2,output);const auto expected=twice(frames.Midpoint());CHECK(output!=second);bool inner=true;
    for (int y=0;y<height*2;++y) for (int x=32;x<(width-16)*2;++x) inner&=output[static_cast<std::size_t>(y)*width*2+x]==expected[static_cast<std::size_t>(y)*width*2+x]; // 새로 드러난 양 끝 격자는 홀수 이동이 나올 수 있어 논리 그림의 반 픽셀 섞기와 다르다.
    CHECK(inner && output[20*width*2+80]==(palette[wide[10*(width+16)+44]]|0xff000000U)); // 8픽셀 이동의 중간은 4픽셀 위치다.
    palette[5]^=0xffffff;palette[6]^=0x808080;frames.Push(window(8),width,width,height,palette);const auto third=twice(frames.Current());frames.ScaledMidpoint(second,third,2,output);CHECK(output==twice(frames.Midpoint()) && output!=third); // 팔레트만 바뀐 그림이다.
    CHECK(Throws([&] { frames.ScaledMidpoint(first,Colors(4),2,output); }));
}
