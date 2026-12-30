$ErrorActionPreference = "Stop"
$base = "http://localhost:5000"

Write-Host "1. Get JWT..."
$tokenBody = @{ clientId = "demo"; clientSecret = "demo" } | ConvertTo-Json
$tokenResp = Invoke-RestMethod -Method Post -Uri "$base/auth/token" -ContentType "application/json" -Body $tokenBody
$token = $tokenResp.token

Write-Host "2. Guest offline..."
Invoke-RestMethod -Method Post -Uri "$base/guest/mode" -ContentType "application/json" -Body '{"mode":"offline"}' | Out-Null

Write-Host "3. Create booking..."
$headers = @{ Authorization = "Bearer $token" }
$bookingBody = @{ reservationId = "R123"; guest = "ana@example.com" } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "$base/bookings" -Headers $headers -ContentType "application/json" -Body $bookingBody

Write-Host "4. Waiting for retries (5s)..."
Start-Sleep -Seconds 5

Write-Host "5. Guest online..."
Invoke-RestMethod -Method Post -Uri "$base/guest/mode" -ContentType "application/json" -Body '{"mode":"online"}' | Out-Null

Write-Host "6. Waiting for next retry (10s)..."
Start-Sleep -Seconds 10

Write-Host "7. Check inbox..."
Invoke-RestMethod -Uri "$base/guest/inbox" | ConvertTo-Json -Depth 5

Write-Host "8. Check status..."
Invoke-RestMethod -Uri "$base/bookings/R123/status" -Headers $headers | ConvertTo-Json -Depth 5