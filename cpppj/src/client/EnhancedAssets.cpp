// 18차 향상된 에셋 묶음의 검사·해독이다. 결과는 dotnetpj의 같은 묶음 해독과 화소까지 같아야 한다. (2026-12-30 CP1594, CP-ENH-1)
#include "client/EnhancedAssets.h"
#include "client/GifImage.h"
#include "platform/Json.h"
#include "platform/ModLanConfig.h" // Windows CNG SHA-256을 함께 쓴다.
#include "platform/Png.h"
#include <algorithm>
#include <array>
#include <climits>
#include <cstdlib>
#include <cstring>
#include <execution>
#include <fstream>
#include <numeric>
#include <set>
#include <stdexcept>

namespace netstorm::client { // 파일·해시·색 변환만 하며 화면을 그리지 않는다.
namespace { // 묶음 형식의 고정 값과 작은 도구다.
constexpr std::string_view kManifestName="manifest.json",kShapesName="shapes.nsep",kCursorsName="cursors.nsep",kShapesSource="d/_shapes.shp"; // 묶음의 정해진 파일이다.
constexpr std::size_t kNsepHeader=16,kNsepEntry=24; // NSEP 머리와 항목 한 칸의 바이트 수다.
constexpr std::uint32_t kOpaque=0xff000000U; // 불투명 알파다.
// 소문자 16진 SHA-256이다.
std::string Sha256(std::span<const std::uint8_t> bytes) { return platform::modding::ModLanSha256({reinterpret_cast<const char*>(bytes.data()),bytes.size()}); }
// 리틀 엔디언 WORD·DWORD다. 범위는 호출자가 검사한다.
std::uint32_t Word(std::span<const std::uint8_t> bytes,std::size_t at) { return bytes[at]|(std::uint32_t(bytes[at+1])<<8); }
// at 위치의 리틀 엔디언 4바이트를 DWORD로 읽는다.
std::uint32_t Dword(std::span<const std::uint8_t> bytes,std::size_t at) { return Word(bytes,at)|(Word(bytes,at+2)<<16); }
// 경로 구분자와 대소문자를 묶음 목록의 표기로 맞춘다.
std::string Key(std::string_view path) {
    std::string result(path);
    for (auto& letter:result) letter=letter=='\\' ? '/' : letter>='A' && letter<='Z' ? static_cast<char>(letter+32) : letter; // ASCII만 바꾼다.
    const auto start=result.find_first_not_of('/');return start==result.npos ? std::string{} : result.substr(start);
}
// 디스크 파일 전체를 읽는다. 읽지 못하면 빈 값이다.
std::optional<std::vector<std::uint8_t>> ReadFile(const std::filesystem::path& path) {
    std::ifstream input(path,std::ios::binary);if (!input) return {};
    std::vector<std::uint8_t> bytes{std::istreambuf_iterator<char>(input),{}};if (input.bad()) return {};
    return bytes;
}
// 원본 SHP와 같은 행 토큰 RLE를 푼다: 0 행 끝, 1 n 투명 n칸, 홀수 그대로, 짝수 반복. 손상되면 예외다.
std::unique_ptr<EnhancedShape> Decode(std::span<const std::uint8_t> payload,int width,int height) {
    auto shape=std::make_unique<EnhancedShape>();shape->width=width;shape->height=height;
    shape->indices.resize(static_cast<std::size_t>(width)*height);shape->opacity.resize(shape->indices.size());std::size_t at=0;
    const auto next=[&] { if (at>=payload.size()) throw std::runtime_error("향상 그림 자료가 잘렸다");return payload[at++]; }; // 끝을 넘으면 손상이다.
    for (int y=0;y<height;++y) { // 행마다 끝 토큰까지 읽는다.
        // 한 행의 RLE 토큰을 끝 표시가 나올 때까지 읽어 화소를 푼다.
        for (int x=0;;) {
            const auto token=next();if (token==0) break;
            if (token==1) { x+=next();continue; }
            const int count=token>>1;const bool literal=(token&1)!=0;if (x+count>width) throw std::runtime_error("향상 그림의 행이 폭을 넘는다");
            const std::uint8_t repeated=literal ? std::uint8_t{} : next();
            for (int k=0;k<count;++k,++x) { const auto cell=static_cast<std::size_t>(y)*width+x;shape->indices[cell]=literal ? next() : repeated;shape->opacity[cell]=255; } // 기록된 칸만 불투명이다.
        }
    }
    if (at!=payload.size()) throw std::runtime_error("향상 그림 뒤에 남는 자료가 있다");
    return shape;
}
// 한 축의 출력 칸마다 섞을 두 입력 칸과 두 번째 칸의 가중치(0~256)다.
struct Sample { int first{},second{};std::uint32_t weight{}; };
// 크기를 바꿀 때 출력 칸마다 섞을 두 입력 칸과 가중치를 계산한다.
std::vector<Sample> Axis(int source,int target) {
    std::vector<Sample> result(static_cast<std::size_t>(target));
    for (int i=0;i<target;++i) { // 출력 칸 중심의 입력 위치를 256분의 1 단위로 구한다.
        const auto at=std::clamp<std::int64_t>((2LL*i+1)*source*128/target-128,0,(source-1LL)*256);const int first=static_cast<int>(at>>8);
        result[static_cast<std::size_t>(i)]={first,std::min(first+1,source-1),static_cast<std::uint32_t>(at&255)};
    }
    return result;
}
// 정해진 색 번호만으로 그림을 나타낸다. 가까운 색으로 바꾸며 생긴 차이를 이웃 칸에 나눠(Floyd–Steinberg) 색 띠를 없앤다.
std::vector<std::uint8_t> Dither(const EnhancedPicture& picture,std::span<const std::uint8_t> used) {
    const int width=picture.Width(),height=picture.Height();const auto colors=picture.Colors(),palette=picture.Palette();std::vector<std::uint8_t> result(static_cast<std::size_t>(width)*height);
    std::vector<int> current(static_cast<std::size_t>(width+2)*3),next(current.size()); // 두 행에 남은 차이(16분의 1 단위)이며 양 끝에 한 칸씩 여유를 둔다.
    const auto channel=[](std::uint32_t color,int index) { return static_cast<int>(color>>(index*8)&255U); }; // 채널끼리는 서로 영향을 주지 않는다.
    for (int y=0;y<height;++y) { // 차이는 오른쪽과 다음 행으로만 간다.
        // 한 행의 화소를 왼쪽부터 돌며 누적 오차를 더해 팔레트 색을 고른다.
        for (int x=0;x<width;++x) {
            const auto cell=static_cast<std::size_t>(y)*width+x,slot=static_cast<std::size_t>(x+1)*3;std::array<int,3> wanted{};
            for (int c=0;c<3;++c) wanted[c]=channel(colors[cell],c)*16+current[slot+c]; // 앞 칸들이 남긴 차이를 더한다.
            int best=INT_MAX;std::uint8_t chosen=used.front();
            for (const auto index:used) { // 쓸 수 있는 번호 중 가장 가까운 색을 고른다.
                // 후보 색과 원하는 색의 세 채널 제곱 거리를 구해 가장 가까운 번호를 찾는다.
                int distance=0;for (int c=0;c<3;++c) { const int difference=wanted[c]-channel(palette[index],c)*16;distance+=difference*difference; }
                if (distance<best) { best=distance;chosen=index; }
            }
            result[cell]=chosen;
            for (int c=0;c<3;++c) { // 오른쪽 7, 왼쪽 아래 3, 아래 5, 오른쪽 아래 1의 비율이다.
                const int error=wanted[c]-channel(palette[chosen],c)*16;current[slot+3+c]+=error*7/16;next[slot-3+c]+=error*3/16;next[slot+c]+=error*5/16;next[slot+3+c]+=error/16;
            }
        }
        current.swap(next);std::fill(next.begin(),next.end(),0);
    }
    return result;
}
}

EnhancedPicture::EnhancedPicture(int width,int height,std::vector<std::uint32_t> colors,std::vector<std::uint32_t> palette):width_(width),height_(height),colors_(std::move(colors)),palette_(std::move(palette)) {
    if (width<1 || height<1 || colors_.size()!=static_cast<std::size_t>(width)*height || (!palette_.empty() && palette_.size()!=256)) throw std::invalid_argument("향상 그림의 크기 오류");
}
int EnhancedPicture::Width() const { return width_; }
int EnhancedPicture::Height() const { return height_; }
std::span<const std::uint32_t> EnhancedPicture::Colors() const { return colors_; }
std::span<const std::uint32_t> EnhancedPicture::Palette() const { return palette_; }
std::span<const std::uint32_t> EnhancedPicture::Scaled(int width,int height) {
    if (width==width_ && height==height_) return colors_;
    if (width==scaledWidth_ && height==scaledHeight_) return scaled_;
    if (width<1 || height<1) throw std::out_of_range("향상 그림의 출력 크기 오류");
    std::vector<std::uint32_t> output(static_cast<std::size_t>(width)*height);const auto columns=Axis(width_,width),rows=Axis(height_,height);
    std::for_each(std::execution::par,rows.begin(),rows.end(),[&](const Sample& row) { // 출력 행끼리는 서로 읽지 않는다.
        const auto y=static_cast<std::size_t>(&row-rows.data());const auto down=row.weight;
        // 출력 행의 각 화소를 주위 네 입력 화소를 가중 혼합해 만든다.
        for (int x=0;x<width;++x) {
            const auto& [left,right,across]=columns[static_cast<std::size_t>(x)];const auto at=[&](int line,int column) { return colors_[static_cast<std::size_t>(line)*width_+column]; };
            const auto a=at(row.first,left),b=at(row.first,right),c=at(row.second,left),d=at(row.second,right);auto& target=output[y*width+x];
            if ((a&b&c&d)>>24!=255) { target=down<128 ? (across<128 ? a : b) : (across<128 ? c : d);continue; } // 투명 칸의 색은 의미가 없으므로 경계에서는 가까운 한 칸만 쓴다.
            std::uint32_t color=kOpaque;
            for (int shift=0;shift<=16;shift+=8) { // 세 채널을 같은 반올림으로 섞는다.
                const auto upper=(a>>shift&255U)*(256-across)+(b>>shift&255U)*across,lower=(c>>shift&255U)*(256-across)+(d>>shift&255U)*across;
                color|=((upper*(256-down)+lower*down+32768)>>16)<<shift;
            }
            target=color;
        }
    });
    scaled_=std::move(output);scaledWidth_=width;scaledHeight_=height;return scaled_;
}

EnhancedShapes::EnhancedShapes(std::vector<std::uint8_t> shapes,std::vector<std::uint8_t> cursors,std::string sourceSha256):shapeFile_(std::move(shapes)),cursorFile_(std::move(cursors)),sourceSha256_(std::move(sourceSha256)) {
    shapeEntries_=Read(shapeFile_);if (!cursorFile_.empty()) cursorEntries_=Read(cursorFile_);
}
std::map<EnhancedShapes::Key,EnhancedShapes::Entry> EnhancedShapes::Read(std::span<const std::uint8_t> file) {
    if (file.size()<kNsepHeader || std::memcmp(file.data(),"NSEP",4)!=0) throw std::runtime_error("NSEP 파일이 아니다");
    const auto count=Dword(file,12);if (Dword(file,4)!=1 || Dword(file,8)!=kEnhancedScale || count>(file.size()-kNsepHeader)/kNsepEntry) throw std::runtime_error("NSEP 머리가 손상됐거나 배율이 2가 아니다");
    std::map<Key,Entry> entries;
    for (std::size_t i=0;i<count;++i) { // 항목마다 자료가 파일 안에 있는지 확인한다.
        const auto row=file.subspan(kNsepHeader+i*kNsepEntry,kNsepEntry);const Entry entry{Dword(row,4),Dword(row,8),static_cast<int>(Word(row,20)),static_cast<int>(Word(row,22))};
        if (entry.offset<kNsepHeader+std::size_t(count)*kNsepEntry || entry.offset>file.size() || entry.length>file.size()-entry.offset || entry.width<1 || entry.height<1) throw std::runtime_error("NSEP 자료 범위가 파일 밖이다");
        if (!entries.emplace(Key{Word(row,0),Word(row,2)},entry).second) throw std::runtime_error("NSEP 항목이 겹친다"); // 같은 번호가 두 번 나오면 손상으로 본다.
    }
    return entries;
}
std::size_t EnhancedShapes::Count() const { return shapeEntries_.size(); }
bool EnhancedShapes::Same(std::uint32_t source) {
    if (const auto known=sources_.find(source);known!=sources_.end()) return known->second;
    const auto bytes=ShapeDatabase::SourceBytes(source);const bool same=bytes.owner && Sha256(bytes.bytes)==sourceSha256_;sources_.emplace(source,same);return same;
}
const EnhancedShape* EnhancedShapes::Find(const IndexedImage& image) {
    if (!image.shapeSource) return nullptr;const bool cursor=image.shapeSource==kEnhancedCursorSource;if (!cursor && !Same(image.shapeSource)) return nullptr;
    auto& images=cursor ? cursors_ : shapes_;const Key key{image.shapeBlock,image.shapeFrame};
    if (const auto known=images.find(key);known!=images.end()) return known->second.get();
    const auto& entries=cursor ? cursorEntries_ : shapeEntries_;const auto found=entries.find(key);std::unique_ptr<EnhancedShape> shape;
    if (found!=entries.end() && static_cast<std::size_t>(found->second.width)==image.width*kEnhancedScale && static_cast<std::size_t>(found->second.height)==image.height*kEnhancedScale) {
        const auto& entry=found->second;shape=Decode(std::span<const std::uint8_t>(cursor ? cursorFile_ : shapeFile_).subspan(entry.offset,entry.length),entry.width,entry.height);
        if (cursor) for (auto& index:shape->indices) index=index==0 ? 0 : 255; // 묶음의 0 검정·1 흰색을 화면 팔레트의 고정 번호로 바꾼다.
    }
    return images.emplace(key,std::move(shape)).first->second.get();
}

// 묶음 폴더, 원본 읽기 장치, GIF 목록, 모양 자료를 받아 향상된 에셋 객체를 만든다.
EnhancedAssets::EnhancedAssets(std::filesystem::path directory,Source source,std::map<std::string,Gif> gifs,std::unique_ptr<EnhancedShapes> shapes):directory_(std::move(directory)),source_(std::move(source)),gifs_(std::move(gifs)),shapes_(std::move(shapes)) {}
std::filesystem::path EnhancedAssets::Directory(const std::filesystem::path& gameDirectory) {
    wchar_t* chosen{};std::size_t length{};_wdupenv_s(&chosen,&length,L"NETSTORM_ENHANCED_DIR");const std::unique_ptr<wchar_t,decltype(&std::free)> owned(chosen,&std::free); // 검사용으로 다른 묶음을 지정한다.
    if (chosen && *chosen) return chosen;
    auto game=std::filesystem::absolute(gameDirectory).lexically_normal();if (!game.has_filename()) game=game.parent_path(); // 끝의 구분자를 뗀다.
    return game.parent_path()/"enhanced"/"pack-2x";
}
bool EnhancedAssets::Exists(const std::filesystem::path& directory) { std::error_code error;return std::filesystem::is_regular_file(directory/kManifestName,error); }
std::shared_ptr<EnhancedAssets> EnhancedAssets::Load(const std::filesystem::path& directory,Source source,std::string& reason) {
    reason.clear();
    try {
        const auto text=ReadFile(directory/kManifestName);if (!text) { reason="묶음 없음";return nullptr; }
        const auto manifest=platform::Json::Parse({reinterpret_cast<const char*>(text->data()),text->size()});if (!manifest || !manifest->IsObject()) { reason="묶음 목록 손상";return nullptr; }
        if ((*manifest)["formatVersion"].AsInt()!=1 || (*manifest)["scale"].AsInt()!=kEnhancedScale) { reason="지원하지 않는 묶음 형식이나 배율";return nullptr; }
        std::map<std::string,std::string> sources; // 원천 경로의 해시다.
        // 목록 파일의 원천 항목을 돌며 경로별 원본 SHA-256을 모은다.
        for (const auto& item:(*manifest)["sources"].Items()) sources.emplace(Key(item["path"].AsString()),item["sha256"].AsString());
        const auto& outputs=(*manifest)["outputs"].Items();std::vector<std::vector<std::uint8_t>> files(outputs.size());std::vector<std::string> problems(outputs.size());
        std::vector<std::size_t> order(outputs.size());std::iota(order.begin(),order.end(),std::size_t{});
        std::for_each(std::execution::par,order.begin(),order.end(),[&](std::size_t index) { // 파일끼리는 독립이므로 나눠 읽고 확인한다.
            const auto name=outputs[index]["path"].AsString();const std::filesystem::path relative(name);
            if (name.empty() || relative.is_absolute() || relative.has_root_name() || std::any_of(relative.begin(),relative.end(),[](const auto& part) { return part==".."; })) { problems[index]="묶음 밖 경로: "+name;return; }
            auto bytes=ReadFile(directory/relative);if (!bytes) { problems[index]="묶음 파일 없음: "+name;return; }
            if (Sha256(*bytes)!=outputs[index]["sha256"].AsString()) { problems[index]="묶음 파일 손상: "+name;return; }
            if (name==kShapesName || name==kCursorsName) files[index]=std::move(*bytes); // GIF는 처음 쓸 때 다시 읽는다.
        });
        for (const auto& problem:problems) if (!problem.empty()) { reason=problem;return nullptr; } // 하나라도 다르면 섞어 쓰지 않는다.
        std::vector<std::uint8_t> shapes,cursors;
        for (std::size_t index=0;index<outputs.size();++index) { const auto name=outputs[index]["path"].AsString();if (name==kShapesName) shapes=std::move(files[index]);else if (name==kCursorsName) cursors=std::move(files[index]); } // 색 번호 파일만 남긴다.
        const auto expected=sources.find(std::string(kShapesSource));if (shapes.empty() || expected==sources.end()) { reason="묶음에 셰이프가 없음";return nullptr; }
        const auto original=source(kShapesSource);if (!original || Sha256(*original)!=expected->second) { reason="원천 셰이프가 묶음과 다름: "+std::string(kShapesSource);return nullptr; }
        std::map<std::string,Gif> gifs;
        for (const auto& item:(*manifest)["gif"].Items()) { // 원천 해시가 있는 GIF만 쓴다.
            Gif gif{Key(item["source"].AsString()),item["palette"].AsString(),item["output"].AsString(),{}};
            if (const auto found=sources.find(gif.source);found!=sources.end()) { gif.sha256=found->second;gifs.emplace(gif.source,gif); }
        }
        return std::shared_ptr<EnhancedAssets>(new EnhancedAssets(directory,std::move(source),std::move(gifs),std::make_unique<EnhancedShapes>(std::move(shapes),std::move(cursors),expected->second)));
    } catch (const std::exception& error) { reason=std::string("묶음 읽기 실패: ")+error.what();return nullptr; } // 손상된 묶음은 원본 그림으로 계속한다.
}
EnhancedShapes& EnhancedAssets::Shapes() { return *shapes_; }
const EnhancedAssets::Gif* EnhancedAssets::Find(const std::string& key) const {
    const auto found=gifs_.find(key);if (found==gifs_.end()) return nullptr;
    const auto bytes=source_(found->second.source);return bytes && Sha256(*bytes)==found->second.sha256 ? &found->second : nullptr; // 모드가 바꾼 그림에는 옛 두 배 그림을 쓰지 않는다.
}
EnhancedPicture* EnhancedAssets::Picture(std::string_view path) {
    const auto key=Key(path);if (const auto known=pictures_.find(key);known!=pictures_.end()) return known->second.get();
    std::unique_ptr<EnhancedPicture> picture;
    if (const auto* gif=Find(key)) try {
        const auto palette=source_(gif->palette),file=ReadFile(directory_/gif->output);
        if (palette && file) {
            const GamePalette colors(*palette);std::vector<std::uint32_t> table(256);
            // 팔레트의 1~254번 색을 BGR 순서의 32비트 값으로 표에 담는다.
            for (int index=1;index<255;++index) { const auto color=colors.Color(static_cast<std::uint8_t>(index));table[index]=color.blue|(std::uint32_t(color.green)<<8)|(std::uint32_t(color.red)<<16); }
            table[255]=0x00ffffffU; // 게임 화면처럼 0번은 검정, 255번은 흰색으로 본다.
            auto image=platform::DecodePngRgba(*file);
            for (auto& color:image.colors) color=(color&0xff00ff00U)|(color>>16&255U)|((color&255U)<<16); // RGBA를 화면 출력의 BGRA로 바꾼다.
            picture=std::make_unique<EnhancedPicture>(static_cast<int>(image.width),static_cast<int>(image.height),std::move(image.colors),std::move(table));
        }
    } catch (const std::exception&) { picture=nullptr; } // 이 그림만 원본을 쓴다.
    return pictures_.emplace(key,std::move(picture)).first->second.get();
}
std::span<const std::uint32_t> EnhancedAssets::Cells(std::string_view path,std::size_t count) {
    const auto key=Key(path);if (const auto known=cells_.find(key);known!=cells_.end()) return known->second;
    std::vector<std::uint32_t> cells;
    if (const auto* picture=Picture(key);picture && !picture->Palette().empty()) if (const auto file=source_(key)) {
        const auto original=DecodeBackgroundGif(*file);const int width=static_cast<int>(original.width);
        if (original.indices.size()==count && picture->Width()==width*kEnhancedScale && picture->Height()==static_cast<int>(original.height)*kEnhancedScale) {
            const std::set<std::uint8_t> unique(original.indices.begin(),original.indices.end());const std::vector<std::uint8_t> used(unique.begin(),unique.end());
            const auto indices=Dither(*picture,used);const auto stride=static_cast<std::size_t>(picture->Width());cells.resize(count);
            for (std::size_t i=0;i<count;++i) { const auto at=(i/width*stride+i%width)*kEnhancedScale;cells[i]=indices[at]|(std::uint32_t(indices[at+1])<<8)|(std::uint32_t(indices[at+stride])<<16)|(std::uint32_t(indices[at+stride+1])<<24); } // 원본 한 칸이 표시 네 칸이다.
        }
    }
    return cells_.emplace(key,std::move(cells)).first->second;
}
}
