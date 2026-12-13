function Get-GlassVisionRuntimeArchive {
    $archive=Join-Path $PSScriptRoot 'UE4SS_v4.0.0.zip'
    $url='https://github.com/UE4SS-RE/RE-UE4SS/releases/download/v4.0.0/UE4SS_v4.0.0.zip'
    $expectedHash='251AD0D1381A241750E036F5918CBF2B5D7EC58EBC608CB2DD09D459D0C81E45'
    if (!(Test-Path -LiteralPath $archive)) {
        Write-Host '正在从 UE4SS 官方下载 v4.0.0 运行库……'
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -Uri $url -OutFile $archive -UseBasicParsing
    }
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expectedHash) {
        throw 'UE4SS 压缩包校验失败。请移走该压缩包后重试，未安装运行库。'
    }
    return $archive
}
