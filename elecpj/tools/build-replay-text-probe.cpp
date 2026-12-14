// 실제 MSVC 텍스트 FILE의 CRLF·Ctrl-Z 처리를 바이트로 관측한다.
#include <cstdio>
#include <iostream>

// 지정된 검사 파일만 읽고 소비한 바이트를 순서대로 출력한다.
int wmain(int argc, wchar_t** argv) {
    if (argc != 2) return 2;
    FILE* file = nullptr; if (_wfopen_s(&file, argv[1], L"r") != 0 || !file) return 3;
    // FILE이 보고한 EOF까지 모든 바이트를 읽는다.
    for (int value = std::fgetc(file); value != EOF; value = std::fgetc(file)) std::cout << value << ' ';
    const bool failed = std::ferror(file) != 0; std::fclose(file); return failed ? 4 : 0;
}
