# Tek dosyalık .exe'yi ve kurulum dosyasını publish klasöründe üretir.
# Kullanım: powershell -ExecutionPolicy Bypass -File installer\build.ps1

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot
$output = Join-Path $root 'publish'
[xml]$props = Get-Content (Join-Path $root 'Directory.Build.props')
$version = "$($props.Project.PropertyGroup.Version)".Trim()

# 1. .NET'i de içeren tek .exe
dotnet publish (Join-Path $root 'src\MyStats.App') -c Release -r win-x64 --self-contained true -o (Join-Path $output 'win-x64')
if ($LASTEXITCODE -ne 0) { throw 'Uygulama derlenemedi.' }

$exe = Join-Path $output "myStats-v$version-win-x64.exe"
Copy-Item (Join-Path $output 'win-x64\MyStats.App.exe') $exe -Force

# 2. Inno Setup derleyicisi bir kez indirilir, bilgisayara kurulmaz.
# Karma (hash) beklenenle aynı değilse dosya değiştirilmiştir, çalıştırılmaz.
$innoVersion = '6.7.3'
$innoHash = 'F780898E402FF80612CC8D9FCB8C6E02932BD1CB4C900FFDAA31F9341CFB49F4'
$inno = Join-Path $output "tools\innosetup-$innoVersion"

if (-not (Test-Path (Join-Path $inno 'tools\ISCC.exe'))) {
    New-Item -ItemType Directory -Force $inno | Out-Null
    $package = "$inno.zip"
    $ProgressPreference = 'SilentlyContinue'
    [Net.ServicePointManager]::SecurityProtocol = 'Tls12'
    Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/tools.innosetup/$innoVersion/tools.innosetup.$innoVersion.nupkg" -OutFile $package -UseBasicParsing

    if ((Get-FileHash $package -Algorithm SHA256).Hash -ne $innoHash) {
        Remove-Item $package
        throw 'İndirilen Inno Setup paketi beklenen dosya değil.'
    }

    Expand-Archive $package $inno -Force
    Remove-Item $package
}

# 3. Kurulum dosyası
& (Join-Path $inno 'tools\ISCC.exe') /Qp "/DVersion=$version" "/DSourceExe=$exe" "/O$output" (Join-Path $PSScriptRoot 'myStats.iss')
if ($LASTEXITCODE -ne 0) { throw 'Kurulum dosyası üretilemedi.' }

Get-ChildItem $output -Filter "myStats-v$version-*.exe" | Select-Object Name, @{ Name = 'MB'; Expression = { [math]::Round($_.Length / 1MB, 1) } }
