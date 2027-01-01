// CPP IsExistingFortEntry의 같은 State1/2 또는 명시 비편집6만 허용한다. ordinary는 준비된 MainMenuFort 서비스의 값이다.
export function isExistingFortEntry(state, ordinary) { return state === 1 || state === 2 || (Boolean(ordinary) && state === 6); }
