// flush 실패 뒤 새 기록 없이 fclose 반환을 관측한다.
#include <cstdio>
#include <filesystem>
#include <fcntl.h>
#include <io.h>
#include <share.h>
#include <stdexcept>

// 읽기 전용 정상 디스크립터로 구성한 별도 FILE만 사용한다.
int main(int argc,char** argv) {
    if (argc!=2 || std::filesystem::exists(argv[1])) throw std::invalid_argument("새 검사 파일 경로 필요");
    FILE* create{};if (fopen_s(&create,argv[1],"w") || !create) throw std::runtime_error("검사 파일 생성 실패");std::fclose(create);
    int descriptor{};if (_sopen_s(&descriptor,argv[1],_O_RDONLY,_SH_DENYNO,0)) throw std::runtime_error("읽기 전용 파일 열기 실패");
    FILE* file=_fdopen(descriptor,"w");if (!file) { _close(descriptor);throw std::runtime_error("읽기 전용 FILE 결합 실패"); }
    std::fprintf(file,"first\n");const int flush=std::fflush(file);std::printf("flush\t%d\t%d\n",flush,std::ferror(file));
    const int close=std::fclose(file);std::printf("close\t%d\n",close);
}
