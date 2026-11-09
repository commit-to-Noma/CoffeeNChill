param(
    [string]$Base = "http://localhost:8080",
    [string]$StaffToken,
    [string]$CustomerToken
)

$script:pass = 0
$script:fail = 0

function Call($Method, $Path, $Body = $null, $Headers = @{}) {
    $p = @{ Uri = "$Base$Path"; Method = $Method; UseBasicParsing = $true; Headers = $Headers }
    if ($Body -ne $null) {
        $p.Body = ($Body | ConvertTo-Json -Depth 5)
        $p.ContentType = "application/json"
    }
    try {
        $r = Invoke-WebRequest @p
        [pscustomobject]@{ Code = [int]$r.StatusCode; Text = $r.Content }
    }
    catch {
        $code = 0
        $text = $_.Exception.Message
        if ($_.Exception.Response) {
            $code = [int]$_.Exception.Response.StatusCode
            try {
                $sr = New-Object IO.StreamReader($_.Exception.Response.GetResponseStream())
                $text = $sr.ReadToEnd()
            } catch {}
        }
        [pscustomobject]@{ Code = $code; Text = $text }
    }
}

function Check($Name, $Actual, $Expected, $Detail = "") {
    if ($Actual -eq $Expected) {
        Write-Host ("PASS  {0} (got {1})" -f $Name, $Actual) -ForegroundColor Green
        $script:pass++
    } else {
        Write-Host ("FAIL  {0} (expected {1}, got {2})" -f $Name, $Expected, $Actual) -ForegroundColor Red
        if ($Detail) { Write-Host ("      " + $Detail) -ForegroundColor DarkYellow }
        $script:fail++
    }
}

if ([string]::IsNullOrWhiteSpace($StaffToken) -or
    [string]::IsNullOrWhiteSpace($CustomerToken)) {
    Write-Error "Provide -StaffToken and -CustomerToken from the Gateway login responses."
    exit 1
}

$staffHeaders = @{ Authorization = "Bearer $StaffToken" }
$customerHeaders = @{ Authorization = "Bearer $CustomerToken" }

$rand = Get-Random -Minimum 1000 -Maximum 9999

Write-Host "`n=== MENU ===" -ForegroundColor Cyan
$r = Call GET "/api/menu"
Check "GET /api/menu (anonymous)" $r.Code 200 $r.Text

$r = Call POST "/api/menu" @{ category = "Coffee"; sku = "TST-$rand"; name = "Test Latte $rand"; description = "Script test item"; price = 38.5; isAvailable = $true } $staffHeaders
Check "POST /api/menu create" $r.Code 201 $r.Text
$cat = "Coffee"; $id = $null
if ($r.Code -eq 201) {
    $item = $r.Text | ConvertFrom-Json
    $id = $item.id
    if ($item.category) { $cat = $item.category }
    Write-Host "      created item id=$id category=$cat"
}

if ($id) {
    $r = Call GET "/api/menu/item/$cat/$id"
    Check "GET single item" $r.Code 200 $r.Text

    $r = Call GET "/api/menu/category/$cat"
    Check "GET category list" $r.Code 200 $r.Text
    Check "Category list contains new item" ($r.Text -like "*$id*") $true

    $r = Call PUT "/api/menu/$cat/$id" @{ price = 41.0 } $staffHeaders
    Check "PUT update price" $r.Code 200 $r.Text

    $r = Call GET "/api/menu/item/$cat/$id"
    $upd = $r.Text | ConvertFrom-Json
    Check "Price changed to 41" $upd.price 41
    Check "Name kept after partial update" $upd.name "Test Latte $rand"

    $r = Call DELETE "/api/menu/$cat/$id" $null $staffHeaders
    Check "DELETE menu item" $r.Code 204 $r.Text

    $r = Call GET "/api/menu/item/$cat/$id"
    Check "GET deleted item returns 404" $r.Code 404 $r.Text
} else {
    Write-Host "SKIP  item tests (create failed)" -ForegroundColor Yellow
}

$r = Call POST "/api/menu" @{}
Check "POST /api/menu empty body returns 400" $r.Code 400 $r.Text

$r = Call POST "/api/menu" @{ category = "Coffee"; sku = "X"; name = "X"; description = "X"; price = 1; isAvailable = $true } $customerHeaders
Check "POST /api/menu as Customer returns 403" $r.Code 403 $r.Text

Write-Host "`n=== ORDERS ===" -ForegroundColor Cyan
$orderId = "ORD-T$rand"
$r = Call POST "/api/orders/queue" @{ orderId = $orderId; customerName = "Script Tester"; selectedItemSKUs = @("COF-001"); totalPrice = 38.5 }
Check "POST /api/orders/queue" $r.Code 202 $r.Text

$r = Call POST "/api/orders/queue" @{}
Check "POST /api/orders/queue empty body returns 400" $r.Code 400 $r.Text

$r = Call PUT "/api/orders/status" @{ orderId = $orderId; status = "Ready" } $customerHeaders
Check "PUT /api/orders/status as Customer returns 403" $r.Code 403 $r.Text

Write-Host "      waiting 12s for the queue processor to finish the order..."
Start-Sleep -Seconds 12

$r = Call PUT "/api/orders/status" @{ orderId = $orderId; status = "Ready" } $staffHeaders
Check "PUT /api/orders/status to Ready" $r.Code 200 $r.Text

$r = Call PUT "/api/orders/status" @{ orderId = $orderId; status = "Nonsense" } $staffHeaders
Check "PUT status with invalid status returns 400" $r.Code 400 $r.Text

$r = Call PUT "/api/orders/status" @{ orderId = "ORD-DOESNOTEXIST"; status = "Ready" } $staffHeaders
Check "PUT status for unknown order returns 404" $r.Code 404 $r.Text

Write-Host "`n=== DOCUMENTS ===" -ForegroundColor Cyan
$r = Call GET "/api/documents" $null $staffHeaders
Check "GET /api/documents as Admin" $r.Code 200 $r.Text

$r = Call GET "/api/documents" $null $customerHeaders
Check "GET /api/documents as Customer returns 403" $r.Code 403 $r.Text

$fname = "gateway-test-$rand.txt"
$tmp = Join-Path $env:TEMP $fname
Set-Content -Path $tmp -Value "Gateway test file $rand"

$code = & curl.exe -s -o NUL -w "%{http_code}" -H "Authorization: Bearer $StaffToken" -F "file=@$tmp" -F "directoryName=tests" "$Base/api/documents"
Check "POST /api/documents upload" ([int]$code) 201

$r = Call GET "/api/documents" $null $staffHeaders
Check "Upload appears in list" ($r.Text -like "*$fname*") $true

$r = Call GET "/api/documents/$fname" $null $staffHeaders
Check "GET /api/documents/{fileName} download" $r.Code 200 $r.Text

$r = Call DELETE "/api/documents/$fname" $null $staffHeaders
Check "DELETE document" $r.Code 204 $r.Text

$r = Call GET "/api/documents/$fname" $null $staffHeaders
Check "Download after delete returns 404" $r.Code 404 $r.Text

Remove-Item $tmp -ErrorAction SilentlyContinue

Write-Host "`n=== RESULT ===" -ForegroundColor Cyan
Write-Host ("{0} passed, {1} failed" -f $script:pass, $script:fail)
if ($script:fail -gt 0) { Write-Host "Paste the FAIL lines (and the yellow detail under them) into the chat." -ForegroundColor Yellow }
