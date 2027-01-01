using Netstorm.Three.Game;

// 3D 샘플의 시작점이다. 실행 옵션을 읽어 게임 창을 연다. 2027-01-02 threepj 샘플에서 추가했다.
var game = new SampleGame(SampleOptions.Parse(args));
game.Run();
// MonoGame 3.8.6.1의 Vulkan 백엔드는 장치를 해제할 때 멈춘다. 저장할 것이 없으므로 해제하지 않고 프로세스를 끝낸다.
Environment.Exit(0);
