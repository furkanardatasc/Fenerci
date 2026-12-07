# Dünya doğrulayıcı (Unity dışında çalışır)
# Kullanım: bu klasörde PowerShell'den ./run.ps1
$d = "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Data"
$dotnet = "$d\NetCoreRuntime\dotnet.exe"; $csc = "$d\DotNetSdk\sdk\8.0.318\Roslyn\bincore\csc.dll"
$fw = Get-ChildItem "$d\NetCoreRuntime\shared\Microsoft.NETCore.App" -Directory | Sort-Object Name | Select-Object -Last 1
$here = $PSScriptRoot; $out = Join-Path $env:TEMP "fenerci-roomcheck"; New-Item -ItemType Directory -Force $out | Out-Null
$refs = Get-ChildItem $fw.FullName -Filter "System*.dll" | Where-Object { $_.Name -notlike "*Native*" } | ForEach-Object { "-r:`"$($_.FullName)`"" }
$refs += "-r:`"$($fw.FullName)\netstandard.dll`""
$rd = Join-Path $here "..\..\..\Assets\Fenerci\Scripts\World\RoomDefs.cs"
$rsp = @("-nologo","-target:exe","-nostdlib","-langversion:latest","-nowarn:CS0649","-out:`"$out\roomcheck.dll`"") + $refs + @("`"$here\Check.cs`"", "`"$rd`"")
Set-Content "$out\b.rsp" $rsp -Encoding utf8
& $dotnet $csc "@$out\b.rsp"
Set-Content "$out\roomcheck.runtimeconfig.json" "{`"runtimeOptions`":{`"tfm`":`"net8.0`",`"framework`":{`"name`":`"Microsoft.NETCore.App`",`"version`":`"$($fw.Name)`"}}}"
& $dotnet "$out\roomcheck.dll"
