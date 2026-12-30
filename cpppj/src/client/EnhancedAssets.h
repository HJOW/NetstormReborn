// 18차 「향상된 에셋 사용」의 두 배 그림 묶음(enhanced/pack-2x)을 검사하고 읽는다. 게임 논리와 8비트 화면은 이 자료를 쓰지 않는다.
// 형식은 docs/enhanced-assets-design-20261222.md 3절이며 dotnetpj의 EnhancedAssets·EnhancedShapes·EnhancedPicture와 같은 그림을 만든다.
// 사용: 이유를 받을 문자열과 함께 EnhancedAssets::Load(폴더,원천 읽기,이유)를 부른다. nullptr이면 원본 그림을 그대로 쓴다.
// (2026-12-30 CP1594: 사용자 결정으로 cpppj에도 18차를 적용하며 CP-ENH-1에서 추가했다)
#pragma once
#include "client/Screen.h"
#include "client/VFXDraw.h"
#include <cstdint>
#include <filesystem>
#include <functional>
#include <map>
#include <memory>
#include <optional>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace netstorm::client { // 표시 전용 자료다.
inline constexpr int kEnhancedScale=2; // 묶음과 표시층의 배율이다.
inline constexpr std::string_view kEnhancedAssetsConfigKey="enhancedAssets"; // options.cfg의 사용 여부(0/1, 없으면 0)다. dotnetpj·elecpj와 같은 키다.
inline constexpr std::string_view kEnhancedAssetsOptionLabel="Use Enhanced Assets"; // 옵션 행의 영어 문구이자 여섯 언어 번역표의 키다.
inline constexpr std::uint32_t kEnhancedCursorSource=0xffffffffU; // 커서 그림의 출처 번호다. 프레임 칸에는 RT_CURSOR 번호를 넣는다.

// 원본 프레임의 폭·높이를 정확히 두 배로 키운 색 번호 그림이다.
struct EnhancedShape {
    int width{},height{}; // 원본의 두 배인 폭과 높이다.
    std::vector<std::uint8_t> indices,opacity; // 팔레트 번호와 투명도(0/255)다.
};

// 안내 그림과 타이틀의 RGB 그림이다. 색은 화면 출력과 같은 BGRA(파랑이 최하위)이며 알파 0은 투명이다.
class EnhancedPicture {
public:
    // palette는 이 색을 만든 256색(BGR, 알파 0)이다. 비어 있으면 화면 팔레트와 무관하게 항상 이 색을 쓴다.
    EnhancedPicture(int width,int height,std::vector<std::uint32_t> colors,std::vector<std::uint32_t> palette);
    int Width() const; int Height() const; // 그림 크기다.
    std::span<const std::uint32_t> Colors() const; // 원래 크기의 색이다.
    std::span<const std::uint32_t> Palette() const; // 색을 만든 팔레트이며 없으면 비어 있다.
    // 지정한 크기의 색을 돌려준다. 크기가 다르면 이웃 네 칸을 섞는다. 결과는 다른 크기를 부를 때까지 유효하다.
    std::span<const std::uint32_t> Scaled(int width,int height);
private:
    int width_{},height_{};std::vector<std::uint32_t> colors_,palette_; // 원래 그림과 팔레트다.
    int scaledWidth_{},scaledHeight_{};std::vector<std::uint32_t> scaled_; // 마지막으로 만든 크기의 그림이다.
};

// 색 번호 그림 묶음(shapes.nsep·cursors.nsep)이다. 그림은 처음 쓸 때 한 번만 푼다.
class EnhancedShapes {
public:
    // shapes는 shapes.nsep, cursors는 cursors.nsep(없으면 빈 값), sourceSha256은 원천 _shapes.shp의 소문자 16진 해시다. 형식이 틀리면 예외다.
    EnhancedShapes(std::vector<std::uint8_t> shapes,std::vector<std::uint8_t> cursors,std::string sourceSha256);
    std::size_t Count() const; // 셰이프 항목 수다.
    // 원본 SHP나 커서에서 나온 그림의 두 배 그림을 찾는다. 글꼴·합성 그림처럼 출처가 없거나 원천이 다르면 nullptr이다.
    const EnhancedShape* Find(const IndexedImage& image);
private:
    struct Entry { std::size_t offset{},length{};int width{},height{}; }; // 파일 안의 압축 위치와 푼 크기다.
    using Key=std::pair<std::uint32_t,std::uint32_t>; // 블록과 프레임 번호다.
    static std::map<Key,Entry> Read(std::span<const std::uint8_t> file); // 머리와 항목 표를 검사한다.
    bool Same(std::uint32_t source); // 그 SHP 저장소가 묶음의 원천과 같은 내용인지 한 번만 확인한다.
    std::vector<std::uint8_t> shapeFile_,cursorFile_;std::map<Key,Entry> shapeEntries_,cursorEntries_; // 압축 원문과 항목 표다.
    std::map<Key,std::unique_ptr<EnhancedShape>> shapes_,cursors_; // 푼 그림이며 쓸 수 없는 그림은 nullptr로 남긴다.
    std::string sourceSha256_;std::map<std::uint32_t,bool> sources_; // 원천 해시와 저장소별 확인 결과다.
};

// 검사를 통과한 묶음 하나다. 파일 하나라도 없거나 해시가 다르면 만들지 않는다.
class EnhancedAssets {
public:
    using Source=std::function<std::optional<std::vector<std::uint8_t>>(std::string_view)>; // 게임 자료 기준 경로의 원천 파일을 읽는다. 없으면 빈 값이다.
    static std::filesystem::path Directory(const std::filesystem::path& gameDirectory); // 게임 자료 폴더 옆의 묶음 폴더다. NETSTORM_ENHANCED_DIR이 있으면 그 폴더다(검사용).
    static bool Exists(const std::filesystem::path& directory); // 묶음 목록이 있는지만 본다. 옵션 행을 고를 수 있게 할지 정할 때 쓴다.
    static std::shared_ptr<EnhancedAssets> Load(const std::filesystem::path& directory,Source source,std::string& reason); // 모든 파일과 셰이프 원천의 SHA-256을 확인한다.
    EnhancedShapes& Shapes(); // 유닛·건물·지형·효과·커서의 색 번호 그림이다.
    EnhancedPicture* Picture(std::string_view path); // GIF의 두 배 그림이다. 원본 GIF가 묶음을 만들 때와 다르면 nullptr이다.
    // 두 배 그림을 원본이 쓰는 색 번호로 되돌려 원본 칸마다 2×2 번호(왼쪽 위부터 하위 바이트)를 만든다. 팔레트가 바뀌고 그림자가 지는 구름에 쓴다. 칸 수가 다르면 빈 값이다.
    std::span<const std::uint32_t> Cells(std::string_view path,std::size_t count);
private:
    struct Gif { std::string source,palette,output,sha256; }; // 원본·팔레트·출력 경로와 원본 해시다.
    // 검사를 마친 묶음 자료를 받아 객체를 만드는 비공개 생성자이다.
    EnhancedAssets(std::filesystem::path directory,Source source,std::map<std::string,Gif> gifs,std::unique_ptr<EnhancedShapes> shapes);
    const Gif* Find(const std::string& key) const; // 목록에 있고 현재 원본과 해시가 같은 GIF만 돌려준다.
    std::filesystem::path directory_;Source source_;std::map<std::string,Gif> gifs_;std::unique_ptr<EnhancedShapes> shapes_; // 묶음 자료다.
    std::map<std::string,std::unique_ptr<EnhancedPicture>> pictures_;std::map<std::string,std::vector<std::uint32_t>> cells_; // 처음 쓸 때 만든 그림이다.
};
}
