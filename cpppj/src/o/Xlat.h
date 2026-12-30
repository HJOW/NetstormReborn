// 원본 Xlat.cpp의 번역 블록 읽기·동일 원문 덮어쓰기·영어 폴백.
#pragma once
#include <string>
#include <string_view>
#include <unordered_map>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 XlatTable 형식이 있다.
namespace netstorm::o {
// 언어별 용어 키에 대응하는 번역 문자열을 조회하는 표이다.
class XlatTable {
public:
    // UTF-8 텍스트에서 첫 글자가 '*', '-', '='인 구분 줄을 파싱한다.
    explicit XlatTable(std::string text);
    // 원본 언어 번호 0·1은 원문, 나머지는 번역 실패 시 원문을 돌려준다.
    std::string Translate(std::string_view original, int languageNumber) const;
    std::string_view TranslateView(std::string_view original,int languageNumber) const; //같은현재번역저장소를빌리며메뉴포인터비교가임시string주소를쓰지않도록한다.폴백은입력뷰그대로다.
    // 중복 원문을 제외한 실제 번역 키 개수.
    std::size_t Size() const;
private:
    // translations_: 용어 키를 언어별 표시 문자열로 바꾸는 번역표.
    std::unordered_map<std::string, std::string> translations_;
};
}
