// CPP RawSavedStateWrite의 웹 공용 부모를 다시 내보낸다. 기존 elecpj 수신자·검사는 같은 경로로 유지한다.
// (2026-12-06 WB04-E1780: elecpj에 이식, 2026-12-09 WB04-E1857: 웹 공용 webpj/www/core/raw-saved-state-write.js로 이동)
export {writeSavedState,pollSavedStateWrite,observeSavedStateWrite} from '../../../webpj/www/core/raw-saved-state-write.js';
