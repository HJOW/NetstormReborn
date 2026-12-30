// 원본 배경 GIF 경로는 파일의 RGB 표가 아니라 해독된 8비트 색 번호를 화면에 복사한다.
#include "client/GifImage.h"
#include <algorithm>
#include <array>
#include <cstring>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 FitGifToHeight, DecodeBackgroundGif, DecodeGif 함수가 있다.
namespace netstorm::client {
// 결과에는 GIF 경로를 잇지 않는다. 타이틀의 두 배 그림은 별도의 고해상도 BMP가 맡는다.
// 세로를 정확히 맞추고 가로는 같은 배율을 반올림한다. 픽셀 중심을 표본으로 삼아 세 판본의 표시를 맞춘다.
IndexedImage FitGifToHeight(const IndexedImage& image, int height) {
    if (!image.width || !image.height || height<=0) throw std::invalid_argument("타이틀 확대의 유효한 그림/화면 높이 필요");
    if (image.height==static_cast<std::size_t>(height)) { auto same=image;same.picture.clear();return same; }
    const auto width=std::max<std::size_t>(1,(image.width*static_cast<std::size_t>(height)+image.height/2)/image.height); // 비율 유지 뒤 가장 가까운 정수 폭이다.
    IndexedImage result{width,static_cast<std::size_t>(height),std::vector<std::uint8_t>(width*height),std::vector<std::uint8_t>(width*height)}; // 원본을 바꾸지 않는 표시용 픽셀이다.
    for (std::size_t y=0;y<result.height;++y) { // 출력 행의 중심과 가장 가까운 원본 행을 선택한다.
        const auto sourceY=(2*y+1)*image.height/(2*result.height); // 원본 행 번호다.
        for (std::size_t x=0;x<width;++x) { // 각 열의 색 번호와 투명도를 같은 원본 픽셀에서 복사한다.
            const auto source=sourceY*image.width+(2*x+1)*image.width/(2*width),target=y*width+x; // 원본/출력의 선형 위치다.
            result.indices[target]=image.indices[source];result.opacity[target]=image.opacity[source];
        }
    }
    return result;
}
// 이 파일 안에서만 쓰는 도우미다: GifReader.
namespace {
// 원본 자료보다 큰 손상 파일의 무제한 할당을 막는 이미지 픽셀 한도.
constexpr std::size_t kMaxGifPixels = 16 * 1024 * 1024;
// 파일 경계를 검사하며 GIF의 바이트·리틀 엔디언 정수·서브 블록을 읽는다.
class GifReader {
public:
    // 읽기 전용 파일 버퍼를 참조한다.
    explicit GifReader(std::span<const std::uint8_t> bytes) : bytes_(bytes) {}
    // 다음 바이트를 읽는다.
    unsigned Byte() { if (position_ >= bytes_.size()) throw std::runtime_error("Truncated GIF"); return bytes_[position_++]; }
    // GIF의 16비트 정수.
    unsigned Word() { const auto low = Byte(); return low | Byte() << 8; }
    // 색 표 등 사용하지 않는 바이트도 파일 경계를 검사한다.
    void Skip(std::size_t count) { if (count > bytes_.size() - position_) throw std::runtime_error("Truncated GIF table"); position_ += count; }
    // 길이 바이트가 0인 끝까지 서브 블록을 합친다.
    std::vector<std::uint8_t> Blocks() {
        std::vector<std::uint8_t> result;
        // GIF 이미지 데이터와 확장 데이터의 공통 길이 규칙.
        for (auto size = Byte(); size != 0; size = Byte()) {
            if (size > bytes_.size() - position_) throw std::runtime_error("Truncated GIF block");
            result.insert(result.end(), bytes_.begin() + position_, bytes_.begin() + position_ + size); position_ += size;
        }
        return result;
    }
private:
    // bytes_: 필드 접근이나 파일 읽기에 사용하는 원시 바이트.
    std::span<const std::uint8_t> bytes_;
    // position_: 현재 좌표 또는 저장소의 읽기 위치.
    std::size_t position_{};
};
// LSB부터 읽는 GIF LZW. 사전 재설정·코드 폭 증가·자기 참조 코드를 처리한다.
std::vector<std::uint8_t> Lzw(std::span<const std::uint8_t> bytes, unsigned minimum, std::size_t pixels) {
    if (minimum < 2 || minimum > 8) throw std::runtime_error("Invalid GIF LZW code size");
    const unsigned clear = 1u << minimum, end = clear + 1;
    std::array<unsigned, 4096> prefix{}; std::array<std::uint8_t, 4096> suffix{}, stack{};
    unsigned next = end + 1, width = minimum + 1, previous = 4096, first = 0;
    std::size_t bit = 0;
    std::vector<std::uint8_t> output; output.reserve(pixels);
    // 종료 코드까지 읽으며 예상 픽셀 수를 넘는 출력은 거부한다.
    while (bit + width <= bytes.size() * 8) {
        unsigned code = 0;
        // 가변 길이 코드를 낮은 비트부터 모은다.
        for (unsigned i = 0; i < width; ++i, ++bit) code |= ((bytes[bit / 8] >> (bit % 8)) & 1u) << i;
        if (code == clear) { next = end + 1; width = minimum + 1; previous = 4096; continue; }
        if (code == end) { if (output.size() != pixels) throw std::runtime_error("GIF pixel count mismatch"); return output; }
        const unsigned input = code; std::size_t count = 0;
        if (code == next && previous != 4096) { stack[count++] = static_cast<std::uint8_t>(first); code = previous; }
        else if (code >= next) throw std::runtime_error("Invalid GIF LZW code");
        // 접두 사전을 역순으로 풀며 순환·범위 밖 참조를 막는다.
        while (code >= clear) {
            if (code <= end || code >= next || count >= stack.size() - 1) throw std::runtime_error("Invalid GIF LZW dictionary");
            stack[count++] = suffix[code]; code = prefix[code];
        }
        first = code; stack[count++] = static_cast<std::uint8_t>(code);
        if (count > pixels - output.size()) throw std::runtime_error("GIF output overflow");
        // 역순 스택을 실제 픽셀 순서로 기록한다.
        while (count != 0) output.push_back(stack[--count]);
        if (previous != 4096 && next < 4096) {
            prefix[next] = previous; suffix[next] = static_cast<std::uint8_t>(first); ++next;
            if (next == (1u << width) && width < 12) ++width;
        }
        previous = input;
    }
    throw std::runtime_error("Missing GIF LZW end code");
}
}
// 원문 배경 로더는 전역 팔레트 바로 뒤의 descriptor 치수를 쓰고 이미지 오프셋을 무시한다.
IndexedImage DecodeBackgroundGif(std::span<const std::uint8_t> bytes) {
    if (bytes.size()<13) throw std::runtime_error("Truncated BackgroundGif header");
    const std::size_t descriptor=13+((bytes[10]&0x80) ? (3U<<((bytes[10]&7)+1)) : 0U); //407171의 실제 첫 이미지 위치다.
    if (descriptor>bytes.size() || bytes.size()-descriptor<10 || bytes[descriptor]!=0x2c) throw std::runtime_error("BackgroundGif first descriptor required");
    std::vector<std::uint8_t> normalized(bytes.begin(),bytes.end()); // 보호 파일은 수정하지 않고 공통 LZW에만 첫 이미지의 독립 캔버스를 전달한다.
    std::copy_n(bytes.begin()+descriptor+5,4,normalized.begin()+6);std::fill_n(normalized.begin()+descriptor+1,4,std::uint8_t{});return DecodeGif(normalized);
}
// 첫 이미지까지 확장을 건너뛴다. 게임 배경에는 애니메이션 GIF를 사용하지 않는다.
IndexedImage DecodeGif(std::span<const std::uint8_t> bytes) {
    if (bytes.size() < 13 || (std::memcmp(bytes.data(), "GIF87a", 6) != 0 && std::memcmp(bytes.data(), "GIF89a", 6) != 0))
        throw std::runtime_error("Invalid GIF signature");
    GifReader reader(bytes); reader.Skip(6);
    const auto width = reader.Word(), height = reader.Word(), packed = reader.Byte(), background = reader.Byte(); reader.Byte();
    if (width == 0 || height == 0 || static_cast<std::size_t>(width) * height > kMaxGifPixels) throw std::runtime_error("Invalid GIF dimensions");
    if (packed & 0x80) reader.Skip(3u << ((packed & 7) + 1));
    int transparent = -1;
    // 그래픽 제어 확장의 투명 번호를 첫 이미지에 적용한다.
    while (true) {
        const auto marker = reader.Byte();
        if (marker == 0x21) {
            const auto kind = reader.Byte(); const auto data = reader.Blocks();
            if (kind == 0xf9 && data.size() == 4 && (data[0] & 1)) transparent = data[3];
            continue;
        }
        if (marker != 0x2c) throw std::runtime_error("Missing GIF image");
        const auto left = reader.Word(), top = reader.Word(), imageWidth = reader.Word(), imageHeight = reader.Word(), flags = reader.Byte();
        if (imageWidth == 0 || imageHeight == 0 || left + imageWidth > width || top + imageHeight > height) throw std::runtime_error("Invalid GIF image bounds");
        if (flags & 0x80) reader.Skip(3u << ((flags & 7) + 1));
        const auto minimum = reader.Byte(); const auto compressed = reader.Blocks();
        const auto decoded = Lzw(compressed, minimum, static_cast<std::size_t>(imageWidth) * imageHeight);
        IndexedImage result{width, height, std::vector<std::uint8_t>(static_cast<std::size_t>(width) * height, static_cast<std::uint8_t>(background)),
            std::vector<std::uint8_t>(static_cast<std::size_t>(width) * height, transparent < 0 ? 255 : 0)};
        std::size_t source = 0;
        // 한 행의 색 번호와 투명 여부를 논리 화면에 옮긴다.
        const auto row = [&](unsigned y) {
            // 이미지 사각형의 실제 픽셀만 채운다.
            for (unsigned x = 0; x < imageWidth; ++x) {
                const auto index = static_cast<std::size_t>(top + y) * width + left + x;
                const auto color = decoded[source++]; result.indices[index] = color; result.opacity[index] = color == transparent ? 0 : 255;
            }
        };
        if (flags & 0x40) {
            // GIF 인터레이스의 네 순회 시작 행과 간격.
            constexpr std::array<unsigned, 4> starts{0, 4, 2, 1}, steps{8, 8, 4, 2};
            // 네 패스를 순서대로 실제 행에 배치한다.
            for (std::size_t pass = 0; pass < starts.size(); ++pass)
                // 현재 패스의 행.
                for (unsigned y = starts[pass]; y < imageHeight; y += steps[pass]) row(y);
        } else {
            // 일반 GIF는 위에서 아래로 이어진다.
            for (unsigned y = 0; y < imageHeight; ++y) row(y);
        }
        return result;
    }
}
}
