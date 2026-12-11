// 보존한 초기 Regular 입력을 실제 C++ Host에 전달해 부착 결과를 출력한다.
#define main AssetDeletionProbeMain
#include "../asset-deletion-probe.cpp"
#undef main

// 원본 자산을 읽고 표준 입력의 현재 시각 비트·부모 TYPE·이벤트·payload 비트를 순서대로 처리한다.
int main(int argc, char** argv) {
    try {
        if (argc != 2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);
        files.RegisterArchive(std::filesystem::path(argv[1]) / "netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);
        DeletionProbeScene scene(assets);
        std::uint64_t timeBits{};
        std::uint32_t type{}, event{}, payload{};
        // 각 행은 독립 부모에 같은 현재 시각과 이벤트 입력을 전달한다.
        while (std::cin >> timeBits >> type >> event >> payload) {
            if (type >= scene.storage->types.size()) throw std::runtime_error("invalid parent type");
            const auto sid = scene.storage->pool.Allocate(2);
            auto raw = scene.storage->pool.AllocatedBytes(sid);
            std::fill(raw.begin(), raw.end(), std::uint8_t{0});
            raw[10] = static_cast<std::uint8_t>(type);
            scene.storage->types[type].flags2 |= 0x404200U;
            scene.storage->Processes().State().Now() = std::bit_cast<double>(timeBits);
            auto* process = scene.storage->Processes().Host().AddRegular(sid, event, std::bit_cast<float>(payload));
            if (!process) throw std::runtime_error("regular allocation failed");
            std::cout << std::bit_cast<std::uint64_t>(process->Time()) << '\t' << process->Event() << '\t'
                      << std::bit_cast<std::uint32_t>(process->Payload()) << '\t' << process->Count() << '\n';
        }
        if (!std::cin.eof()) throw std::runtime_error("invalid input");
        return 0;
    } catch (const std::exception& error) {
        std::cerr << error.what() << '\n';
        return 1;
    }
}
