# Builds dist\NuclearChristmas.dll against a copy of the game. Needs Nuclear Option with BepInEx 5. No .NET SDK required. -Lab builds the test version into the separate test copy instead.
param([string]$Game = "${env:ProgramFiles(x86)}\Steam\steamapps\common\Nuclear Option", [switch]$Lab)
$ErrorActionPreference = "Stop"
if ($Lab) { $Game = [IO.Path]::GetFullPath("$PSScriptRoot\..\..\NuclearOption-SnowLab\game") }
$managed = "$Game\NuclearOption_Data\Managed"
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = @('mscorlib','netstandard','System','System.Core','UnityEngine','UnityEngine.CoreModule','UnityEngine.PhysicsModule','UnityEngine.AudioModule','UnityEngine.InputLegacyModule','UnityEngine.ScreenCaptureModule','UnityEngine.ImageConversionModule','UnityEngine.ParticleSystemModule','UnityEngine.UIModule','Assembly-CSharp','Mirage','UniTask' | % { "$managed\$_.dll" }) + "$Game\BepInEx\core\BepInEx.dll", "$Game\BepInEx\core\0Harmony.dll"
$out = "$PSScriptRoot\dist\NuclearChristmas.dll"; $extra = "/warn:4"; $files = @("$PSScriptRoot\src\*.cs")
if ($Lab) { $out = "$Game\BepInEx\plugins\NuclearChristmas\NuclearChristmas.dll"; $files += "$PSScriptRoot\lab\*.cs"; $extra = "/define:LAB" }
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ $extra /nowarn:1701,1702 "/out:$out" ($refs | % { "/reference:$_" }) $files
if ($LASTEXITCODE) { throw "build failed" }
"built $out"
