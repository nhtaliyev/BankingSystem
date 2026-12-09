<#
.SYNOPSIS
    Fills a RUNNING Banking System API with demo data, using the API itself (so every rule is respected).

.DESCRIPTION
    Creates two demo customers, gives them accounts and cards, deposits money as the administrator, and makes a few
    transfers (account to own card, card to another customer's card by number, account to another customer's account
    by number). Safe to run again: existing users, accounts and cards are reused.

    Works with Windows PowerShell 5.1 and PowerShell 7+. The development certificate is accepted automatically.

.EXAMPLE
    ./scripts/seed-demo.ps1 -AdminEmail admin@example.com -AdminPassword '<admin password>' -DemoPassword '<a strong password>'

.NOTES
    -DemoPassword must follow the password rules: 10+ characters, upper and lower case, a digit and a symbol.
    The API must be running (default https://localhost:7139). Do not use this against a real deployment.
#>
param(
    [string]$ApiUrl = "https://localhost:7139",
    [Parameter(Mandatory = $true)] [string]$AdminEmail,
    [Parameter(Mandatory = $true)] [string]$AdminPassword,
    [Parameter(Mandatory = $true)] [string]$DemoPassword,
    [string]$CustomerEmail = "demo.customer@example.com",
    [string]$FriendEmail = "demo.friend@example.com"
)

$ErrorActionPreference = "Stop"

# ---------- TLS: accept the local development certificate ----------
$certParams = @{}
if ($PSVersionTable.PSVersion.Major -ge 7) {
    $certParams = @{ SkipCertificateCheck = $true }
}
else {
    [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
    [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]::Tls12
}

# Enum values are sent as numbers by this API.
$AZN = 0
$USD = 1
$ClosedAccount = 2
$ClosedCard = 3

function Get-ErrorText($err) {
    if ($err.ErrorDetails -and $err.ErrorDetails.Message) { return $err.ErrorDetails.Message }
    return $err.Exception.Message
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        $Body = $null,
        [string]$Token = $null,
        [switch]$AllowFailure
    )

    $request = @{
        Method      = $Method
        Uri         = ($ApiUrl.TrimEnd('/') + $Path)
        ContentType = "application/json"
        Headers     = @{}
    }
    if ($Token) { $request.Headers["Authorization"] = "Bearer $Token" }
    if ($null -ne $Body) { $request.Body = ($Body | ConvertTo-Json -Depth 5) }

    try {
        return Invoke-RestMethod @request @certParams
    }
    catch {
        if ($AllowFailure) { return $null }
        throw "$Method $Path failed: $(Get-ErrorText $_)"
    }
}

function Get-Token([string]$Email, [string]$Password) {
    $login = Invoke-Api -Method POST -Path "/api/auth/login" -Body @{ email = $Email; password = $Password; rememberMe = $false }
    return $login.accessToken
}

function Ensure-Customer([string]$Email, [string]$FullName, [string]$Phone) {
    # Registering an existing e-mail fails: that is fine, we just log in afterwards.
    $null = Invoke-Api -Method POST -Path "/api/auth/register" -AllowFailure -Body @{
        fullName        = $FullName
        email           = $Email
        password        = $DemoPassword
        confirmPassword = $DemoPassword
        phoneNumber     = $Phone
        birthday        = "1998-05-17T00:00:00Z"
    }
    return Get-Token $Email $DemoPassword
}

function Ensure-Account([string]$Token, [int]$Currency) {
    $mine = @(Invoke-Api -Method GET -Path "/api/accounts/my" -Token $Token)
    $existing = $mine | Where-Object { $_.currency -eq $Currency -and $_.status -ne $ClosedAccount } | Select-Object -First 1
    if ($existing) { return $existing }
    return Invoke-Api -Method POST -Path "/api/accounts" -Token $Token -Body @{ currency = $Currency }
}

function Ensure-Card([string]$Token, $Account) {
    $cards = @(Invoke-Api -Method GET -Path "/api/cards/account/$($Account.id)" -Token $Token)
    $existing = $cards | Where-Object { $_.status -ne $ClosedCard } | Select-Object -First 1
    if ($existing) { return $existing }
    return Invoke-Api -Method POST -Path "/api/cards" -Token $Token -Body @{ accountId = $Account.id }
}

function Add-Money([string]$AdminToken, $Account, [decimal]$Target) {
    if ([decimal]$Account.balance -ge $Target) { return }
    $null = Invoke-Api -Method POST -Path "/api/transactions/deposit" -Token $AdminToken -Body @{
        accountId   = $Account.id
        amount      = $Target
        description = "Demo funding"
    }
}

Write-Host "Banking System demo data -> $ApiUrl" -ForegroundColor Cyan

$adminToken = Get-Token $AdminEmail $AdminPassword
Write-Host "  admin logged in"

$customerToken = Ensure-Customer $CustomerEmail "Demo Customer" "+994501110001"
$friendToken = Ensure-Customer $FriendEmail "Demo Friend" "+994501110002"
Write-Host "  customers ready: $CustomerEmail, $FriendEmail"

$customerAzn = Ensure-Account $customerToken $AZN
$customerUsd = Ensure-Account $customerToken $USD
$friendAzn = Ensure-Account $friendToken $AZN
$customerCard = Ensure-Card $customerToken $customerAzn
$friendCard = Ensure-Card $friendToken $friendAzn
Write-Host "  accounts and cards ready"

Add-Money $adminToken $customerAzn 1000
Add-Money $adminToken $customerUsd 500
Add-Money $adminToken $friendAzn 200

# Transfers only the first time (a customer with several transactions already has a history).
$history = Invoke-Api -Method GET -Path "/api/transactions?page=1&pageSize=1" -Token $customerToken
if ($history.totalCount -lt 3) {
    # 1) top up the customer's own card from the account
    $null = Invoke-Api -Method POST -Path "/api/transactions/transfer" -Token $customerToken -Body @{
        fromAccountId = $customerAzn.id; toCardId = $customerCard.id
        amount = 100; currency = $AZN; description = "Top up my card"
    }

    # 2) pay the friend's card by typing its number (the friend reveals it first)
    $friendNumber = (Invoke-Api -Method POST -Path "/api/cards/$($friendCard.id)/reveal" -Token $friendToken).cardNumber
    $null = Invoke-Api -Method POST -Path "/api/transactions/transfer" -Token $customerToken -Body @{
        fromCardId = $customerCard.id; toCardNumber = $friendNumber
        amount = 25; currency = $AZN; description = "Coffee"
    }

    # 3) pay the friend's account by its number
    $null = Invoke-Api -Method POST -Path "/api/transactions/transfer" -Token $customerToken -Body @{
        fromAccountId = $customerAzn.id; toAccountNumber = $friendAzn.accountNumber
        amount = 40; currency = $AZN; description = "Dinner share"
    }
    Write-Host "  transfers made"
}
else {
    Write-Host "  transfers skipped (the demo customer already has a history)"
}

Write-Host ""
Write-Host "Done. Log in to the website with:" -ForegroundColor Green
Write-Host "  customer: $CustomerEmail"
Write-Host "  friend:   $FriendEmail"
Write-Host "  password: (the -DemoPassword you passed)"
Write-Host "  admin:    $AdminEmail"
