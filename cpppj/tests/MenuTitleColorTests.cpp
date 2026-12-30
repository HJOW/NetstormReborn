// 실제 RGB 자산과 같은 색으로 덮는 UI/투명 글리프/부분 갱신/출력 보간을 검사한다.
#include "TestSupport.h"
#include "client/MenuTitleColor.h"
#include "client/GumpDraw.h"
#include "client/FrameInterpolation.h"
#include "platform/FrameRecorder.h"
#include "platform/Png.h"
#include <chrono>
#include <array>
#include <filesystem>
#include <fstream>
using namespace netstorm::client;

// 실제 타이틀 비트맵의 해독 크기와 색을 검사한다.
TEST_CASE(MenuTitleColor_RealAssetAndMalformedBitmap) {
    const auto path=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"assets/game-data/d/titleMenu2x.bmp"; // 제품과 같은 자산이다.
    std::ifstream stream(path,std::ios::binary);std::vector<std::uint8_t> bytes{std::istreambuf_iterator<char>(stream),{}}; // 배포 파일의 실제 바이트다.
    const auto image=DecodeMenuTitle(bytes);CHECK(image.width==1278 && image.height==960 && image.colors.size()==1278*960);
    CHECK(image.colors.front()!=image.colors[100*1278+400]);
    for (const auto size:{0U,53U,100U}) { // 머리와 픽셀이 잘린 입력은 성공 이미지로 바꾸지 않는다.
        bool failed{};try { DecodeMenuTitle(std::span(bytes).first(size)); }catch (const std::runtime_error&) { failed=true; }CHECK(failed);
    }
    bytes[28]=32;bool failed{};try { DecodeMenuTitle(bytes); }catch (const std::runtime_error&) { failed=true; }CHECK(failed);
}

// 같은 팔레트 번호로 덮어써도 타이틀 RGB가 정확히 가려지는지 검사한다.
TEST_CASE(MenuTitleColor_ExactOcclusionEvenSamePaletteIndex) {
    std::vector<std::uint8_t> pixels(8*4,7);MenuTitleLayer layer;layer.Bind(pixels,8,4);MenuTitleScope scope(layer); // padding2열이 있는6열 표면이다.
    GumpDrawState state;SetGumpDrawClip(state,{0,0,6,4});GumpPixelTarget target(pixels,8,4,state); // 실제 UI 픽셀 장치다.
    const MenuTitleImage title{6,4,std::vector<std::uint32_t>(24,0xff123456)}; // 팔레트에 없는 색이다.
    target.TitleImage(title,{0,0},4);target.Fill({1,1,3,2},7); // 기존 바이트와 같은7로 쓰더라도 RGB를 정확히 가려야 한다.
    IndexedImage glyph{2,1,{7,7},{255,0}};target.Image(glyph,{3,1}); // 글리프의 투명 픽셀은 RGB를 보존한다.
    std::vector<std::uint32_t> result(24,0xff777777);layer.Composite(result,6,4);
    CHECK(result[6]==0xff123456 && result[7]==0xff777777 && result[8]==0xff777777 && result[9]==0xff777777 && result[10]==0xff123456);
    CHECK(pixels==std::vector<std::uint8_t>(32,7)); // 표시용 RGB 때문에 원본 색 번호가 바뀌지 않는다.
    layer.Clear({0,0,1,1});result.assign(24,0xff777777);layer.Composite(result,6,4);CHECK(result[0]==0xff777777 && result[1]==0xff123456);
}

// 타이틀의 가장자리 잘림, 적용 범위, 표면 구별을 검사한다.
TEST_CASE(MenuTitleColor_CropScopeAndResize) {
    std::vector<std::uint8_t> pixels(4*2),other(4*2);MenuTitleLayer layer;layer.Bind(pixels,4,2); // 같은 치수라도 독립 표면은 구별한다.
    const MenuTitleImage title{6,2,{1,2,3,4,5,6,7,8,9,10,11,12}}; // 양끝 잘림을 색 자체로 판정한다.
    { MenuTitleScope scope(layer);CHECK(ActiveMenuTitle()==&layer && !layer.Matches(other));layer.Paint(title,{-1,0},2,{0,0,4,2}); }
    CHECK(ActiveMenuTitle()==nullptr);std::vector<std::uint32_t> result(8);layer.Composite(result,4,2);
    CHECK(result==std::vector<std::uint32_t>({2,3,4,5,8,9,10,11}));layer.Bind(other,4,2);CHECK(!layer.Visible());
}

// 합성된 프레임에서 커서가 타이틀 색 위에 그려지는지 검사한다.
TEST_CASE(MenuTitleColor_ComposedFrameKeepsCursorOnTop) {
    FrameInterpolation frames;std::array<std::uint32_t,256> palette{};palette[1]=0x00ffffff; // 커서만 흰색인 별도 팔레트다.
    const std::vector<std::uint8_t> pixels(4,0),cursor{1},opaque{255};const std::vector<std::uint32_t> colors(4,0xff123456); // 임의 RGB 배경이다.
    frames.Push(pixels,2,2,2,palette,{cursor,opaque,1,1,1,0},colors);
    CHECK(frames.Current()[0]==0xff123456 && frames.Current()[1]==0xffffffff && frames.Midpoint()[2]==0xff123456);
}

// 녹화기가 팔레트가 아닌 합성 RGB를 보유해 저장하는지 검사한다.
TEST_CASE(MenuTitleColor_RecorderOwnsComposedRgb) {
    const auto folder=std::filesystem::temp_directory_path()/("netstorm-title-record-"+std::to_string(std::chrono::steady_clock::now().time_since_epoch().count())); // 검사별 독립 녹화 경로다.
    netstorm::platform::FrameRecorder recorder;std::string error; // 실제 비동기 PNG 저장기를 사용한다.
    CHECK(recorder.Start({folder,15,8},error));
    std::array<std::uint8_t,768> palette{};std::array<std::uint8_t,2> pixels{}; // 팔레트만 쓰면 검은색이 되는 입력이다.
    std::array<std::uint32_t,2> colors{0xff123456,0xffabcdef}; // UI 합성 뒤의 BGRA다.
    CHECK(recorder.Offer(2,1,2,pixels,palette,0.0,colors));colors.fill(0); // 대기 중 원본을 바꿔도 녹화 결과는 보존해야 한다.
    const auto result=recorder.Stop();CHECK(result.frames==1 && result.width==2 && result.height==1);
    std::ifstream stream(folder/"frame_000000.png",std::ios::binary);const std::vector<std::uint8_t> actual{std::istreambuf_iterator<char>(stream),{}}; // 저장 파일의 실제 바이트다.
    const std::array<std::uint8_t,8> rgba{0x12,0x34,0x56,255,0xab,0xcd,0xef,255}; // API 경계에서 기대하는 RGBA 순서다.
    CHECK(actual==netstorm::platform::EncodePngRgba(2,1,rgba));stream.close();std::filesystem::remove_all(folder);
}
