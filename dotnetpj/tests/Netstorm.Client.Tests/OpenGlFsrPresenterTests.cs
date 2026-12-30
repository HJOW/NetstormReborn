using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netstorm.Client.Display;
using Netstorm.Client.Host;

// 실제 GPU에서 FSR 1.0 두 패스의 출력 방향·색·배치와 GL 상태 복원·수명을 확인한다. 2026-12-19 2.321에서 추가했다.
namespace Netstorm.Client.Tests;

/// <summary>작은 MonoGame 창의 backbuffer를 직접 읽는 FSR 출력 검사다.</summary>
public sealed class OpenGlFsrPresenterTests
{
    /// <summary>검사에 쓰는 창 크기다. 논리 320×180 그림을 640×360으로 확대한다.</summary>
    private const int SourceWidth = 320, SourceHeight = 180, WindowWidth = 640, WindowHeight = 360;

    /// <summary>한 번의 Draw에서 검사 본문을 실행하는 최소 게임이다.</summary>
    private sealed class ProbeGame : Game
    {
        /// <summary>창과 장치 설정이다.</summary>
        private readonly GraphicsDeviceManager _graphics;
        /// <summary>Draw에서 실행할 검사다.</summary>
        private readonly Action<GraphicsDevice> _body;
        /// <summary>검사 중 난 예외다. 창을 닫은 뒤 다시 던진다.</summary>
        public Exception? Failure { get; private set; }

        /// <summary>검사 본문을 받는다.</summary>
        public ProbeGame(Action<GraphicsDevice> body)
        {
            _body = body;
            _graphics = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = WindowWidth, PreferredBackBufferHeight = WindowHeight };
        }

        /// <summary>검사 본문을 한 번 실행한다.</summary>
        protected override void Draw(GameTime gameTime)
        {
            try { _body(GraphicsDevice); }
            catch (Exception error) { Failure = error; }
        }
    }

    /// <summary>위 절반 빨강·아래 절반 파랑·왼쪽 8열 초록인 논리 그림이 같은 방향으로 확대되고, 뒤이은 SpriteBatch도 정상 동작한다.</summary>
    [Fact]
    public void UpscalesWithOrientationAndRestoresState()
    {
        if (!OperatingSystem.IsWindows()) return;
        var pixels = new byte[SourceWidth * SourceHeight * 4];
        // 행과 열을 나눠 방향을 구분할 수 있는 세 색을 채운다.
        for (int y = 0; y < SourceHeight; y++)
            // 원본 그림의 각 픽셀에 방향을 구별할 수 있는 세 색을 채운다.
            for (int x = 0; x < SourceWidth; x++)
            {
                Color color = x < 8 ? new Color(0, 255, 0) : y < SourceHeight / 2 ? new Color(255, 0, 0) : new Color(0, 0, 255);
                int at = (y * SourceWidth + x) * 4;
                pixels[at] = color.R; pixels[at + 1] = color.G; pixels[at + 2] = color.B; pixels[at + 3] = 255;
            }
        bool ran = false;
        using var game = new ProbeGame(device =>
        {
            ran = true;
            using OpenGlFsrPresenter presenter = OpenGlFsrPresenter.TryCreate(out string reason) ?? throw new InvalidOperationException(reason);
            var whole = new ScreenRect(0, 0, WindowWidth, WindowHeight);
            var read = new Color[WindowWidth * WindowHeight];
            // 읽어 온 창 화면에서 좌표의 색을 돌려준다.
            Color At(int x, int y) => read[y * WindowWidth + x];
            // 두 번 그려 텍스처 재사용 경로도 지난다.
            for (int pass = 0; pass < 2; pass++)
            {
                device.Clear(Color.Black);
                presenter.Present(pixels, SourceWidth, SourceHeight, whole, WindowHeight);
                device.GetBackBufferData(read);
                Assert.Equal(new Color(0, 255, 0), At(4, 60));
                Assert.Equal(new Color(255, 0, 0), At(320, 40));
                Assert.Equal(new Color(0, 0, 255), At(320, 320));
                Assert.Equal(new Color(255, 0, 0), At(WindowWidth - 1, 0));
                Assert.Equal(new Color(0, 0, 255), At(WindowWidth - 1, WindowHeight - 1));
            }
            // 레터박스 안쪽 사각형에만 그리고 바깥은 지운 색을 남긴다.
            device.Clear(Color.Black);
            presenter.Present(pixels, SourceWidth, SourceHeight, new ScreenRect(160, 90, 480, 270), WindowHeight);
            device.GetBackBufferData(read);
            Assert.Equal(Color.Black, At(100, 180));
            Assert.Equal(new Color(255, 0, 0), At(320, 100));
            Assert.Equal(new Color(0, 0, 255), At(320, 260));
            Assert.Equal(Color.Black, At(320, 300));
            // FSR 없이 최근접 2배 확대는 방향과 색을 그대로 옮긴다.
            device.Clear(Color.Black);
            presenter.Present(pixels, SourceWidth, SourceHeight, whole, WindowHeight, antiAlias: false, upscale: false);
            device.GetBackBufferData(read);
            Assert.Equal(new Color(0, 255, 0), At(15, 100)); Assert.Equal(new Color(255, 0, 0), At(16, 179));
            Assert.Equal(new Color(0, 0, 255), At(16, 180));
            // 안티앨리어싱은 평평한 면을 바꾸지 않고 색 경계에만 중간 색을 만든다.
            device.Clear(Color.Black);
            presenter.Present(pixels, SourceWidth, SourceHeight, whole, WindowHeight, antiAlias: true, upscale: false);
            device.GetBackBufferData(read);
            Assert.Equal(new Color(255, 0, 0), At(320, 40)); Assert.Equal(new Color(0, 0, 255), At(320, 320));
            Color edge = At(320, 179);
            Assert.True(edge.R is > 0 and < 255 && edge.B is > 0 and < 255, "경계에 중간 색이 없다: " + edge);
            // GL 상태를 되돌렸으면 MonoGame의 일반 그리기가 그대로 동작한다.
            using var texture = new Texture2D(device, 1, 1);
            texture.SetData([Color.White]);
            using var batch = new SpriteBatch(device);
            device.Clear(Color.Black);
            batch.Begin(samplerState: SamplerState.PointClamp);
            batch.Draw(texture, new Rectangle(10, 20, 30, 40), Color.White);
            batch.End();
            device.GetBackBufferData(read);
            Assert.Equal(Color.White, At(10, 20)); Assert.Equal(Color.White, At(39, 59));
            Assert.Equal(Color.Black, At(40, 60)); Assert.Equal(Color.Black, At(9, 19));
        });
        // OpenGL 3 기능이 없는 컴퓨터에서는 장치를 만들 수 없어 건너뛴다. 다른 이유의 장치 생성 실패는 그대로 실패로 둔다.
        // GPU가 없는 GitHub Windows 러너에서 실패해 2026-12-27 CM-CI-2에서 추가했다.
        try { game.RunOneFrame(); }
        catch (NoSuitableGraphicsDeviceException error) when (error.InnerException is PlatformNotSupportedException inner && inner.Message.Contains("framebuffer_object", StringComparison.Ordinal))
        {
            Assert.Skip("OpenGL framebuffer_object를 지원하는 그래픽 장치가 없습니다: " + inner.Message);
        }
        Assert.True(ran, "검사 본문이 실행되지 않았다");
        if (game.Failure is not null) throw new Xunit.Sdk.XunitException(game.Failure.ToString());
    }
}
