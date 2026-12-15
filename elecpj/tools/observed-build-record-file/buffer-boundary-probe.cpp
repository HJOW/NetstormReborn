// 새 파일에서 여러 fprintf 기록의 CRT 버퍼 경계와 실제 크기를 관측한다.
#include <cstdio>
#include <filesystem>
#include <stdexcept>
#include <string>

// 같은 길이의 줄을 반복하며 파일 포인터와 다른 핸들이 볼 수 있는 크기를 기록한다.
int main(int argc,char** argv) {
    if (argc!=2 || std::filesystem::exists(argv[1])) throw std::invalid_argument("새 검사 파일 경로 필요");
    FILE* file{};if (fopen_s(&file,argv[1],"w") || !file) throw std::runtime_error("검사 파일 열기 실패");
    const std::string line(99,'x');
    for (int index=1;index<=100;++index) { // 각 fprintf 반환 뒤 OS 파일 길이를 별도로 읽는다.
        std::fprintf(file,"%s\n",line.c_str());
        std::printf("line\t%d\t%ld\t%llu\n",index,std::ftell(file),static_cast<unsigned long long>(std::filesystem::file_size(argv[1])));
    }
    std::fclose(file);
    std::printf("closed\t%llu\n",static_cast<unsigned long long>(std::filesystem::file_size(argv[1])));
}
