param([string]$GameDir = 'D:\Steam\steamapps\common\PUKEY_GODDESS_SHOT_TRICK')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '运行库.ps1')
$bin = Join-Path $GameDir 'PUKEY_GODDESS_SHOT_TRICK\Binaries\Win64'
$exe = Join-Path $bin 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping.exe'
if (!(Test-Path -LiteralPath $exe)) { throw '未找到游戏，请用 -GameDir 指定 Steam 游戏目录。' }
$runtime = Join-Path $bin 'ue4ss'
$mod = Join-Path $runtime 'Mods\GlassVision'
$record = Join-Path $mod 'install-record.json'
$runtimeOwned = $false
if (Test-Path -LiteralPath $record) { $runtimeOwned = [bool]((Get-Content -LiteralPath $record -Raw | ConvertFrom-Json).runtime_owned) }
if (!(Test-Path -LiteralPath (Join-Path $runtime 'UE4SS.dll'))) {
    if (Test-Path -LiteralPath (Join-Path $bin 'dwmapi.dll')) { throw '游戏目录已有其他 dwmapi.dll。为避免覆盖，安装已停止。' }
    $staging = Join-Path $PSScriptRoot '安装缓存'
    Expand-Archive -LiteralPath (Get-GlassVisionRuntimeArchive) -DestinationPath $staging -Force
    Copy-Item -LiteralPath (Join-Path $staging 'dwmapi.dll') -Destination $bin
    New-Item -ItemType Directory -Path $runtime -Force | Out-Null
    foreach ($name in @('UE4SS.dll','UE4SS-settings.ini','LICENSE')) {
        Copy-Item -LiteralPath (Join-Path $staging ('ue4ss\'+$name)) -Destination $runtime
    }
    $runtimeOwned = $true
}
New-Item -ItemType Directory -Path (Join-Path $mod 'Scripts') -Force | Out-Null
$template = Get-Content -LiteralPath (Join-Path $PSScriptRoot '源码\GlassVision.main.lua.in') -Raw -Encoding UTF8
$source = $template.Replace('@@MOD_ROOT@@',$mod.Replace('\','/'))
[IO.File]::WriteAllText((Join-Path $mod 'Scripts\main.lua'),$source,[Text.UTF8Encoding]::new($false))
if (!(Test-Path -LiteralPath (Join-Path $mod 'enabled.cfg'))) { [IO.File]::WriteAllText((Join-Path $mod 'enabled.cfg'),'1') }
$list = Join-Path $runtime 'Mods\mods.txt'
$entries = if (Test-Path -LiteralPath $list) { Get-Content -LiteralPath $list } else { @() }
if ($entries -match '^\s*GlassVision\s*:') { $entries = $entries -replace '^\s*GlassVision\s*:.*$','GlassVision : 1' }
else { $entries = @($entries) + 'GlassVision : 1' }
[IO.File]::WriteAllLines($list,[string[]]$entries,[Text.UTF8Encoding]::new($false))
@{runtime_owned=$runtimeOwned;game_bin=$bin;version='1.0';game_version=(Get-Item -LiteralPath $exe).VersionInfo.FileVersion} | ConvertTo-Json | Set-Content -LiteralPath $record -Encoding UTF8
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'game-bin.txt'),$bin,[Text.UTF8Encoding]::new($false))
Write-Host '酒精度数透视已安装。首次安装后重新启动游戏，进入对局即可。F2 切换开关。' -ForegroundColor Green
