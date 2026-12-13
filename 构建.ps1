param([string]$OutputDirectory=$PSScriptRoot)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot '运行库.ps1')
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw '未找到 .NET Framework 4.x C# 编译器。' }
$build=Join-Path $PSScriptRoot '.build'
New-Item -ItemType Directory -Path $build -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '源码\GlassVision.cs') -Destination (Join-Path $build 'GlassVision.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '源码\Installer.cs') -Destination (Join-Path $build 'Installer.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot '源码\GlassVision.main.lua.in') -Destination (Join-Path $build 'main.lua.in') -Force
Copy-Item -LiteralPath (Get-GlassVisionRuntimeArchive) -Destination (Join-Path $build 'runtime.zip') -Force
Push-Location -LiteralPath $build
try {
    & $compiler /nologo /target:winexe /platform:x64 /codepage:65001 /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /resource:runtime.zip,GlassVision.UE4SS.zip /resource:main.lua.in,GlassVision.ModLua /out:DrunkGodTrainer.exe GlassVision.cs Installer.cs
    if ($LASTEXITCODE -ne 0) { throw 'C# 编译失败。' }
} finally { Pop-Location }
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $build 'DrunkGodTrainer.exe') -Destination (Join-Path $OutputDirectory 'DrunkGodTrainer.exe') -Force
Write-Host '构建完成：DrunkGodTrainer.exe（已内置运行库和 Lua 模组）' -ForegroundColor Green
