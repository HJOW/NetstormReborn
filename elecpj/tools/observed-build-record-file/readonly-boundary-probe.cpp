// 읽기 전용 정상 파일에서 암묵적 버퍼 flush 실패 이후의 fprintf를 관측한다.
#include <cstdio>
#include <filesystem>
#include <fcntl.h>
#include <io.h>
#include <share.h>
#include <stdexcept>
#include <string>

// 여러 줄을 기록하며 각 CRT 반환과 오류 비트를 수집한다.
int main(int argc,char** argv) {
    if (argc!=2 || std::filesystem::exists(argv[1])) throw std::invalid_argument("새 검사 파일 경로 필요");
    FILE* create{};if (fopen_s(&create,argv[1],"w") || !create) throw std::runtime_error("검사 파일 생성 실패");std::fclose(create);
    int descriptor{};if (_sopen_s(&descriptor,argv[1],_O_RDONLY,_SH_DENYNO,0)) throw std::runtime_error("읽기 전용 파일 열기 실패");
    FILE* file=_fdopen(descriptor,"w");if (!file) { _close(descriptor);throw std::runtime_error("읽기 전용 FILE 결합 실패"); }
    const std::string line(99,'x');
    for (int index=1;index<=85;++index) { // 실제 4096BYTE 경계를 두 번 넘긴다.
        const int result=std::fprintf(file,"%s\n",line.c_str());std::printf("line\t%d\t%d\t%d\n",index,result,std::ferror(file));
    }
    const int close=std::fclose(file);std::printf("close\t%d\n",close);
}
