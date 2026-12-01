// 편집 checkpoint의 World 뒤에만 같은 실제 내부 Fort snapshot을 동기로 실행한다.
import { withCampaignInstallationSnapshot } from '../../../webpj/www/core/raw-campaign-snapshot.js';

// 공개 loaded 관문을 바꾸지 않으며 실패 시 앞선 실제 쓰기와 닫힌 범위를 보존한다.
export function snapshotSessionInstallingFort(owner, worldState, slot) {
    if (!worldState.ready || owner.loaded) throw new Error('편집 설치 snapshot의 World 뒤/전체 완료 전 계약');
    return withCampaignInstallationSnapshot(owner, () => owner.snapshotFortBody(slot));
}
