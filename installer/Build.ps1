[CmdletBinding()]
param(
    [string] $Compiler = 'ISCC.exe',
    [string] $GrpcurlArchive
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$project = Join-Path $root 'src/Performeter.Desktop/Performeter.Desktop.csproj'
$compilerPath = (Get-Command $Compiler -CommandType Application).Source
$work = Join-Path $artifacts ('publish-' + [Guid]::NewGuid().ToString('N'))
$publish = Join-Path $work 'app'
$checksum = '412dbe98dc6f3fddfbdc15db061768495d3b4c6ee24de998c83c36f79857680d'
$download = 'https://github.com/fullstorydev/grpcurl/releases/download/v1.9.4/grpcurl_1.9.4_windows_x86_64.zip'

New-Item -Path $work -ItemType Directory -Force | Out-Null
try {
    if (-not $GrpcurlArchive) {
        $GrpcurlArchive = Join-Path $work 'grpcurl.zip'
        Invoke-WebRequest -Uri $download -OutFile $GrpcurlArchive -UseBasicParsing
    }
    if ((Get-FileHash -LiteralPath $GrpcurlArchive -Algorithm SHA256).Hash -ne $checksum) {
        throw 'The grpcurl archive failed checksum verification.'
    }

    dotnet publish $project --configuration Release --runtime win-x64 --self-contained true --output $publish -p:DebugType=None
    if ($LASTEXITCODE -ne 0) { throw 'Desktop publish failed.' }

    Expand-Archive -LiteralPath $GrpcurlArchive -DestinationPath (Join-Path $publish 'tools')
    & $compilerPath '/Qp' "/DPublishDir=$publish" (Join-Path $PSScriptRoot 'Performeter.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }

    $zip = Join-Path $artifacts 'Performeter-portable-win-x64.zip'
    Compress-Archive -Path (Join-Path $publish '*') -DestinationPath $zip -Force
    Get-FileHash -Algorithm SHA256 -LiteralPath $zip, (Join-Path $artifacts 'Performeter-Setup-win-x64.exe')
}
finally {
    $target = Get-Item -LiteralPath $work
    if ($target.Parent.FullName -eq $artifacts -and $target.Name -match '^publish-[0-9a-f]{32}$' -and
        -not ($target.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $target.FullName -Recurse -Force
    }
}
