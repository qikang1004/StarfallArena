param(
    [string]$Editor = 'D:\Program Files\cowork\2022.3.62f3c1\Editor\Unity.exe',
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$Editor = (Resolve-Path -LiteralPath $Editor).Path
$android = Join-Path (Split-Path $Editor) 'Data\PlaybackEngines\AndroidPlayer'
$tools = Join-Path $android 'SDK\build-tools\34.0.0'
$output = Join-Path (Split-Path $PSScriptRoot) 'output'
$apk = Join-Path $output 'mobile\StarfallArena.apk'
New-Item -ItemType Directory -Force -Path $output | Out-Null

function Invoke-Unity([string]$Name, [string]$Options) {
    $log = Join-Path $output "$Name.log"
    $flags = "-batchmode -buildTarget Android -projectPath ""$PSScriptRoot"" -logFile ""$log"" $Options"
    Write-Host "Unity: $Name -> $log"
    $p = Start-Process -FilePath $Editor -ArgumentList $flags -WindowStyle Hidden -PassThru
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { throw "Unity exited $($p.ExitCode). See $log" }
}

$java = $env:JAVA_HOME
$options = $env:JAVA_TOOL_OPTIONS
try {
    if ($Test) {
        dotnet run --project (Join-Path $PSScriptRoot 'CoreHarness\CoreHarness.csproj') -c Release
        if ($LASTEXITCODE) { throw 'CoreHarness failed' }
        foreach ($mode in 'EditMode','PlayMode') {
            $graphics = if ($mode -eq 'PlayMode') { '-force-d3d11' } else { '-nographics' }
            $xml = Join-Path $output "$mode.xml"
            Invoke-Unity $mode "$graphics -runTests -testPlatform $mode -testFilter Starfall.Mobile.Tests -testResults ""$xml"""
            $run = ([xml](Get-Content -LiteralPath $xml -Raw -Encoding UTF8)).'test-run'
            if ($run.result -ne 'Passed' -or [int]$run.passed -lt 1 -or $run.passed -ne $run.total) {
                throw "Incomplete test run. See $xml"
            }
            Write-Host "$mode passed: $($run.passed)/$($run.total)"
        }
    }

    # Keep SDK discovery timeouts local to this Unity process, not the Flutter toolchain.
    $env:JAVA_TOOL_OPTIONS = "$options -Dsun.net.client.defaultConnectTimeout=5000 -Dsun.net.client.defaultReadTimeout=9000"
    Invoke-Unity 'android-build' '-nographics -quit -executeMethod Starfall.Mobile.Editor.BuildMobilePrototype.BuildAndroidApk'
    $env:JAVA_TOOL_OPTIONS = $options
    $env:JAVA_HOME = Join-Path $android 'OpenJDK'
    & "$tools\apksigner.bat" verify --verbose $apk
    if ($LASTEXITCODE) { throw 'APK signature verification failed' }
    & "$tools\zipalign.exe" -c 4 $apk
    if ($LASTEXITCODE) { throw 'APK alignment verification failed' }
    $metadata = & "$tools\aapt.exe" dump badging $apk
    if ($LASTEXITCODE -or -not ($metadata -match "^package: name='com\.starfallarena\.mobile'") -or
        -not ($metadata -match "^native-code: .*'arm64-v8a'")) { throw 'Unexpected APK identity or ABI' }
    $metadata | Select-String '^(package:|sdkVersion:|targetSdkVersion:|native-code:)'
    Write-Host "APK: $apk ($((Get-Item $apk).Length) bytes)"
    Write-Host "SHA256: $((Get-FileHash -LiteralPath $apk -Algorithm SHA256).Hash)"
} finally {
    $env:JAVA_HOME = $java
    $env:JAVA_TOOL_OPTIONS = $options
}
