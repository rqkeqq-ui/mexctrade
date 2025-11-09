# PowerShell скрипт для запуска Node.js и C# приложения
# PowerShell script to start Node.js and C# application

Write-Host "[*] Запуск сервера..." -ForegroundColor Yellow
Write-Host "[*] Starting server..." -ForegroundColor Yellow
Write-Host ""

# Переход в папку проекта
Set-Location $PSScriptRoot

# Запуск Node.js сервера в фоне
Write-Host "[+] Запускаю Node.js сервер на порту 3000..." -ForegroundColor Green
Write-Host "[+] Starting Node.js server on port 3000..." -ForegroundColor Green
Start-Process -FilePath "cmd.exe" -ArgumentList "/k cd node-server && node index.js" -WindowStyle Normal

# Ждем 3 секунды для инициализации сервера
Start-Sleep -Seconds 3

# Запуск C# приложения
Write-Host ""
Write-Host "[+] Запускаю C# приложение (dotnet run)..." -ForegroundColor Green
Write-Host "[+] Starting C# application (dotnet run)..." -ForegroundColor Green
Start-Process -FilePath "cmd.exe" -ArgumentList "/k dotnet run --project MexcTradingBot.csproj" -WindowStyle Normal

Write-Host ""
Write-Host "[*] Оба компонента запущены!" -ForegroundColor Green
Write-Host "[*] Both components started!" -ForegroundColor Green
Write-Host "[*] Node.js: http://localhost:3000" -ForegroundColor Cyan
Write-Host "[*] C# App: Running (check command window above)" -ForegroundColor Cyan
Write-Host ""
Write-Host "Press any key to exit..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
