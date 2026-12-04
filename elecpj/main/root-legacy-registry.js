// 실제 Config {&경로}의 Windows 기본값만 읽는다. 쓰기/외부 서버·사용자 문자열 실행을 하지 않는다.
'use strict';
const path=require('node:path'); // 고정 Windows PowerShell 실행 파일만 선택한다.
const {execFileSync}=require('node:child_process'); // 고정 스크립트와 stdin JSON을 분리한다.
// 원문의 root 이름 길이 비교 우선순서와 .NET 실제 enum이다.
const ROOTS=Object.freeze([['HKEY_CLASSES_ROOT',-2147483648],['HKEY_CURRENT_USER',-2147483647],['HKEY_LOCAL_MACHINE',-2147483646],['HKEY_USERS',-2147483645],['HKEY_CURRENT_CONFIG',-2147483643],['HKEY_DYN_DATA',-2147483642]]);
// 인자로 코드를 만들지 않는다. 열린 기본키/하위키/기본값은 실제 OS 조회 후 모두 반납한다.
const SCRIPT=`$ProgressPreference = 'SilentlyContinue'
[Console]::InputEncoding = [Text.UTF8Encoding]::new($false)
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$request = [Console]::In.ReadToEnd() | ConvertFrom-Json
$baseKey = $null
$openedKey = $null
$valueKey = $null
$result = $null
try {
  $baseKey = [Microsoft.Win32.RegistryKey]::OpenBaseKey([Microsoft.Win32.RegistryHive][int]$request.hive, [Microsoft.Win32.RegistryView]::Default)
  $openedKey = $baseKey.OpenSubKey([string]$request.main, $false)
  if ($null -ne $openedKey) {
    if ([string]::IsNullOrEmpty([string]$request.value)) { $selectedKey = $openedKey }
    else { $valueKey = $openedKey.OpenSubKey([string]$request.value, $false); $selectedKey = $valueKey }
    if ($null -ne $selectedKey) {
      $value = $selectedKey.GetValue('', $null, [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
      if ($value -is [string]) { $result = @{ value = $value } }
    }
  }
} catch { $result = $null }
finally {
  if ($null -ne $valueKey) { $valueKey.Dispose() }
  if ($null -ne $openedKey) { $openedKey.Dispose() }
  if ($null -ne $baseKey) { $baseKey.Dispose() }
}
ConvertTo-Json -InputObject $result -Compress
`;
// 첫 두 구분자를 각각 NUL로 바꾼 원문 CString/역순 구분자와 prefix root 비교다.
function registryRequest(input,invalidRoot) { const text=String(input).split('\0',1)[0];if(Buffer.byteLength(text,'utf8')>=1024)throw new RangeError('R 레지스트리 경로의 실제1024BYTE 범위');const slash=text.indexOf('\\'),hash=text.indexOf('#');if(slash<0||hash<0)return null;const root=text.slice(0,Math.min(slash,hash)).replace(/[a-z]/gu,(letter)=>String.fromCharCode(letter.charCodeAt(0)-32)),selected=ROOTS.find(([name])=>root.startsWith(name));if(!selected){if(typeof invalidRoot!=='function')throw new Error('R 레지스트리 실제 keyValue 진단 장치 미연결');invalidRoot();return null;}return{hive:selected[1],main:text.slice(slash+1,hash>slash?hash:undefined),value:text.slice(hash+1,slash>hash?slash:undefined)}; }
// windowsHide/고정 실행 파일·고정 encoded script·제한시간과 UTF-8 JSON만 사용한다.
function readRootRegistryValue(input,invalidRoot,{platform=process.platform,run=execFileSync,systemRoot=process.env.SystemRoot}={}) { const request=registryRequest(input,invalidRoot);if(!request||platform!=='win32'||request.hive===-2147483642)return null;if(!systemRoot)throw new Error('R 실제 Windows SystemRoot 미연결');const executable=path.win32.join(systemRoot,'System32','WindowsPowerShell','v1.0','powershell.exe'),output=run(executable,['-NoLogo','-NoProfile','-NonInteractive','-EncodedCommand',Buffer.from(SCRIPT,'utf16le').toString('base64'),'-OutputFormat','Text'],{input:JSON.stringify(request),encoding:'utf8',stdio:['pipe','pipe','pipe'],windowsHide:true,timeout:30000,maxBuffer:65536}),result=JSON.parse(String(output).replace(/^\uFEFF/u,'').trim());if(result===null)return null;if(typeof result.value!=='string')throw new TypeError('R 실제 레지스트리 문자열 결과 필요');if(Buffer.byteLength(result.value,'utf8')+1>80)return null;return result.value.split('\0',1)[0]; }
module.exports={readRootRegistryValue,registryRequest}; // main/worker만 사용하고 OS/프로세스 장치를 renderer에 노출하지 않는다.
