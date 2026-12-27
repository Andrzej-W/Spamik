#Requires -Version 7
<#
.SYNOPSIS
  Publishes the applications and creates their installers in the "artifacts" folder.
.PARAMETER Application
  Names of the applications. By default the installers of both are created.
.PARAMETER Compiler
  Location of ISCC.exe, the command-line compiler of Inno Setup 7. By default it is searched for in the usual places.
#>
[CmdletBinding()]
param(
  [ValidateSet('Spamik', 'SpamikB')]
  [string[]]$Application = ('Spamik', 'SpamikB'),
  [string]$Compiler
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot

if (-not $Compiler) {
  $Compiler = "$env:LOCALAPPDATA\Programs", $env:ProgramFiles, ${env:ProgramFiles(x86)} |
    ForEach-Object { Join-Path $_ 'Inno Setup 7\ISCC.exe' } |
    Where-Object { Test-Path $_ } |
    Select-Object -First 1
}
if (-not $Compiler) {
  throw 'Inno Setup 7 has not been found. Install it with: winget install JRSoftware.InnoSetup.7'
}

foreach ($name in $Application) {
  # Files left by an earlier version would otherwise become a part of the installer.
  $publish = Join-Path $root "artifacts/publish/$name"
  if (Test-Path $publish) {
    Remove-Item $publish -Recurse -Force
  }

  dotnet publish (Join-Path $root "src/$name/$name.csproj") -c Release -o $publish --nologo -v:q
  if ($LASTEXITCODE -ne 0) {
    throw "$name has not been published."
  }

  & $Compiler /Qp (Join-Path $PSScriptRoot "$name.iss")
  if ($LASTEXITCODE -ne 0) {
    throw "The installer of $name has not been created."
  }
}

Get-ChildItem (Join-Path $root 'artifacts/*-setup.exe')
