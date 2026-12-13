param([string]$ExePath=(Join-Path $PSScriptRoot 'DrunkGodTrainer.exe'))
$ErrorActionPreference='Stop'
$build=Join-Path $PSScriptRoot '.build'
New-Item -ItemType Directory -Path $build -Force | Out-Null
$scratch=Join-Path $build ('smoke-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'tests\InstallerSmokeTest.cs') -Destination (Join-Path $build 'InstallerSmokeTest.cs') -Force
Push-Location -LiteralPath $build
try {
    & $compiler /nologo /target:exe /platform:x64 /out:InstallerSmokeTest.exe InstallerSmokeTest.cs
    if($LASTEXITCODE -ne 0) { throw '测试程序编译失败。' }
    & (Join-Path $build 'InstallerSmokeTest.exe') $ExePath $scratch
    if($LASTEXITCODE -ne 0) { throw '安装器集成验证失败。' }
} finally { Pop-Location }
