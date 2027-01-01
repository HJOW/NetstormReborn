// CPP RawButtonControls::SetControls의 같은 메인 부모 생성/재사용과45초 벽시각 기한을 실제 앱에 연결한다.
const parents = new WeakMap(); // 앱별로 현재 State 정리가 만든 HUD 세대와 그 메뉴 활동 상태만 기억한다.

// State3의 Blank 표시에서 최초 생성만 실행한다. 같은 HUD의 재합성은 기존 기한과 포인터를 보존한다.
export function prepareNativeMainMenuActivity(app) {
    const owner = app._campaignProduction, activity = app._mainMenuActivity;
    if (app._clientLocal?.state().current[0] !== 3 || !owner?.ui || !activity || !app._gameClock) throw new Error('Native 메인 부모의 실제 State3/HUD/활동/시계 수명 누락');
    if (parents.get(app)?.owner === owner) return false;
    activity.deadline = app._gameClock.wallSeconds() + 45; activity.pointer = { x: 0, y: 0 }; activity.armed = true;
    parents.set(app, { owner, activity }); return true;
}

// 같은 실제 메뉴가 살아 있는 동안 Idle도 생성과 같은 벽시계를 쓴다. 다른 UI/웹 시작 화면은 기존 표시 시계를 유지한다.
export function nativeMainMenuActivityNow(app) {
    const parent = parents.get(app);
    return parent && parent.owner === app._campaignProduction && parent.activity === app._mainMenuActivity ? app._gameClock.wallSeconds() : app._frameSeconds;
}
