param()
$ErrorActionPreference='Stop'
& (Join-Path $PSScriptRoot 'ReconnectExternalDocs.ps1')
$docs=Get-Item -LiteralPath (Join-Path $PSScriptRoot '..\..\Docs') -Force
$library=[IO.Path]::GetFullPath((Join-Path $docs.Target '..\..'))
& (Join-Path $library 'OpenLibrary.ps1')
