# Test script for OrderHub API endpoints
# This script tests both OrderCommand and PaymentCommand endpoints

$apiBaseUrl = "http://localhost:5000"

Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "OrderHub API Test Script" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""

# Generate a random OrderId for testing
$orderId = Get-Random -Minimum 10000 -Maximum 99999
Write-Host "Using OrderId: $orderId" -ForegroundColor Yellow
Write-Host ""

# Test 1: Create Order Command
Write-Host "[1/2] Testing POST /api/orders..." -ForegroundColor Green

$orderBody = @{
    orderId = $orderId
    customerId = 1001
    customerName = "João Silva - Test"
    orderDate = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    totalAmount = 150.50
    shippingAddress = @{
        street = "Rua das Flores, 123"
        city = "São Paulo"
        state = "SP"
        zipCode = "01234-567"
        country = "Brasil"
    }
} | ConvertTo-Json -Depth 3

try {
    $orderResponse = Invoke-RestMethod -Method Post -Uri "$apiBaseUrl/api/orders" -Body $orderBody -ContentType "application/json"
    Write-Host "✓ Order created successfully!" -ForegroundColor Green
    Write-Host "Response: $($orderResponse | ConvertTo-Json)" -ForegroundColor Gray
    Write-Host ""
}
catch {
    Write-Host "✗ Failed to create order" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    exit 1
}

# Wait a bit for the event to be processed
Write-Host "Waiting 2 seconds for event processing..." -ForegroundColor Yellow
Start-Sleep -Seconds 2

# Test 2: Create Payment Command
Write-Host "[2/2] Testing POST /api/payments..." -ForegroundColor Green

$paymentBody = @{
    orderId = $orderId
    payments = @(
        @{
            id = 1
            paymentDate = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
            amount = 150.50
            failureDate = "0001-01-01T00:00:00"
            reason = ""
            installments = 1
            paymentTypeId = 1
            paymentType = "Cartão de Crédito"
            paymentStatus = "Approved"
        }
    )
} | ConvertTo-Json -Depth 3

try {
    $paymentResponse = Invoke-RestMethod -Method Post -Uri "$apiBaseUrl/api/payments" -Body $paymentBody -ContentType "application/json"
    Write-Host "✓ Payment created successfully!" -ForegroundColor Green
    Write-Host "Response: $($paymentResponse | ConvertTo-Json)" -ForegroundColor Gray
    Write-Host ""
}
catch {
    Write-Host "✗ Failed to create payment" -ForegroundColor Red
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    exit 1
}

# Summary
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Test completed successfully!" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Check PostgreSQL events:" -ForegroundColor White
Write-Host "   SELECT * FROM order_hub.mt_events WHERE stream_id = '$orderId' ORDER BY seq_id;" -ForegroundColor Gray
Write-Host ""
Write-Host "2. Check MongoDB projection:" -ForegroundColor White
Write-Host "   db.order.findOne({ OrderId: $orderId })" -ForegroundColor Gray
Write-Host ""
Write-Host "3. View in Swagger UI:" -ForegroundColor White
Write-Host "   $apiBaseUrl/swagger" -ForegroundColor Gray
Write-Host ""
