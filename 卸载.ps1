$ErrorActionPreference='Stop'
$binFile=Join-Path $PSScriptRoot 'game-bin.txt'
. (Join-Path $PSScriptRoot '运行库.ps1')
if (!(Test-Path -LiteralPath $binFile)) { throw '找不到安装记录，请先运行安装脚本确认游戏位置。' }
$bin=[IO.Path]::GetFullPath((Get-Content -LiteralPath $binFile -Raw).Trim())
if (!(Test-Path -LiteralPath (Join-Path $bin 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping.exe'))) { throw '安装路径校验失败，未删除文件。' }
$running=Get-Process -Name 'PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping' -ErrorAction SilentlyContinue
if ($running) { throw '请先退出游戏，再运行卸载。' }
$runtime=[IO.Path]::GetFullPath((Join-Path $bin 'ue4ss'))
$mod=[IO.Path]::GetFullPath((Join-Path $runtime 'Mods\GlassVision'))
if (!$mod.StartsWith($runtime+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { throw '目录校验失败。' }
$recordPath=Join-Path $mod 'install-record.json'
$own=$false
if(Test-Path -LiteralPath $recordPath) { $own=[bool]((Get-Content -LiteralPath $recordPath -Raw | ConvertFrom-Json).runtime_owned) }
$list=Join-Path $runtime 'Mods\mods.txt'
$entries=@()
if(Test-Path -LiteralPath $list) { $entries=@(Get-Content -LiteralPath $list | Where-Object {$_ -notmatch '^\s*GlassVision\s*:'}); [IO.File]::WriteAllLines($list,[string[]]$entries,[Text.UTF8Encoding]::new($false)) }
if(Test-Path -LiteralPath $mod) { Remove-Item -LiteralPath $mod -Recurse -Force }
$otherEnabled=@($entries | Where-Object {$_ -match '^\s*[^;#].*:\s*1\s*$'})
if($own -and $otherEnabled.Count -eq 0) {
    $proxy=Join-Path $bin 'dwmapi.dll'
    $staging=Join-Path $PSScriptRoot '卸载校验缓存'
    Expand-Archive -LiteralPath (Get-GlassVisionRuntimeArchive) -DestinationPath $staging -Force
    $expected=(Get-FileHash -LiteralPath (Join-Path $staging 'dwmapi.dll')).Hash
    if((Test-Path -LiteralPath $proxy) -and (Get-FileHash -LiteralPath $proxy).Hash -eq $expected) {
        Remove-Item -LiteralPath $proxy -Force
        # Keep shared runtime files and any other disabled mods; without our proxy they do not load.
    }
}
Write-Host '酒精度数透视已卸载。游戏文件和存档未删除。' -ForegroundColor Green
