// 그림 목록을 이름·설명·영문 이름으로 거르며 게임이나 저장소에는 접근하지 않는다.
const input = document.querySelector('#unit-search'); // 현재 언어의 접근성 레이블을 가진 입력이다.
const cards = [...document.querySelectorAll('article.unit')]; // 원문 HTML의 모든 설명은 검색 전에도 읽을 수 있다.
const count = document.querySelector('#result-count'); // 표시 개수를 스크린리더에도 통지한다.
const suffix = document.documentElement.lang === 'ko' ? '개 표시' : document.documentElement.lang === 'ja' ? '件表示' : 'shown'; // 개수 안내의 언어다.
// 검색 문자열을 대소문자 구분 없이 적용하고 카테고리 제목은 유지한다.
function filter() {
    const query = input.value.trim().toLocaleLowerCase(); // 입력은 HTML로 삽입하지 않는다.
    let shown = 0; // 현재 표시된 설명 카드 수다.
    for (const card of cards) { // 텍스트만 비교하여 외부 검색·정규식 실행을 피한다.
        card.hidden = !card.textContent.toLocaleLowerCase().includes(query);
        if (!card.hidden) shown += 1;
    }
    count.textContent = `${shown} / ${cards.length} ${suffix}`;
}
input.addEventListener('input', filter);
filter();
