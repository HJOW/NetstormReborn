// 원본 사제 희생 요청 wrapper의 자격 전달·너겟 제거·의식 명령·음악 순서를 검사한다.
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawPriestSacrificeRequestTests, SacrificeScene 형식이 있다.
namespace Netstorm.Core.Tests;

// 사제 희생 요청 본체를 검사하는 클래스다. 2026-12-10 R6-live4c18 희생 요청 본체 이식에서 추가됐다.
// 근거: cpppj o/RawPriestSacrificeRequest.h/.cpp의 RawPriestSacrificeRequest다.
public sealed class RawPriestSacrificeRequestTests
{
    /// <summary>같은 실제 풀에 사제·다이스 슬롯을 준비한다. 원본과 같이 빈 슬롯을 0으로 둔다.</summary>
    private sealed class SacrificeScene
    {
        /// <summary>실제 풀이다. 기본 판본은 Patch1078이다.</summary>
        public readonly RawSidPool Pool = new(32768);

        /// <summary>희생할 사제 SID다.</summary>
        public readonly Sid Priest = new(7);

        /// <summary>의식을 올릴 다이스 SID다.</summary>
        public readonly Sid Dais = new(9);

        /// <summary>현재 너겟 종류다.</summary>
        public uint Nugget = 154u;

        /// <summary>현재 로컬 owner다.</summary>
        public uint LocalOwner = 2u;

        /// <summary>호출 순서 기록이다.</summary>
        public readonly List<string> Trace = new();

        /// <summary>선택된 실제 하위다.</summary>
        public PriestSacrificeRequestHooks Hooks = new();

        /// <summary>기본은 너겟 제거·의식 명령·음악 요청을 기록만 한다.</summary>
        public SacrificeScene()
        {
            Pool.RawSlot(Priest.Value).Fill(0);
            Pool.RawSlot(Priest.Value)[RawSidPool.StateOffset] &= unchecked((byte)~RawSidPool.FreeBit);
            Pool.RawSlot(Dais.Value).Fill(0);
            Pool.RawSlot(Dais.Value)[RawSidPool.StateOffset] &= unchecked((byte)~RawSidPool.FreeBit);
            Hooks.Allowed = (_, _) => true;
            Hooks.Remove = (parent, kind, first, second) => Trace.Add("remove:" + parent.Value + ":" + kind + ":" + first + ":" + second);
            Hooks.Command = (target, actor, stage) => Trace.Add("command:" + target.Value + ":" + actor.Value + ":" + stage);
            Hooks.Music = name => Trace.Add("music:" + name);
        }

        /// <summary>같은 풀·전역으로 희생 요청 본체를 만든다.</summary>
        /// <returns>조립한 희생 요청 본체다.</returns>
        public RawPriestSacrificeRequest Body() => new(Pool, () => Nugget, () => LocalOwner, Hooks);
    }

    /// <summary>자격 조회는 실제 판정 결과를 그대로 돌려준다.</summary>
    [Fact]
    public void AllowedForwardsToHook()
    {
        var scene = new SacrificeScene();
        Assert.True(scene.Body().Allowed(scene.Dais, scene.Priest));
        scene.Hooks.Allowed = (_, _) => false;
        Assert.False(scene.Body().Allowed(scene.Dais, scene.Priest));
    }

    /// <summary>로컬 사제의 희생은 너겟 제거·의식 명령·음악 순서로 끝난다.</summary>
    [Fact]
    public void BeginRemovesNuggetCommandsRitualAndPlaysMusicForLocalOwner()
    {
        var scene = new SacrificeScene();
        scene.Pool.RawSlot(scene.Priest.Value)[34] = 2;
        scene.Body().Begin(scene.Priest, scene.Dais);
        Assert.Equal(["remove:7:154:0:1", "command:9:7:1", "music:sacrifice.mus"], scene.Trace);
    }

    /// <summary>로컬이 아닌 사제의 희생은 음악 없이 너겟 제거·의식 명령만 수행한다.</summary>
    [Fact]
    public void BeginSkipsMusicForRemoteOwner()
    {
        var scene = new SacrificeScene();
        scene.Pool.RawSlot(scene.Priest.Value)[34] = 3;
        scene.Body().Begin(scene.Priest, scene.Dais);
        Assert.Equal(["remove:7:154:0:1", "command:9:7:1"], scene.Trace);
    }

    /// <summary>연결하지 않은 하위는 명시 거부로 멈춘다.</summary>
    [Fact]
    public void BeginRequiresHooks()
    {
        var scene = new SacrificeScene { Hooks = new PriestSacrificeRequestHooks() };
        Assert.Throws<InvalidOperationException>(() => scene.Body().Begin(scene.Priest, scene.Dais));
        Assert.Throws<InvalidOperationException>(() => scene.Body().Allowed(scene.Dais, scene.Priest));
    }

    /// <summary>풀과 전역 누락·타 판본 불일치는 생성 단계에서 거부한다.</summary>
    [Fact]
    public void ConstructorRejectsMissingPoolAndWrongEdition()
    {
        var scene = new SacrificeScene();
        Assert.Throws<ArgumentNullException>(() => new RawPriestSacrificeRequest(null!, () => 154u, () => 2u, new PriestSacrificeRequestHooks()));
        var old = new RawSidPool(32768, true, null, OriginalEdition.Cd1072);
        Assert.Throws<ArgumentException>(() => new RawPriestSacrificeRequest(old, () => 154u, () => 2u, new PriestSacrificeRequestHooks()));
    }
}
