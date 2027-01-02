// 3D 장면의 GLSL 셰이더다. 실행할 때 SPIR-V로 컴파일한다. 2027-01-02 TP-1에서 추가했다.
namespace Netstorm.Client.Host;

public sealed unsafe partial class VulkanScreenPresenter
{
    /// <summary>모든 장면 셰이더가 함께 쓰는 선언이다. 배치는 SceneUniform·SceneDraw와 같다.</summary>
    private const string SceneCommon = """
        #version 450
        const int FLAG_UNLIT = 1, FLAG_SKINNED = 2, FLAG_GHOST = 4, FLAG_REVEAL = 8, FLAG_SCROLL = 32;
        layout(set = 0, binding = 0, std140) uniform Scene {
            mat4 viewProjection; mat4 previousViewProjection; mat4 shadow;
            vec4 camera;      // xyz 위치, w 시각
            vec4 sun;         // xyz 빛이 나아가는 방향, w 번쩍임
            vec4 fogColor;    // rgb 색, w 시작 거리
            vec4 parameters;  // x 안개 끝, y 그림자 지도 한 점, z 투명 번호, w 화면 덮개의 투명 번호
        } scene;
        struct Draw { mat4 world; mat4 previousWorld; vec4 tint; vec4 effect; vec4 owner; int bones; int flags; int mesh; int padding; };
        layout(set = 0, binding = 1, std430) readonly buffer Draws { Draw draws[]; };
        layout(set = 0, binding = 2, std430) readonly buffer Bones { mat4 bones[]; };
        """;

    /// <summary>정점 입력과, 뼈대·배치를 적용하는 공통 계산이다.</summary>
    private const string SceneVertexInput = """
        layout(location = 0) in vec3 inPosition;
        layout(location = 1) in vec4 inNormal;
        layout(location = 2) in vec2 inTexture;
        layout(location = 3) in vec4 inColor;
        layout(location = 4) in uvec4 inJoints;
        layout(location = 5) in vec4 inWeights;
        // 뼈대 네 개의 영향을 섞은 행렬이다. 뼈대가 없으면 그대로다
        mat4 skin(Draw d) {
            if ((d.flags & FLAG_SKINNED) == 0) return mat4(1);
            return bones[d.bones + inJoints.x] * inWeights.x + bones[d.bones + inJoints.y] * inWeights.y
                 + bones[d.bones + inJoints.z] * inWeights.z + bones[d.bones + inJoints.w] * inWeights.w;
        }
        """;

    /// <summary>물체의 정점 셰이더다.</summary>
    private const string MeshVertexShader = SceneCommon + SceneVertexInput + """
        layout(location = 0) out vec3 outWorld;
        layout(location = 1) out vec3 outNormal;
        layout(location = 2) out vec2 outTexture;
        layout(location = 3) out vec4 outColor;
        layout(location = 4) flat out int outDraw;
        layout(location = 5) out vec4 outClip;
        layout(location = 6) out vec4 outPreviousClip;
        void main() {
            Draw d = draws[gl_InstanceIndex];
            vec4 local = skin(d) * vec4(inPosition, 1);
            vec4 world = d.world * local;
            outWorld = world.xyz;
            outNormal = mat3(d.world) * (mat3(skin(d)) * inNormal.xyz);
            outTexture = inTexture + ((d.flags & FLAG_SCROLL) != 0 ? d.effect.zw * scene.camera.w : vec2(0));
            outColor = inColor;
            outDraw = gl_InstanceIndex;
            outClip = scene.viewProjection * world;
            outPreviousClip = scene.previousViewProjection * (d.previousWorld * local);
            gl_Position = outClip;
        }
        """;

    /// <summary>물체의 픽셀 셰이더다. 해, 하늘빛, 그림자, 소유자 색 테두리, 안개를 계산한다.</summary>
    private const string MeshPixelShader = SceneCommon + """
        layout(set = 0, binding = 3) uniform sampler2DShadow shadowMap;
        layout(set = 1, binding = 0) uniform sampler2D image;
        layout(location = 0) in vec3 inWorld;
        layout(location = 1) in vec3 inNormal;
        layout(location = 2) in vec2 inTexture;
        layout(location = 3) in vec4 inColor;
        layout(location = 4) flat in int inDraw;
        layout(location = 5) in vec4 inClip;
        layout(location = 6) in vec4 inPreviousClip;
        layout(location = 0) out vec4 outColor;
        layout(location = 1) out vec2 outMotion;
        // 이웃 아홉 점을 평균해 그림자 가장자리를 부드럽게 한다
        float shadowAt(vec3 world, vec3 normal) {
            vec4 place = scene.shadow * vec4(world + normal * 0.06, 1);
            vec2 at = place.xy * 0.5 + 0.5;
            if (any(lessThan(at, vec2(0))) || any(greaterThan(at, vec2(1)))) return 1;
            float sum = 0;
            for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) sum += texture(shadowMap, vec3(at + vec2(x, y) * scene.parameters.y, place.z - 0.0008));
            return sum / 9;
        }
        void main() {
            Draw d = draws[inDraw];
            if ((d.flags & FLAG_GHOST) != 0 && ((int(gl_FragCoord.x) + int(gl_FragCoord.y)) & 1) == 0) discard;
            if ((d.flags & FLAG_REVEAL) != 0 && inWorld.y > d.effect.x) discard;
            vec3 color = texture(image, inTexture).rgb * inColor.rgb * d.tint.rgb;
            vec3 look = normalize(scene.camera.xyz - inWorld);
            if ((d.flags & FLAG_UNLIT) == 0) {
                vec3 normal = normalize(inNormal);
                if (!gl_FrontFacing) normal = -normal;
                float facing = dot(normal, -scene.sun.xyz);
                float light = max(facing, 0) * (facing > 0 ? shadowAt(inWorld, normal) : 0);
                vec3 sky = mix(vec3(0.34, 0.31, 0.36), vec3(0.56, 0.57, 0.68), normal.y * 0.5 + 0.5);
                vec3 half_ = normalize(look - scene.sun.xyz);
                float shine = pow(max(dot(normal, half_), 0), 40) * light * 0.10;
                float edge = pow(1 - max(dot(normal, look), 0), 3);
                color = color * (sky + vec3(0.86, 0.80, 0.69) * light) + shine + d.owner.rgb * edge * d.tint.a;
            }
            if ((d.flags & FLAG_REVEAL) != 0) color += vec3(1.0, 0.85, 0.45) * smoothstep(0.35, 0.0, d.effect.x - inWorld.y);
            color += d.effect.y + scene.sun.w * 0.5;
            float distance_ = length(scene.camera.xyz - inWorld);
            color = mix(color, scene.fogColor.rgb, clamp((distance_ - scene.fogColor.w) / (scene.parameters.x - scene.fogColor.w), 0, 1));
            outColor = vec4(color, 1);
            outMotion = inClip.xy / inClip.w - inPreviousClip.xy / inPreviousClip.w;
        }
        """;

    /// <summary>그림자 지도를 그리는 정점 셰이더다.</summary>
    private const string ShadowVertexShader = SceneCommon + SceneVertexInput + """
        layout(location = 0) out float outHeight;
        layout(location = 1) flat out int outDraw;
        void main() {
            Draw d = draws[gl_InstanceIndex];
            vec4 world = d.world * (skin(d) * vec4(inPosition, 1));
            outHeight = world.y;
            outDraw = gl_InstanceIndex;
            gl_Position = scene.shadow * world;
        }
        """;

    /// <summary>건설 중인 건물의 아직 없는 윗부분이 그림자를 만들지 않게 한다.</summary>
    private const string ShadowPixelShader = SceneCommon + """
        layout(location = 0) in float inHeight;
        layout(location = 1) flat in int inDraw;
        void main() {
            Draw d = draws[inDraw];
            if ((d.flags & FLAG_REVEAL) != 0 && inHeight > d.effect.x) discard;
            if ((d.flags & FLAG_GHOST) != 0) discard;
        }
        """;

    /// <summary>원본 그림 조각의 정점 셰이더다.</summary>
    private const string BillboardVertexShader = SceneCommon + """
        layout(location = 0) in vec3 inPosition;
        layout(location = 1) in vec2 inTexture;
        layout(location = 2) in uint inColor;
        layout(location = 0) out vec2 outTexture;
        layout(location = 1) flat out uint outColor;
        void main() {
            outTexture = inTexture;
            outColor = inColor;
            gl_Position = scene.viewProjection * vec4(inPosition, 1);
        }
        """;

    /// <summary>팔레트 번호를 색으로 바꾸는 픽셀 셰이더다.</summary>
    private const string BillboardPixelShader = SceneCommon + """
        layout(set = 0, binding = 4, std140) uniform Palette { vec4 palette[256]; };
        layout(set = 0, binding = 5) uniform usampler2D atlas;
        layout(location = 0) in vec2 inTexture;
        layout(location = 1) flat in uint inColor;
        layout(location = 0) out vec4 outColor;
        layout(location = 1) out vec2 outMotion;
        void main() {
            uint index = inColor != 0u ? inColor - 1u : texelFetch(atlas, ivec2(inTexture), 0).r;
            if (inColor == 0u && index == uint(scene.parameters.z)) discard;
            outColor = vec4(palette[index].rgb, 1);
            outMotion = vec2(0);
        }
        """;

    /// <summary>3D 장면 위에 8비트 화면을 덮는 마지막 셰이더다. 확대할 때는 색으로 바꾼 뒤 이웃 네 점을 섞는다.</summary>
    private const string OverlayPixelShader = SceneCommon + """
        layout(set = 0, binding = 4, std140) uniform Palette { vec4 palette[256]; };
        layout(set = 0, binding = 6) uniform usampler2D overlay;
        layout(set = 1, binding = 0) uniform sampler2D image;
        layout(push_constant) uniform Push { vec4 area; vec2 size; } push; // area는 화면에서 그릴 자리, size는 8비트 화면 크기
        layout(location = 0) out vec4 outColor;
        // 점 하나의 색이다. 투명 번호면 알파가 0이다
        vec4 texel(ivec2 at) {
            uint index = texelFetch(overlay, clamp(at, ivec2(0), ivec2(push.size) - 1), 0).r;
            return index == uint(scene.parameters.w) ? vec4(0) : vec4(palette[index].rgb, 1);
        }
        void main() {
            vec2 place = (gl_FragCoord.xy - push.area.xy) / push.area.zw;
            if (any(lessThan(place, vec2(0))) || any(greaterThanEqual(place, vec2(1)))) { outColor = vec4(0, 0, 0, 1); return; }
            vec3 color = texture(image, place).rgb;
            vec2 scale = push.area.zw / push.size, at = place * push.size - 0.5, base = floor(at);
            vec2 part = clamp((at - base - 0.5) * scale + 0.5, 0, 1);
            vec4 top = mix(texel(ivec2(base)), texel(ivec2(base) + ivec2(1, 0)), part.x);
            vec4 bottom = mix(texel(ivec2(base) + ivec2(0, 1)), texel(ivec2(base) + ivec2(1, 1)), part.x);
            vec4 front = mix(top, bottom, part.y);
            outColor = vec4(color * (1 - front.a) + front.rgb, 1);
        }
        """;
}
