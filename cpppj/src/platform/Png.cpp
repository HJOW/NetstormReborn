// PNG/zlib 구현이다. 고정 Huffman 코드와 해시 체인 LZ77로 압축하며 결과는 표준 zlib/PNG 디코더가 읽는다.
#include "platform/Png.h"
#include <algorithm>
#include <array>
#include <stdexcept>

namespace netstorm::platform { // 이미지 파일 형식 부품이다.
namespace { // 압축기 내부 표와 비트 기록기다.
// CRC-32 표다(다항식 0xEDB88320). 첫 사용 때 한 번 계산한다.
const std::array<std::uint32_t, 256>& CrcTable() {
    static const auto table = [] { // 바이트별 CRC 나머지를 미리 계산한다.
        std::array<std::uint32_t, 256> result{};
        for (std::uint32_t index = 0; index < 256; ++index) { // 한 바이트 값의 8비트 시프트를 누적한다.
            std::uint32_t value = index;
            // 한 바이트의 8비트를 다항식으로 누적해 CRC 표의 값을 만든다.
            for (int bit = 0; bit < 8; ++bit) value = (value & 1U) ? (0xedb88320U ^ (value >> 1)) : (value >> 1);
            result[index] = value;
        }
        return result;
    }();
    return table;
}
// deflate 길이 부호(257..285)의 기본 길이와 추가 비트 수다.
constexpr std::array<std::uint16_t, 29> kLengthBase{3, 4, 5, 6, 7, 8, 9, 10, 11, 13, 15, 17, 19, 23, 27, 31, 35, 43, 51, 59, 67, 83, 99, 115, 131, 163, 195, 227, 258};
constexpr std::array<std::uint8_t, 29> kLengthExtra{0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 0};
// deflate 거리 부호(0..29)의 기본 거리와 추가 비트 수다.
constexpr std::array<std::uint16_t, 30> kDistanceBase{1, 2, 3, 4, 5, 7, 9, 13, 17, 25, 33, 49, 65, 97, 129, 193, 257, 385, 513, 769, 1025, 1537, 2049, 3073, 4097, 6145, 8193, 12289, 16385, 24577};
constexpr std::array<std::uint8_t, 30> kDistanceExtra{0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12, 12, 13, 13};

// 비트를 낮은 비트부터 채워 바이트로 내보내는 기록기다.
struct BitWriter {
    std::vector<std::uint8_t>& out; // 결과 바이트열이다.
    std::uint64_t bits{};           // 아직 내보내지 않은 비트 누산기다.
    unsigned count{};               // 누산기에 든 비트 수다.
    // value의 낮은 width비트를 LSB 우선으로 쓴다(추가 비트/블록 머리용).
    void Put(std::uint32_t value, unsigned width) {
        bits |= static_cast<std::uint64_t>(value) << count;
        count += width;
        while (count >= 8) { out.push_back(static_cast<std::uint8_t>(bits & 0xffU)); bits >>= 8; count -= 8; } // 가득 찬 바이트를 내보낸다.
    }
    // Huffman 부호는 MSB부터 읽히므로 비트를 뒤집어 쓴다.
    void PutCode(std::uint32_t code, unsigned width) {
        std::uint32_t reversed = 0;
        for (unsigned bit = 0; bit < width; ++bit) reversed |= ((code >> bit) & 1U) << (width - 1 - bit); // 부호 비트 순서를 뒤집는다.
        Put(reversed, width);
    }
    // 남은 비트를 0으로 채워 바이트 경계로 맞춘다.
    void Flush() { if (count) { out.push_back(static_cast<std::uint8_t>(bits & 0xffU)); bits = 0; count = 0; } }
};
// 고정 Huffman 부호로 리터럴/길이 심볼(0..287)을 쓴다.
void PutLiteralLength(BitWriter& writer, unsigned symbol) {
    if (symbol <= 143) writer.PutCode(0x30U + symbol, 8);
    else if (symbol <= 255) writer.PutCode(0x190U + (symbol - 144), 9);
    else if (symbol <= 279) writer.PutCode(symbol - 256, 7);
    else writer.PutCode(0xc0U + (symbol - 280), 8);
}
}

// 자료의 CRC-32를 계산한다. seed로 이어서 계산할 수 있다.
std::uint32_t Crc32(std::span<const std::uint8_t> data, std::uint32_t seed) {
    std::uint32_t value = ~seed;
    for (const auto byte : data) value = CrcTable()[(value ^ byte) & 0xffU] ^ (value >> 8); // 바이트마다 표를 한 번 조회한다.
    return ~value;
}
// 자료의 Adler-32 검사값을 계산한다.
std::uint32_t Adler32(std::span<const std::uint8_t> data) {
    std::uint32_t a = 1, b = 0;
    for (const auto byte : data) { a = (a + byte) % 65521U; b = (b + a) % 65521U; } // 두 합을 모듈로 65521로 누적한다.
    return (b << 16) | a;
}

// 자료를 고정 Huffman과 LZ77로 압축해 zlib 형식으로 돌려준다.
std::vector<std::uint8_t> ZlibCompress(std::span<const std::uint8_t> data) {
    std::vector<std::uint8_t> out;
    out.reserve(data.size() / 4 + 64);
    out.push_back(0x78); out.push_back(0x9c); // zlib 머리: deflate, 32KB 창, 기본 압축 수준이다.
    BitWriter writer{out};
    writer.Put(1, 1); // BFINAL=1
    writer.Put(1, 2); // BTYPE=01(고정 Huffman)
    constexpr std::size_t kHashSize = 1U << 15, kWindow = 32768, kMaxMatch = 258, kMinMatch = 3, kMaxChain = 32;
    std::vector<std::int32_t> head(kHashSize, -1), previous(data.size(), -1); // 해시별 최근 위치와 같은 해시의 이전 위치 사슬이다.
    const auto hash = [&](std::size_t at) { return ((static_cast<std::uint32_t>(data[at]) << 10) ^ (static_cast<std::uint32_t>(data[at + 1]) << 5) ^ data[at + 2]) & (kHashSize - 1); }; // 3바이트 해시다.
    std::size_t at = 0;
    while (at < data.size()) { // 위치마다 가장 긴 앞선 일치를 찾아 (길이,거리) 또는 리터럴로 쓴다.
        std::size_t bestLength = 0, bestDistance = 0;
        if (at + kMinMatch <= data.size()) {
            const auto key = hash(at);
            std::int32_t candidate = head[key];
            for (std::size_t chain = 0; candidate >= 0 && chain < kMaxChain; ++chain) { // 같은 해시 후보를 최대 kMaxChain개 비교한다.
                const std::size_t distance = at - static_cast<std::size_t>(candidate);
                if (distance > kWindow) break;
                std::size_t length = 0;
                const std::size_t limit = std::min(kMaxMatch, data.size() - at);
                while (length < limit && data[static_cast<std::size_t>(candidate) + length] == data[at + length]) ++length; // 겹치는 일치도 허용한다.
                if (length > bestLength) { bestLength = length; bestDistance = distance; if (length == limit) break; }
                candidate = previous[static_cast<std::size_t>(candidate)];
            }
        }
        const auto advance = [&](std::size_t count) { // count개 위치를 해시 사슬에 등록하고 앞으로 간다.
            // count개 위치를 해시 사슬에 등록하며 읽기 위치를 앞으로 옮긴다.
            for (std::size_t step = 0; step < count; ++step, ++at) {
                if (at + kMinMatch <= data.size()) { const auto key = hash(at); previous[at] = head[key]; head[key] = static_cast<std::int32_t>(at); }
            }
        };
        if (bestLength >= kMinMatch) {
            unsigned code = 0; // 길이 부호 번호(0..28)다.
            // 일치 길이에 해당하는 길이 부호 번호를 찾는다.
            while (code + 1 < kLengthBase.size() && kLengthBase[code + 1] <= bestLength) ++code;
            PutLiteralLength(writer, 257 + code);
            if (kLengthExtra[code]) writer.Put(static_cast<std::uint32_t>(bestLength - kLengthBase[code]), kLengthExtra[code]);
            unsigned distanceCode = 0; // 거리 부호 번호(0..29)다.
            // 일치 거리에 해당하는 거리 부호 번호를 찾는다.
            while (distanceCode + 1 < kDistanceBase.size() && kDistanceBase[distanceCode + 1] <= bestDistance) ++distanceCode;
            writer.PutCode(distanceCode, 5);
            if (kDistanceExtra[distanceCode]) writer.Put(static_cast<std::uint32_t>(bestDistance - kDistanceBase[distanceCode]), kDistanceExtra[distanceCode]);
            advance(bestLength);
        } else {
            PutLiteralLength(writer, data[at]);
            advance(1);
        }
    }
    PutLiteralLength(writer, 256); // 블록 끝이다.
    writer.Flush();
    const auto adler = Adler32(data);
    for (int shift = 24; shift >= 0; shift -= 8) out.push_back(static_cast<std::uint8_t>(adler >> shift)); // Adler-32는 빅 엔디언이다.
    return out;
}

namespace { // PNG 청크 조립이다.
// 빅 엔디언 32비트를 덧붙인다.
void PutBe32(std::vector<std::uint8_t>& out, std::uint32_t value) { for (int shift = 24; shift >= 0; shift -= 8) out.push_back(static_cast<std::uint8_t>(value >> shift)); }
// 길이+종류+자료+CRC의 청크 하나를 덧붙인다.
void PutChunk(std::vector<std::uint8_t>& out, const char (&type)[5], std::span<const std::uint8_t> payload) {
    PutBe32(out, static_cast<std::uint32_t>(payload.size()));
    const auto crcStart = out.size();
    out.insert(out.end(), type, type + 4);
    out.insert(out.end(), payload.begin(), payload.end());
    PutBe32(out, Crc32(std::span<const std::uint8_t>(out).subspan(crcStart))); // 종류와 자료에 대한 CRC다.
}
// 공통 머리(IHDR)를 만든다.
std::vector<std::uint8_t> Header(std::uint32_t width, std::uint32_t height, std::uint8_t colorType) {
    std::vector<std::uint8_t> ihdr;
    PutBe32(ihdr, width); PutBe32(ihdr, height);
    ihdr.insert(ihdr.end(), {8, colorType, 0, 0, 0}); // 비트 깊이 8, 색 종류, 압축/필터/인터레이스 0이다.
    return ihdr;
}
// 서명과 IHDR/(PLTE)/IDAT/IEND를 이어 PNG 한 장을 만든다.
std::vector<std::uint8_t> Assemble(std::uint32_t width, std::uint32_t height, std::uint8_t colorType, std::span<const std::uint8_t> palette, const std::vector<std::uint8_t>& raw) {
    std::vector<std::uint8_t> png{0x89, 'P', 'N', 'G', 0x0d, 0x0a, 0x1a, 0x0a};
    PutChunk(png, "IHDR", Header(width, height, colorType));
    if (!palette.empty()) PutChunk(png, "PLTE", palette);
    PutChunk(png, "IDAT", ZlibCompress(raw));
    PutChunk(png, "IEND", {});
    return png;
}
}

// 팔레트 인덱스 이미지를 PNG 바이트로 인코딩한다.
std::vector<std::uint8_t> EncodePngIndexed(std::uint32_t width, std::uint32_t height, std::uint32_t pitch,
                                           std::span<const std::uint8_t> pixels, std::span<const std::uint8_t, 768> palette) {
    if (!width || !height || pitch < width || static_cast<std::uint64_t>(pitch) * (height - 1) + width > pixels.size()) throw std::invalid_argument("PNG 인덱스 이미지 크기 범위");
    std::vector<std::uint8_t> raw;
    raw.reserve(static_cast<std::size_t>(width + 1) * height);
    for (std::uint32_t y = 0; y < height; ++y) { // 행마다 필터 종류 0(없음) 한 바이트와 픽셀을 쓴다.
        raw.push_back(0);
        const auto row = pixels.subspan(static_cast<std::size_t>(y) * pitch, width);
        raw.insert(raw.end(), row.begin(), row.end());
    }
    return Assemble(width, height, 3, palette, raw);
}
// RGBA 픽셀 이미지를 PNG 바이트로 인코딩한다.
std::vector<std::uint8_t> EncodePngRgba(std::uint32_t width, std::uint32_t height, std::span<const std::uint8_t> rgba) {
    if (!width || !height || static_cast<std::uint64_t>(width) * height * 4 > rgba.size()) throw std::invalid_argument("PNG RGBA 이미지 크기 범위");
    std::vector<std::uint8_t> raw;
    raw.reserve(static_cast<std::size_t>(width * 4 + 1) * height);
    for (std::uint32_t y = 0; y < height; ++y) { // 행마다 필터 0 한 바이트와 RGBA 픽셀을 쓴다.
        raw.push_back(0);
        const auto row = rgba.subspan(static_cast<std::size_t>(y) * width * 4, static_cast<std::size_t>(width) * 4);
        raw.insert(raw.end(), row.begin(), row.end());
    }
    return Assemble(width, height, 6, {}, raw);
}
namespace { // 해독기의 비트 읽기와 Huffman 표다. (2026-12-30 CP1594)
// 낮은 비트부터 읽는 입력이다. 끝을 넘으면 손상으로 본다.
struct BitReader {
    std::span<const std::uint8_t> data; std::size_t at{}; std::uint32_t bits{}; unsigned count{}; // 입력과 위치, 아직 쓰지 않은 비트다.
    // width비트(0~16)를 읽는다.
    std::uint32_t Get(unsigned width) {
        while (count < width) { if (at >= data.size()) throw std::runtime_error("zlib 자료가 잘렸다"); bits |= static_cast<std::uint32_t>(data[at++]) << count; count += 8; } // 모자란 만큼 바이트를 더 읽는다.
        const auto value = bits & ((1U << width) - 1U); bits >>= width; count -= width; return value;
    }
    void Align() { bits = 0; count = 0; } // 바이트 경계로 넘어간다. 한 번에 한 바이트씩만 읽으므로 버리는 비트는 현재 바이트의 나머지뿐이다.
};
// 부호 길이로 만든 정규 Huffman 표다.
struct Huffman {
    std::array<std::uint16_t, 16> counts{}; std::vector<std::uint16_t> symbols; // 길이별 부호 수와 부호 순서의 심볼이다.
    // 부호 길이 목록으로 Huffman 복호 표를 만든다. 부호가 넘치면 손상 예외를 던진다.
    explicit Huffman(std::span<const std::uint8_t> lengths) : symbols(lengths.size()) {
        for (const auto length : lengths) ++counts[length]; // 길이마다 센다.
        counts[0] = 0; int left = 1;
        for (unsigned length = 1; length < 16; ++length) { left = left * 2 - counts[length]; if (left < 0) throw std::runtime_error("zlib Huffman 표 손상"); } // 부호가 넘치면 손상이다.
        std::array<std::uint16_t, 16> offsets{};
        for (unsigned length = 1; length < 15; ++length) offsets[length + 1] = static_cast<std::uint16_t>(offsets[length] + counts[length]); // 길이별 시작 위치다.
        for (std::size_t symbol = 0; symbol < lengths.size(); ++symbol) if (lengths[symbol]) symbols[offsets[lengths[symbol]]++] = static_cast<std::uint16_t>(symbol); // 같은 길이는 번호순이다.
    }
    // 부호 하나를 읽는다.
    unsigned Read(BitReader& input) const {
        int code = 0, first = 0, index = 0;
        for (unsigned length = 1; length < 16; ++length) { // 한 비트씩 늘려 가며 그 길이의 부호 범위를 확인한다.
            code |= static_cast<int>(input.Get(1)); const int size = counts[length];
            if (code - size < first) return symbols[static_cast<std::size_t>(index + code - first)];
            index += size; first = (first + size) << 1; code <<= 1;
        }
        throw std::runtime_error("zlib Huffman 부호 손상");
    }
};
// 큰 끝부터인 32비트를 읽는다.
std::uint32_t Be32(std::span<const std::uint8_t> bytes, std::size_t at) { return static_cast<std::uint32_t>(bytes[at]) << 24 | static_cast<std::uint32_t>(bytes[at + 1]) << 16 | static_cast<std::uint32_t>(bytes[at + 2]) << 8 | bytes[at + 3]; }
}
// zlib 자료를 최대 limit 바이트까지 해제해 돌려준다.
std::vector<std::uint8_t> ZlibDecompress(std::span<const std::uint8_t> data, std::size_t limit) {
    if (data.size() < 6 || (data[0] & 15) != 8 || (data[0] * 256 + data[1]) % 31 != 0 || (data[1] & 32)) throw std::runtime_error("zlib 머리 손상");
    BitReader input{data.subspan(2, data.size() - 6)}; std::vector<std::uint8_t> out;
    const auto room = [&](std::size_t size) { if (size > limit - out.size()) throw std::runtime_error("zlib 결과가 예상보다 크다"); }; // 손상된 자료의 무제한 할당을 막는다.
    for (bool last = false; !last;) { // 마지막 표시가 있는 블록까지 푼다.
        last = input.Get(1) != 0; const auto type = input.Get(2);
        if (type == 0) { // 압축하지 않은 블록이다.
            input.Align(); const auto size = input.Get(16); if ((size ^ input.Get(16)) != 0xffffU || size > input.data.size() - input.at) throw std::runtime_error("zlib 저장 블록 손상");
            room(size); out.insert(out.end(), input.data.begin() + input.at, input.data.begin() + input.at + size); input.at += size; continue;
        }
        if (type == 3) throw std::runtime_error("zlib 블록 종류 손상");
        std::array<std::uint8_t, 320> lengths{}; std::size_t literals = 288, distances = 30;
        if (type == 1) for (std::size_t i = 0; i < 288; ++i) lengths[i] = i < 144 ? 8 : i < 256 ? 9 : i < 280 ? 7 : 8; // 고정 표다.
        if (type == 1) std::fill_n(lengths.begin() + 288, distances, std::uint8_t{5});
        else { // 부호 길이 자체도 Huffman으로 묶인 동적 표다.
            constexpr std::array<std::uint8_t, 19> order{16, 17, 18, 0, 8, 7, 9, 6, 10, 5, 11, 4, 12, 3, 13, 2, 14, 1, 15}; std::array<std::uint8_t, 19> meta{};
            literals = input.Get(5) + 257; distances = input.Get(5) + 1; const auto used = input.Get(4) + 4;
            for (std::size_t i = 0; i < used; ++i) meta[order[i]] = static_cast<std::uint8_t>(input.Get(3)); // 정해진 순서로 온다.
            const Huffman table(meta);
            for (std::size_t i = 0; i < literals + distances;) { // 두 표의 길이가 이어져 있다.
                const auto symbol = table.Read(input); if (symbol < 16) { lengths[i++] = static_cast<std::uint8_t>(symbol); continue; }
                if (symbol == 16 && !i) throw std::runtime_error("zlib 부호 길이 손상");
                const auto value = symbol == 16 ? lengths[i - 1] : std::uint8_t{}; const auto repeat = symbol == 16 ? 3 + input.Get(2) : symbol == 17 ? 3 + input.Get(3) : 11 + input.Get(7);
                if (repeat > literals + distances - i) throw std::runtime_error("zlib 부호 길이 손상");
                std::fill_n(lengths.begin() + i, repeat, value); i += repeat;
            }
        }
        const Huffman literal(std::span(lengths).first(literals)), distance(std::span(lengths).subspan(literals, distances));
        for (;;) { // 끝 부호 256까지 글자와 되풀이를 푼다.
            const auto symbol = literal.Read(input); if (symbol == 256) break;
            if (symbol < 256) { room(1); out.push_back(static_cast<std::uint8_t>(symbol)); continue; }
            if (symbol > 285) throw std::runtime_error("zlib 길이 부호 손상");
            const std::size_t length = kLengthBase[symbol - 257] + input.Get(kLengthExtra[symbol - 257]); const auto code = distance.Read(input); if (code > 29) throw std::runtime_error("zlib 거리 부호 손상");
            const std::size_t back = kDistanceBase[code] + input.Get(kDistanceExtra[code]); if (back > out.size()) throw std::runtime_error("zlib 거리 손상");
            room(length); for (std::size_t i = 0; i < length; ++i) out.push_back(out[out.size() - back]); // 겹친 되풀이는 방금 쓴 값을 다시 읽는다.
        }
    }
    if (Adler32(out) != Be32(data, data.size() - 4)) throw std::runtime_error("zlib 검사합이 다르다");
    return out;
}
// PNG를 해석해 RGBA 픽셀 이미지로 돌려준다.
PngPixels DecodePngRgba(std::span<const std::uint8_t> png) {
    constexpr std::array<std::uint8_t, 8> signature{0x89, 'P', 'N', 'G', 0x0d, 0x0a, 0x1a, 0x0a};
    if (png.size() < 8 || !std::equal(signature.begin(), signature.end(), png.begin())) throw std::runtime_error("PNG 서명이 아니다");
    PngPixels image; std::size_t channels = 4; std::vector<std::uint8_t> packed;
    for (std::size_t at = 8; at + 12 <= png.size();) { // 청크를 차례로 읽는다.
        const std::size_t length = Be32(png, at); if (length > png.size() - at - 12) throw std::runtime_error("PNG 청크가 잘렸다");
        const auto type = Be32(png, at + 4); const auto body = png.subspan(at + 8, length);
        if (Crc32(png.subspan(at + 4, length + 4)) != Be32(png, at + 8 + length)) throw std::runtime_error("PNG 검사합이 다르다");
        if (type == 0x49484452U) { // IHDR
            if (length < 13 || body[8] != 8 || (body[9] != 2 && body[9] != 6) || body[12] != 0) throw std::runtime_error("8비트 RGB·RGBA 비인터레이스 PNG만 읽는다");
            image.width = Be32(body, 0); image.height = Be32(body, 4); channels = body[9] == 6 ? 4 : 3;
        } else if (type == 0x49444154U) packed.insert(packed.end(), body.begin(), body.end()); // IDAT
        else if (type == 0x49454e44U) break; // IEND
        at += 12 + length;
    }
    if (!image.width || !image.height || image.width > 16384 || image.height > 16384) throw std::runtime_error("PNG 크기 오류");
    const std::size_t stride = image.width * channels, size = (stride + 1) * image.height; auto raw = ZlibDecompress(packed, size); if (raw.size() != size) throw std::runtime_error("PNG 픽셀이 모자란다");
    image.colors.resize(static_cast<std::size_t>(image.width) * image.height); std::vector<std::uint8_t> above(stride); // 첫 행의 위는 0이다.
    for (std::uint32_t y = 0; y < image.height; ++y) { // 행마다 필터를 되돌린다.
        auto* row = raw.data() + y * (stride + 1); const auto filter = *row++; if (filter > 4) throw std::runtime_error("PNG 필터 손상");
        for (std::size_t i = 0; i < stride; ++i) { // 왼쪽 a, 위 b, 왼쪽 위 c로 예측한 값에 차이를 더한다.
            const int a = i >= channels ? row[i - channels] : 0, b = above[i], c = i >= channels ? above[i - channels] : 0; int guess = 0;
            if (filter == 1) guess = a; else if (filter == 2) guess = b; else if (filter == 3) guess = (a + b) / 2;
            else if (filter == 4) { const int p = a + b - c, pa = p > a ? p - a : a - p, pb = p > b ? p - b : b - p, pc = p > c ? p - c : c - p; guess = pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
            row[i] = static_cast<std::uint8_t>(row[i] + guess);
        }
        std::copy_n(row, stride, above.begin());
        for (std::uint32_t x = 0; x < image.width; ++x) { const auto* pixel = row + x * channels; image.colors[static_cast<std::size_t>(y) * image.width + x] = pixel[0] | static_cast<std::uint32_t>(pixel[1]) << 8 | static_cast<std::uint32_t>(pixel[2]) << 16 | static_cast<std::uint32_t>(channels == 4 ? pixel[3] : 255) << 24; } // 채널을 한 색으로 모은다.
    }
    return image;
}
}
