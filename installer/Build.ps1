param([ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version = '1.0.0')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $payload = Join-Path $PSScriptRoot '../Svitlo/bin/Setup/win-x64'
    $output = Join-Path $PSScriptRoot "../dist/Svitlochas-$Version-win-x64.msi"
    dotnet tool restore
    if ($LASTEXITCODE) { throw "WiX restore failed." }
    dotnet publish ../Svitlo/Svitlo.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None "-p:Version=$Version" -o $payload
    if ($LASTEXITCODE) { throw "Application publish failed." }
    dotnet tool run wix build Package.wxs -arch x64 -d "Version=$Version" -d "Payload=$payload" -intermediateFolder ../Svitlo/obj/Setup -pdbtype none -o $output
    if ($LASTEXITCODE) { throw "MSI build failed." }
    Get-Item $output
} finally {
    Pop-Location
}
