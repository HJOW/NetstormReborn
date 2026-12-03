using System.Buffers.Binary;
using Netstorm.Client;

// 전투 섬 생성의 원본 DWORD 쓰기 폭을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/NativeMetaBattleCreate.cpp와 전투 기록·객체의 초기화 폭을 대조한다.</summary>
public sealed class ClientMetaBattleOriginalFieldsTests
{
    /// <summary>실제 필드 물리와 생성 효과를 관측하는 장치다.</summary>
    private sealed class Scene
    {
        /// <summary>기존 상위 BYTE가 남아 있는 전투 기록이다.</summary>
        public readonly byte[] Record = new byte[292];
        /// <summary>이전 값이 남아 있는 객체다.</summary>
        public readonly byte[] Object = Enumerable.Repeat((byte)0xaa, 50).ToArray();
        /// <summary>원본 생성기가 요구하는 효과만 제공한다.</summary>
        public ClientMetaBattleCreateHooks Hooks() => new()
        {
            Assertion = (_, _, _) => { }, BattleType = () => 126, Create = (_, _) => 9,
            SetKind = (_, _) => { }, Raw = _ => Object, Pop = (_, _, _, _) => { }, Animate = (_, _) => { },
        };
        /// <summary>애니메이션을 건너뛰고 같은 전투 기록을 생성한다.</summary>
        public void Construct() => ClientMetaBattleCreate.Construct(Record, new(3, new byte[6], 0, 0, 1), Hooks());
    }

    /// <summary>활성 DWORD 전체를 1로 초기화한다.</summary>
    [Fact]
    public void ClearsWholeBattleActiveDword()
    {
        var scene = new Scene(); scene.Record[1] = 0xaa; scene.Record[2] = 0xbb; scene.Record[3] = 0xcc;
        scene.Construct(); Assert.Equal(1u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Record));
    }

    /// <summary>전투 객체 플래그 DWORD의 이전 상위 BYTE까지 지운다.</summary>
    [Fact]
    public void ClearsWholeBattleObjectFlagsDword()
    {
        var scene = new Scene(); scene.Construct(); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(scene.Object.AsSpan(0x1a)));
    }
}
