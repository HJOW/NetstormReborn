using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Netstorm.Client.Display;

// DesktopGL과 같은 현재 문맥에서 AMD 공식 EASU·RCAS를 실행하는 출력 경계다.
namespace Netstorm.Client.Host;

/// <summary>FSR 1.0의 두 GPU 패스를 실행한다. 생성·표시·반납은 현재 SDL GL 문맥의 게임 스레드에서만 호출한다.</summary>
/// <remarks>2026-12-19 2.321에서 DN-RES-2용으로 추가했다. 1.216에서 보관한 후보를 현재 출력 경로에 맞췄다.</remarks>
public sealed unsafe class OpenGlFsrPresenter : IDisposable
{
    /// <summary>추가 참조를 소유하는 현재 SDL 라이브러리다.</summary>
    private nint _sdl;
    /// <summary>현재 문맥에서 찾은 GL 함수 주소를 보관한다.</summary>
    private readonly Dictionary<string,nint> _functions = new();
    /// <summary>SDL의 현재 GL 함수 조회 주소다.</summary>
    private readonly nint _getProc;
    /// <summary>EASU·RCAS 프로그램과 전용 VAO·입력/중간 텍스처·중간 FBO다.</summary>
    private uint _easu, _rcas, _vao, _input, _scaled, _framebuffer;
    /// <summary>안티앨리어싱·최근접 확대 프로그램과 안티앨리어싱 결과 텍스처다. 2026-12-19 2.322에서 8차 AA용으로 추가했다.</summary>
    private uint _antiAlias, _blit, _smoothed;
    /// <summary>안티앨리어싱 결과 텍스처의 현재 크기다.</summary>
    private (int Width,int Height) _smoothedSize;
    /// <summary>텍스처를 다시 할당할 때 비교하는 현재 입력/출력 크기다.</summary>
    private (int Width,int Height) _inputSize, _outputSize;
    /// <summary>현재 GPU의 텍스처 한 변 상한이다.</summary>
    public int MaximumSize { get; }

    /// <summary>호출 직전 GL 상태를 저장하고 Dispose에서 같은 상태로 돌려 MonoGame의 상태 캐시와 실제 장치를 일치시킨다.</summary>
    private sealed class SavedState : IDisposable
    {
        /// <summary>되돌릴 현재 출력기다.</summary>
        private readonly OpenGlFsrPresenter _owner;
        /// <summary>공용 정수 상태와 viewport를 보관한다.</summary>
        private readonly int _program, _vao, _drawFbo, _readFbo, _active, _texture, _unpack, _unpackBuffer, _rowLength, _skipRows, _skipPixels;
        /// <summary>출력 영역의 원점과 크기다.</summary>
        private readonly int[] _viewport = new int[4];
        /// <summary>후처리가 끄는 각 GL 기능의 원래 상태다.</summary>
        private readonly bool[] _enabled;
        /// <summary>상태를 읽기 전에 활성 텍스처 번호를 보존하고0번 텍스처의 바인딩을 읽는다.</summary>
        public SavedState(OpenGlFsrPresenter owner)
        {
            _owner=owner; _program=owner.Get(0x8b8d); _vao=owner.Get(0x85b5); _drawFbo=owner.Get(0x8ca6); _readFbo=owner.Get(0x8caa);
            _active=owner.Get(0x84e0); owner.ActiveTexture(0x84c0); _texture=owner.Get(0x8069);
            _unpack=owner.Get(0x0cf5); _unpackBuffer=owner.Get(0x88ef); _rowLength=owner.Get(0x0cf2); _skipRows=owner.Get(0x0cf3); _skipPixels=owner.Get(0x0cf4);
            fixed(int* pointer=_viewport) ((delegate* unmanaged<uint,int*,void>)owner.P("glGetIntegerv"))(0x0ba2,pointer);
            _enabled=Capabilities.Select(owner.Enabled).ToArray();
        }
        /// <summary>수정한 GL 상태를 원래 값으로 복구한다.</summary>
        public void Dispose()
        {
            var o=_owner; o.UseProgram((uint)_program); o.BindVao((uint)_vao); o.BindFramebuffer(0x8ca9,(uint)_drawFbo); o.BindFramebuffer(0x8ca8,(uint)_readFbo);
            o.BindTexture((uint)_texture); o.ActiveTexture((uint)_active); o.PixelStore(0x0cf5,_unpack); o.PixelStore(0x0cf2,_rowLength); o.PixelStore(0x0cf3,_skipRows); o.PixelStore(0x0cf4,_skipPixels);
            ((delegate* unmanaged<uint,uint,void>)o.P("glBindBuffer"))(0x88ec,(uint)_unpackBuffer);
            o.Viewport(_viewport[0],_viewport[1],_viewport[2],_viewport[3]);
            for(int index=0;index<Capabilities.Length;index++) o.Enable(Capabilities[index],_enabled[index]); // 각 기능을 호출 직전 상태로 복구한다.
        }
    }
    /// <summary>덮어쓰기 후처리를 방해할 수 있는 blend·depth·cull·scissor·stencil·sRGB 기능이다.</summary>
    private static readonly uint[] Capabilities=[0x0be2,0x0b71,0x0b44,0x0c11,0x0b90,0x8db9];
    /// <summary>버텍스 버퍼 없이 viewport 전체를 덮는 삼각형을 만든다.</summary>
    private const string VertexSource="""
        #version 420 core
        // 정점 번호로 전체 화면 삼각형을 생성한다.
        void main() { vec2 p=vec2((gl_VertexID<<1)&2,gl_VertexID&2); gl_Position=vec4(p*2.0-1.0,0.0,1.0); }
        """;

    /// <summary>같은 문맥에서 공식 셰이더와 실제 자원을 준비한다. 성공한 뒤에만 메뉴에서 FSR 사용 가능으로 공개한다.</summary>
    public static OpenGlFsrPresenter? TryCreate(out string reason)
    {
        try { var presenter=new OpenGlFsrPresenter(); reason=""; return presenter; }
        catch(Exception error) when(error is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException or NotSupportedException)
        { reason=error.Message; return null; }
    }

    /// <summary>현재 SDL GL 문맥의 함수와 셰이더를 준비한다. 실패 시 이미 만든 자원을 모두 반납한다.</summary>
    private OpenGlFsrPresenter()
    {
        if(!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("현재 FSR 출력은 Windows DesktopGL에서 지원합니다");
        string architecture=RuntimeInformation.ProcessArchitecture==Architecture.Arm64?"win-arm64":"win-x64"; // 배포된 현재 프로세스와 같은 SDL만 읽는다.
        string bundled=Path.Combine(AppContext.BaseDirectory,"runtimes",architecture,"native","SDL2.dll");
        _sdl=File.Exists(bundled)?NativeLibrary.Load(bundled):NativeLibrary.Load("SDL2.dll",typeof(Microsoft.Xna.Framework.Game).Assembly,null);
        try
        {
            _getProc=NativeLibrary.GetExport(_sdl,"SDL_GL_GetProcAddress");
            using var saved=new SavedState(this);
            MaximumSize=Get(0x0d33);
            if(MaximumSize<3840) throw new NotSupportedException("FSR 최대 출력에 필요한 GPU 텍스처 크기를 지원하지 않습니다");
            _easu=Program(ShaderSource(false)); _rcas=Program(ShaderSource(true));
            _antiAlias=Program(AntiAliasSource); _blit=Program(BlitSource); _smoothed=Generate("glGenTextures");
            _vao=Generate("glGenVertexArrays"); _input=Generate("glGenTextures"); _scaled=Generate("glGenTextures"); _framebuffer=Generate("glGenFramebuffers");
        }
        catch { Dispose(); throw; }
    }

    /// <summary>AMD 공식 헤더를 같은 DLL 자원에서 읽고 현재 패스의 작은 GLSL 입구를 연결한다. 원문 라이선스와 알고리즘은 수정하지 않는다.</summary>
    private static string ShaderSource(bool rcas)
    {
        string Header(string name) // 셰이더 헤더의 자원 이름은 csproj의 고정 이름과 일치한다.
        {
            using var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Fsr1."+name) ?? throw new InvalidOperationException("FSR 공식 셰이더 자원이 없습니다: "+name);
            using var reader=new StreamReader(stream,Encoding.UTF8); return reader.ReadToEnd();
        }
        string definitions="""
            #version 420 core
            #define A_GPU 1
            #define A_GLSL 1
            """;
        string declarations="""
            uniform sampler2D image;
            uniform ivec2 sourceSize;
            uniform ivec2 outputSize;
            uniform ivec2 origin;
            layout(location=0) out vec4 result;
            """;
        string callbacks=rcas ? """
            #define FSR_RCAS_F 1
            // 끝 픽셀의 이웃 읽기도 입력 텍스처 범위에 제한한다.
            AF4 FsrRcasLoadF(ASU2 p) { return texelFetch(image,clamp(p,ivec2(0),outputSize-1),0); }
            void FsrRcasInputF(inout AF1 r,inout AF1 g,inout AF1 b) {}
            """ : """
            #define FSR_EASU_F 1
            // AMD EASU의 표본 순서를 GL textureGather로 제공한다.
            AF4 FsrEasuRF(AF2 p) { return textureGather(image,p,0); }
            AF4 FsrEasuGF(AF2 p) { return textureGather(image,p,1); }
            AF4 FsrEasuBF(AF2 p) { return textureGather(image,p,2); }
            """;
        string main=rcas ? """
            // GL 출력 원점을 빼고 상하를 뒤집어 원래 DIB의 위쪽 행을 화면 위에 놓는다.
            void main() { ivec2 p=ivec2(gl_FragCoord.xy)-origin; p.y=outputSize.y-1-p.y; uvec4 c; FsrRcasCon(c,0.2); vec3 color; FsrRcasF(color.r,color.g,color.b,uvec2(p),c); result=vec4(color,1); }
            """ : """
            // 논리 크기와 실제 출력 크기로 EASU 상수를 만들고 공식 필터를 실행한다.
            void main() { uvec4 c0,c1,c2,c3; FsrEasuCon(c0,c1,c2,c3,float(sourceSize.x),float(sourceSize.y),float(sourceSize.x),float(sourceSize.y),float(outputSize.x),float(outputSize.y)); vec3 color; FsrEasuF(color,uvec2(gl_FragCoord.xy),c0,c1,c2,c3); result=vec4(color,1); }
            """;
        return definitions+"\n"+Header("ffx_a.h")+"\n"+declarations+"\n"+callbacks+"\n"+Header("ffx_fsr1.h")+"\n"+main;
    }

    /// <summary>휘도 대비가 큰 가장자리의 수직 방향으로 이웃과 섞는 안티앨리어싱이다. cpppj GpuPresenter.cpp의 PSAntiAlias를 옮겼다.</summary>
    /// <remarks>2026-12-19 2.322에서 추가했다. 논리 크기 그대로 그리며 행 방향을 바꾸지 않는다.</remarks>
    private const string AntiAliasSource="""
        #version 420 core
        uniform sampler2D image;
        uniform ivec2 sourceSize;
        layout(location=0) out vec4 result;
        float Luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
        vec3 Tap(vec2 uv, vec2 offset) { return textureLod(image, uv + offset / vec2(sourceSize), 0.0).rgb; }
        void main() {
            vec2 uv = gl_FragCoord.xy / vec2(sourceSize);
            vec3 m = Tap(uv, vec2(0, 0));
            vec3 n = Tap(uv, vec2(0, -1)), s = Tap(uv, vec2(0, 1)), e = Tap(uv, vec2(1, 0)), w = Tap(uv, vec2(-1, 0));
            float lM = Luma(m), lN = Luma(n), lS = Luma(s), lE = Luma(e), lW = Luma(w);
            float lMax = max(lM, max(max(lN, lS), max(lW, lE))), lMin = min(lM, min(min(lN, lS), min(lW, lE)));
            float range = lMax - lMin;
            if (range < max(0.0312, lMax * 0.125)) { result = vec4(m, 1); return; }
            float lNW = Luma(Tap(uv, vec2(-1, -1))), lNE = Luma(Tap(uv, vec2(1, -1))), lSW = Luma(Tap(uv, vec2(-1, 1))), lSE = Luma(Tap(uv, vec2(1, 1)));
            float lAvg = (2.0 * (lN + lS + lW + lE) + lNW + lNE + lSW + lSE) / 12.0;
            float blend = clamp(abs(lAvg - lM) / range, 0.0, 1.0);
            blend = smoothstep(0.0, 1.0, blend);
            blend = blend * blend * 0.75;
            float edgeH = abs((lNW + lSW) - 2.0 * lW) + 2.0 * abs((lN + lS) - 2.0 * lM) + abs((lNE + lSE) - 2.0 * lE);
            float edgeV = abs((lNW + lNE) - 2.0 * lN) + 2.0 * abs((lW + lE) - 2.0 * lM) + abs((lSW + lSE) - 2.0 * lS);
            bool horizontal = edgeH >= edgeV;
            float g1 = abs((horizontal ? lN : lW) - lM), g2 = abs((horizontal ? lS : lE) - lM);
            vec2 direction = horizontal ? vec2(0, 1) : vec2(1, 0);
            if (g1 < g2) direction = -direction;
            vec3 neighbor = Tap(uv, direction * 0.5);
            vec3 average = (m + n + s + e + w) * 0.2;
            result = vec4(mix(m, mix(neighbor, average, 0.35), clamp(blend * 1.5 + 0.15, 0.0, 1.0)), 1.0);
        }
        """;
    /// <summary>FSR을 쓰지 않을 때 논리 그림을 최근접 확대해 화면에 내보낸다. 위쪽 행이 화면 위가 되도록 뒤집는다.</summary>
    /// <remarks>2026-12-19 2.322에서 추가했다.</remarks>
    private const string BlitSource="""
        #version 420 core
        uniform sampler2D image;
        uniform ivec2 sourceSize;
        uniform ivec2 outputSize;
        uniform ivec2 origin;
        layout(location=0) out vec4 result;
        void main() {
            ivec2 p = ivec2(gl_FragCoord.xy) - origin;
            p.y = outputSize.y - 1 - p.y;
            ivec2 at = ivec2((vec2(p) + 0.5) * vec2(sourceSize) / vec2(outputSize));
            result = vec4(texelFetch(image, clamp(at, ivec2(0), sourceSize - 1), 0).rgb, 1);
        }
        """;

    /// <summary>논리 크기의 RGBA 그림을 EASU 중간 표면과 RCAS 최종 출력에 그린다. output은 창 클라이언트의 위쪽 기준 좌표다.</summary>
    /// <param name="pixels">위쪽 행부터 채운 RGBA 바이트다. 길이는 sourceWidth×sourceHeight×4다.</param>
    /// <param name="antiAlias">논리 크기에서 안티앨리어싱을 먼저 적용한다.</param>
    /// <param name="upscale">FSR 1.0으로 확대한다. 거짓이면 최근접 확대다.</param>
    public void Present(byte[] pixels,int sourceWidth,int sourceHeight,ScreenRect output,int clientHeight,bool antiAlias=false,bool upscale=true)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        if(pixels.Length!=sourceWidth*sourceHeight*4) throw new ArgumentException("FSR 입력 그림 크기 불일치",nameof(pixels));
        if(_sdl==0) throw new ObjectDisposedException(nameof(OpenGlFsrPresenter));
        int width=output.Right-output.Left,height=output.Bottom-output.Top;
        if(width<=0 || height<=0 || width>MaximumSize || height>MaximumSize) throw new ArgumentOutOfRangeException(nameof(output));
        using var saved=new SavedState(this);
        foreach(uint capability in Capabilities) Enable(capability,false); // 불투명한 전체 화면 후처리에 필요 없는 기존 UI 상태를 잠시 끈다.
        ((delegate* unmanaged<uint,uint,void>)P("glBindBuffer"))(0x88ec,0);
        PixelStore(0x0cf5,1); PixelStore(0x0cf2,0); PixelStore(0x0cf3,0); PixelStore(0x0cf4,0);
        BindVao(_vao);
        BindTexture(_input);
        if(_inputSize!=(sourceWidth,sourceHeight)) { AllocateTexture(sourceWidth,sourceHeight); _inputSize=(sourceWidth,sourceHeight); }
        fixed(byte* data=pixels) ((delegate* unmanaged<uint,int,int,int,int,int,uint,uint,void*,void>)P("glTexSubImage2D"))(0x0de1,0,0,0,sourceWidth,sourceHeight,0x1908,0x1401,data);
        BindFramebuffer(0x8d40,_framebuffer);
        uint current=_input;
        if(antiAlias)
        {
            BindTexture(_smoothed);
            if(_smoothedSize!=(sourceWidth,sourceHeight)) { AllocateTexture(sourceWidth,sourceHeight); _smoothedSize=(sourceWidth,sourceHeight); }
            Attach(_smoothed);
            BindTexture(_input); Viewport(0,0,sourceWidth,sourceHeight); UseProgram(_antiAlias); Uniform(_antiAlias,"sourceSize",sourceWidth,sourceHeight); DrawTriangle();
            current=_smoothed;
        }
        int bottom=clientHeight-output.Bottom;
        if(!upscale)
        {
            BindFramebuffer(0x8d40,0); BindTexture(current); Viewport(output.Left,bottom,width,height); UseProgram(_blit);
            Uniform(_blit,"sourceSize",sourceWidth,sourceHeight); Uniform(_blit,"outputSize",width,height); Uniform(_blit,"origin",output.Left,bottom); DrawTriangle();
            return;
        }
        BindTexture(_scaled);
        if(_outputSize!=(width,height)) { AllocateTexture(width,height); _outputSize=(width,height); }
        Attach(_scaled);
        BindTexture(current); Viewport(0,0,width,height); UseProgram(_easu); Uniform(_easu,"sourceSize",sourceWidth,sourceHeight); Uniform(_easu,"outputSize",width,height); DrawTriangle();
        BindFramebuffer(0x8d40,0); BindTexture(_scaled); Viewport(output.Left,bottom,width,height); UseProgram(_rcas);
        Uniform(_rcas,"outputSize",width,height); Uniform(_rcas,"origin",output.Left,bottom); DrawTriangle();
    }

    /// <summary>현재 작업 프레임버퍼의 색 출력을 지정 텍스처로 바꾸고 준비 상태를 확인한다.</summary>
    private void Attach(uint texture)
    {
        ((delegate* unmanaged<uint,uint,uint,uint,int,void>)P("glFramebufferTexture2D"))(0x8d40,0x8ce0,0x0de1,texture,0);
        if(((delegate* unmanaged<uint,uint>)P("glCheckFramebufferStatus"))(0x8d40)!=0x8cd5) throw new InvalidOperationException("FSR 중간 출력 표면이 준비되지 않았습니다");
    }

    /// <summary>현재 GL 함수의 주소를 캐시한다. 문맥이 지원하지 않는 함수는 준비 실패로 처리한다.</summary>
    private nint P(string name)
    {
        if(_functions.TryGetValue(name,out nint address)) return address;
        nint text=Marshal.StringToCoTaskMemUTF8(name);
        try { address=((delegate* unmanaged[Cdecl]<nint,nint>)_getProc)(text); }
        finally { Marshal.FreeCoTaskMem(text); }
        if(address==0) throw new NotSupportedException("현재 GPU 문맥에 필요한 GL 함수가 없습니다: "+name);
        return _functions[name]=address;
    }
    /// <summary>GL의 정수 상태 한 개를 읽는다.</summary>
    private int Get(uint name) { int value; ((delegate* unmanaged<uint,int*,void>)P("glGetIntegerv"))(name,&value); return value; }
    /// <summary>기능의 실제 켜짐 상태를 읽는다.</summary>
    private bool Enabled(uint name)=>((delegate* unmanaged<uint,byte>)P("glIsEnabled"))(name)!=0;
    /// <summary>기능을 지정 상태로 맞춘다.</summary>
    private void Enable(uint name,bool enabled)=>((delegate* unmanaged<uint,void>)P(enabled?"glEnable":"glDisable"))(name);
    /// <summary>현재 활성 텍스처 단위를 고른다.</summary>
    private void ActiveTexture(uint unit)=>((delegate* unmanaged<uint,void>)P("glActiveTexture"))(unit);
    /// <summary>0번 단위의2D 텍스처를 바꾼다.</summary>
    private void BindTexture(uint value)=>((delegate* unmanaged<uint,uint,void>)P("glBindTexture"))(0x0de1,value);
    /// <summary>현재 프레임버퍼를 지정한다.</summary>
    private void BindFramebuffer(uint target,uint value)=>((delegate* unmanaged<uint,uint,void>)P("glBindFramebuffer"))(target,value);
    /// <summary>현재 셰이더 프로그램을 지정한다.</summary>
    private void UseProgram(uint value)=>((delegate* unmanaged<uint,void>)P("glUseProgram"))(value);
    /// <summary>현재 정점 배열을 지정한다.</summary>
    private void BindVao(uint value)=>((delegate* unmanaged<uint,void>)P("glBindVertexArray"))(value);
    /// <summary>현재 viewport를 지정한다.</summary>
    private void Viewport(int x,int y,int width,int height)=>((delegate* unmanaged<int,int,int,int,void>)P("glViewport"))(x,y,width,height);
    /// <summary>현재 픽셀 업로드 방식의 정수 값을 설정한다.</summary>
    private void PixelStore(uint key,int value)=>((delegate* unmanaged<uint,int,void>)P("glPixelStorei"))(key,value);
    /// <summary>전체 화면 삼각형을 한 개 그린다.</summary>
    private void DrawTriangle()=>((delegate* unmanaged<uint,int,int,void>)P("glDrawArrays"))(4,0,3);
    /// <summary>지정 종류의 GPU 객체를 한 개 만든다.</summary>
    private uint Generate(string function) { uint value; ((delegate* unmanaged<int,uint*,void>)P(function))(1,&value); return value; }
    /// <summary>현재 텍스처를 선형/가장자리 제한의RGBA8 표면으로 할당한다.</summary>
    private void AllocateTexture(int width,int height)
    {
        ((delegate* unmanaged<uint,int,int,int,int,int,uint,uint,void*,void>)P("glTexImage2D"))(0x0de1,0,0x8058,width,height,0,0x1908,0x1401,null);
        foreach(var pair in new (uint,int)[]{(0x2801,0x2601),(0x2800,0x2601),(0x2802,0x812f),(0x2803,0x812f)}) // 필터와 두 축의 clamp를 설정한다.
            ((delegate* unmanaged<uint,uint,int,void>)P("glTexParameteri"))(0x0de1,pair.Item1,pair.Item2);
    }
    /// <summary>이름으로 찾은 ivec2 uniform을 설정한다. sampler는 초기값0을 사용한다.</summary>
    private void Uniform(uint program,string name,int x,int y)
    {
        nint text=Marshal.StringToCoTaskMemUTF8(name);
        try { int location=((delegate* unmanaged<uint,nint,int>)P("glGetUniformLocation"))(program,text); ((delegate* unmanaged<int,int,int,void>)P("glUniform2i"))(location,x,y); }
        finally { Marshal.FreeCoTaskMem(text); }
    }
    /// <summary>GLSL 소스를 컴파일하고 실패한 실제 진단을 예외에 담는다.</summary>
    private uint Shader(uint kind,string source)
    {
        uint shader=((delegate* unmanaged<uint,uint>)P("glCreateShader"))(kind);
        try
        {
            nint text=Marshal.StringToCoTaskMemUTF8(source);
            try { ((delegate* unmanaged<uint,int,nint*,int*,void>)P("glShaderSource"))(shader,1,&text,null); }
            finally { Marshal.FreeCoTaskMem(text); }
            ((delegate* unmanaged<uint,void>)P("glCompileShader"))(shader);
            int success; ((delegate* unmanaged<uint,uint,int*,void>)P("glGetShaderiv"))(shader,0x8b81,&success);
            if(success==0) throw new NotSupportedException("FSR GLSL 컴파일 실패: "+ShaderLog(shader,false));
            return shader;
        }
        catch { ((delegate* unmanaged<uint,void>)P("glDeleteShader"))(shader); throw; }
    }
    /// <summary>공식 셰이더를 전체 화면 정점 입구와 링크하고 임시 셰이더는 반납한다.</summary>
    private uint Program(string fragment)
    {
        uint vertex=Shader(0x8b31,VertexSource),pixel=0,program=0;
        try
        {
            pixel=Shader(0x8b30,fragment); program=((delegate* unmanaged<uint>)P("glCreateProgram"))();
            ((delegate* unmanaged<uint,uint,void>)P("glAttachShader"))(program,vertex); ((delegate* unmanaged<uint,uint,void>)P("glAttachShader"))(program,pixel);
            ((delegate* unmanaged<uint,void>)P("glLinkProgram"))(program);
            int success; ((delegate* unmanaged<uint,uint,int*,void>)P("glGetProgramiv"))(program,0x8b82,&success);
            if(success==0) throw new NotSupportedException("FSR GLSL 링크 실패: "+ShaderLog(program,true));
            return program;
        }
        catch { if(program!=0) ((delegate* unmanaged<uint,void>)P("glDeleteProgram"))(program); throw; }
        finally { ((delegate* unmanaged<uint,void>)P("glDeleteShader"))(vertex); if(pixel!=0) ((delegate* unmanaged<uint,void>)P("glDeleteShader"))(pixel); }
    }
    /// <summary>셰이더/프로그램의 실제 GL 진단 문자열을 읽는다.</summary>
    private string ShaderLog(uint value,bool program)
    {
        byte[] bytes=new byte[8192]; int count;
        fixed(byte* data=bytes) ((delegate* unmanaged<uint,int,int*,byte*,void>)P(program?"glGetProgramInfoLog":"glGetShaderInfoLog"))(value,bytes.Length,&count,data);
        return Encoding.UTF8.GetString(bytes,0,Math.Clamp(count,0,bytes.Length));
    }
    /// <summary>현재 문맥에서 자신이 만든 자원만 반납한다. SDL 문맥 자체는 MonoGame이 소유한다.</summary>
    public void Dispose()
    {
        if(_sdl==0) return;
        foreach(uint value in new[]{_easu,_rcas,_antiAlias,_blit}) if(value!=0) ((delegate* unmanaged<uint,void>)P("glDeleteProgram"))(value); // 두 프로그램을 반납한다.
        void Delete(string name,uint value) { if(value!=0) ((delegate* unmanaged<int,uint*,void>)P(name))(1,&value); } // 종류에 맞는 한 객체 삭제다.
        Delete("glDeleteTextures",_input); Delete("glDeleteTextures",_scaled); Delete("glDeleteTextures",_smoothed); Delete("glDeleteFramebuffers",_framebuffer); Delete("glDeleteVertexArrays",_vao);
        _input=_scaled=_smoothed=_framebuffer=_vao=_easu=_rcas=_antiAlias=_blit=0; NativeLibrary.Free(_sdl); _sdl=0;
    }
}
