# Makes the unsigned package for the Microsoft Store, for x64 and ARM64 at once. The Store signs it.
# Needs the Windows SDK. The name and the publisher are in Partner Center, under Product identity.
param(
  [string] $Name = 'Restforcer',
  [string] $Publisher = 'CN=Restforcer Test',
  [string] $PublisherDisplayName = 'Restforcer Test',
  [string] $Version,
  [string] $Output = 'artifacts/store'
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Add-Type -AssemblyName System.Drawing

$root = Split-Path $PSScriptRoot
$project = "$root/src/Restforcer"
if (-not $Version) {
  # The Store takes neither a zero at the start nor anything but zero at the end: 0.2.0 becomes 1.2.0.0
  $v = [version](dotnet msbuild $project -getProperty:Version)
  $Version = "$($v.Major + 1).$($v.Minor).$($v.Build).0"
}
$sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" |
  Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 -ExpandProperty DirectoryName
$languages = @('en') + (Get-ChildItem "$project/Strings.*.resx" | ForEach-Object { $_.BaseName -replace '^Strings\.' })

$work = Join-Path ([IO.Path]::GetTempPath()) "restforcer-store-$([guid]::NewGuid())"
$images = "$work/images/Assets"
$null = New-Item -ItemType Directory -Force $images, "$work/packages", $Output

function Save-Logo($name, $size, $iconSize = $size) {
  $icon = [Drawing.Icon]::new("$project/app.ico", 256, 256)
  $source = $icon.ToBitmap()
  $image = [Drawing.Bitmap]::new($size, $size)
  $graphics = [Drawing.Graphics]::FromImage($image)
  $graphics.InterpolationMode = 'HighQualityBicubic'
  $graphics.PixelOffsetMode = 'HighQuality'
  $offset = ($size - $iconSize) / 2
  $graphics.DrawImage($source, [Drawing.RectangleF]::new($offset, $offset, $iconSize, $iconSize))
  $image.Save("$images/$name.png", 'Png')
  $graphics, $image, $source, $icon | ForEach-Object Dispose
}
Save-Logo 'StoreLogo.scale-200' 100
Save-Logo 'Square150x150Logo.scale-200' 300 200
Save-Logo 'Square44x44Logo.scale-200' 88
# Unplated: no coloured square behind the icon on the taskbar
foreach ($size in 16, 24, 32, 48, 256) {
  foreach ($form in '', '_altform-unplated', '_altform-lightunplated') { Save-Logo "Square44x44Logo.targetsize-$size$form" $size }
}

foreach ($architecture in 'x64', 'arm64') {
  $app = "$work/$architecture"
  dotnet publish $project -c Release -r win-$architecture --self-contained -p:DebugType=none -o $app
  Copy-Item "$work/images/Assets" $app -Recurse

  $manifest = Get-Content "$PSScriptRoot/AppxManifest.xml" -Raw
  $values = @{
    Name = $Name; Publisher = $Publisher; PublisherDisplayName = $PublisherDisplayName; Version = $Version
    Architecture = $architecture; Languages = -join ($languages | ForEach-Object { "<Resource Language=`"$_`" />" })
  }
  foreach ($key in $values.Keys) {
    $value = $key -eq 'Languages' ? $values[$key] : [Security.SecurityElement]::Escape($values[$key])
    $manifest = $manifest.Replace("{$key}", $value)
  }
  Set-Content "$app/AppxManifest.xml" $manifest

  # Only the images: it would take the folders with .NET translations for resources too
  & "$sdk/makepri.exe" createconfig /cf "$work/pri.xml" /dq en /o
  $config = [xml](Get-Content "$work/pri.xml")
  $packaging = $config.SelectSingleNode('/resources/packaging')
  if ($packaging) { $null = $packaging.ParentNode.RemoveChild($packaging) }
  $config.Save("$work/pri.xml")
  & "$sdk/makepri.exe" new /pr "$work/images" /cf "$work/pri.xml" /mn "$app/AppxManifest.xml" /of "$app/resources.pri" /o

  & "$sdk/makeappx.exe" pack /o /d $app /p "$work/packages/Restforcer-$architecture.msix"
}
& "$sdk/makeappx.exe" bundle /o /bv $Version /d "$work/packages" /p "$Output/Restforcer-$Version.msixbundle"
"Packed $Version for $Name, $Publisher"
