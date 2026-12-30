Start-Sleep -Milliseconds 250
$exe = Join-Path $PSScriptRoot 'publish\DualSkylineSaver.exe'
Start-Process -FilePath $exe -ArgumentList '/s','--lock'
