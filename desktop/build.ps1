# Build in Windows PowerShell or pwsh on Windows x64 with .NET Framework 4.8 and Node 22.
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$node = (Get-Command node.exe).Source
$version = (& $node -p 'process.version')
if ($version -notmatch '^v22\.' -or (& $node -p 'process.arch') -ne 'x64') { throw 'Use an official x64 Node 22 build' }
$dir = Join-Path ([IO.Path]::GetTempPath()) ('veyrion-build-'+[Guid]::NewGuid().ToString('N'))
$dest = Join-Path $dir 'app'
New-Item $dest -ItemType Directory -Force | Out-Null
New-Item 'dist' -ItemType Directory -Force | Out-Null
try {
 Copy-Item $node "$dest\node.exe"
 $license = Join-Path (Split-Path $node) 'LICENSE'
 if (Test-Path $license) { Copy-Item $license "$dest\NODE-LICENSE.txt" }
 else { Invoke-WebRequest "https://raw.githubusercontent.com/nodejs/node/$version/LICENSE" -OutFile "$dest\NODE-LICENSE.txt" }
 if ((Get-Item "$dest\NODE-LICENSE.txt").Length -lt 10000) { throw 'Node license missing' }
 Copy-Item 'Veyrion.mjs','README.md' -Destination $dest
 $stem='tunnel-client-v0.0.23-windows-amd64'
 $source="https://github.com/openai/tunnel-client/releases/download/v0.0.23/$stem"
 $ProgressPreference='SilentlyContinue'
 Invoke-WebRequest "$source.zip" -OutFile "$dir\tunnel.zip"
 if ((Get-FileHash "$dir\tunnel.zip").Hash -ne '9a6916c05318ec1eca4caeb2b1706e6f888560476633784aa93b887519bc5e36'){throw 'Unexpected OpenAI tunnel client archive'}
 Invoke-WebRequest "$source-licenses.txt" -OutFile "$dest\TUNNEL-NOTICES.txt"
 if ((Get-FileHash "$dest\TUNNEL-NOTICES.txt").Hash -ne '31ee210aadb46dda61ecb4357cb0e74ee0b57c9975a8734bd0f0b946130cdfd6'){throw 'Unexpected third-party notices'}
 Copy-Item desktop\TUNNEL-LICENSE.txt $dest
 Expand-Archive "$dir\tunnel.zip" "$dir\tunnel"
 $binary=@(Get-ChildItem "$dir\tunnel" -Recurse -Filter 'tunnel-client.exe')
 if($binary.Count -ne 1){Get-ChildItem "$dir\tunnel" -Recurse;throw 'Tunnel binary missing'}
 Copy-Item $binary[0].FullName "$dest\tunnel-client.exe"
 & "$dest\tunnel-client.exe" --version
 if ($LASTEXITCODE) {throw 'OpenAI client check failed'}
 Add-Type -AssemblyName System.Drawing
 $bitmap = [Drawing.Bitmap]::new(64,64)
 $g = [Drawing.Graphics]::FromImage($bitmap)
 $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
 $g.Clear([Drawing.Color]::FromArgb(17,19,23))
 $brush = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(144,245,197))
 $g.FillPolygon($brush,[Drawing.Point[]]@([Drawing.Point]::new(4,10),[Drawing.Point]::new(18,10),[Drawing.Point]::new(32,35),[Drawing.Point]::new(46,10),[Drawing.Point]::new(60,10),[Drawing.Point]::new(32,57)))
 $g.FillPolygon($brush,[Drawing.Point[]]@([Drawing.Point]::new(24,10),[Drawing.Point]::new(40,10),[Drawing.Point]::new(32,24)))
 $ico=[Drawing.Icon]::FromHandle($bitmap.GetHicon())
 $output=[IO.File]::Create("$dir\icon.ico")
 $ico.Save($output)
 $output.Dispose();$ico.Dispose();$g.Dispose();$brush.Dispose();$bitmap.Dispose()
 $common=@('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001','/win32manifest:desktop\app.manifest',"/win32icon:$dir\icon.ico",'/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Core.dll','/r:System.dll')
 & $compiler @common "/out:$dest\Veyrion.exe" /r:System.Web.Extensions.dll /r:System.Security.dll desktop\Tunnel.cs desktop\ChatGPT.cs desktop\Common.cs desktop\Program.cs desktop\Desktop.cs desktop\Broker.cs desktop\Overlay.cs
 if ($LASTEXITCODE) {throw 'App compilation failed'}
 Add-Type -AssemblyName System.IO.Compression.FileSystem
 [IO.Compression.ZipFile]::CreateFromDirectory($dest,"$dir\payload.zip")
 & $compiler @common "/resource:$dir\payload.zip,payload" /out:dist\VeyrionSetup.exe /r:Microsoft.CSharp.dll /r:System.IO.Compression.dll desktop\Common.cs desktop\Setup.cs
 if ($LASTEXITCODE) {throw 'Installer compilation failed'}
 Copy-Item "$dir\payload.zip" 'dist\VeyrionPortable.zip'
 $test = Start-Process -FilePath '.\dist\VeyrionSetup.exe' -ArgumentList '--verify' -PassThru
 if (!$test.WaitForExit(75000)) { $test.Kill(); throw 'Desktop verification timed out' }
 if ($test.ExitCode -ne 0) {
  if(Test-Path 'setup-check.txt'){Get-Content 'setup-check.txt'}
  throw "Desktop verification failed with code $($test.ExitCode)"
 }
 Write-Output "PASS: package extraction, reinstallation, Windows UI render, MCP pipe, denial, approved batch read, lock, Windows credential encryption, mock provisioning, real tunnel binary and MCP tools/list round trip against loopback. Node $version."
 $lines=Get-FileHash 'dist\VeyrionSetup.exe','dist\VeyrionPortable.zip' -Algorithm SHA256 | ForEach-Object { $_.Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($_.Path) }
 $lines | Set-Content 'dist\SHA256SUMS.txt' -Encoding ascii
 $lines
} finally { Remove-Item -Recurse -Force $dir }
