@echo off
setlocal
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
  "$r = & dotnet --list-runtimes 2^>^&1; if ($LASTEXITCODE -ne 0) { Write-Host ''; Write-Host '[NOT FOUND] Microsoft .NET is not installed or dotnet.exe is unavailable.' -ForegroundColor Red; Write-Host 'Install Microsoft .NET 8 Desktop Runtime from:' -ForegroundColor Yellow; Write-Host 'https://dotnet.microsoft.com/en-us/download/dotnet/8.0'; exit 1 }; $m = $r | Where-Object { $_ -match '^Microsoft\.WindowsDesktop\.App 8\.' }; Write-Host ''; if ($m) { Write-Host '[READY] Microsoft .NET 8 Desktop Runtime is installed:' -ForegroundColor Green; $m | ForEach-Object { Write-Host ('  ' + $_) }; exit 0 } else { Write-Host '[NOT FOUND] Microsoft .NET 8 Desktop Runtime is not installed.' -ForegroundColor Red; Write-Host 'Install the Desktop Runtime (not only the basic Runtime) from:' -ForegroundColor Yellow; Write-Host 'https://dotnet.microsoft.com/en-us/download/dotnet/8.0'; exit 1 }"
echo.
pause
endlocal
