# PowerShell скрипт для остановки всех процессов
# PowerShell script to stop all processes

Write-Host "[*] Остановка процессов..." -ForegroundColor Yellow
Write-Host "[*] Stopping processes..." -ForegroundColor Yellow
Write-Host ""

# Остановка всех Node.js процессов
Write-Host "[*] Killing Node.js processes..." -ForegroundColor Cyan
Get-Process node -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Write-Host "[+] Node.js процессы остановлены" -ForegroundColor Green
Start-Sleep -Seconds 1

# Остановка всех dotnet процессов
Write-Host "[*] Killing dotnet processes..." -ForegroundColor Cyan
Get-Process dotnet -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Write-Host "[+] Dotnet процессы остановлены" -ForegroundColor Green
Start-Sleep -Seconds 1

# Остановка специфичного процесса 21208
Write-Host "[*] Ensuring process 21208 is killed..." -ForegroundColor Cyan
Get-Process -Id 21208 -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Write-Host "[+] Process 21208 остановлен (если существовал)" -ForegroundColor Green
Start-Sleep -Seconds 1

# Проверка портов и освобождение их
Write-Host ""
Write-Host "[*] Checking ports 3000 and 5000..." -ForegroundColor Cyan

$ports = @(3000, 5000)
foreach ($port in $ports) {
    $process = Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue
    if ($process) {
        Write-Host "[!] Found process on port $port" -ForegroundColor Yellow
        $process | ForEach-Object {
            $pid = $_.OwningProcess
            Get-Process -Id $pid -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
            Write-Host "[+] Killed process $pid on port $port" -ForegroundColor Green
        }
    }
}

Start-Sleep -Seconds 2

Write-Host ""
Write-Host "[+] Все процессы остановлены успешно!" -ForegroundColor Green
Write-Host "[+] All processes stopped successfully!" -ForegroundColor Green
Write-Host ""
Write-Host "Press any key to exit..."
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
