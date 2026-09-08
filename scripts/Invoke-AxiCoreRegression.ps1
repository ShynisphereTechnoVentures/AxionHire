param(
    [string]$AxiForgeApi = "http://localhost:5055",
    [string]$AxiForgeWeb = "http://localhost:5242",
    [string]$AxiPlusApi = "http://localhost:5235",
    [string]$AxiPlusWeb = "http://localhost:5099",
    [string]$AxiHireApi = "http://localhost:5068",
    [string]$AxiHireWeb = "http://localhost:5268"
)

$ErrorActionPreference = "Stop"

function Invoke-RegressionCheck {
    param(
        [string]$Name,
        [scriptblock]$Check
    )

    Write-Host "Entering -> AxiCore -> scripts -> Invoke-AxiCoreRegression.ps1 -> Invoke-RegressionCheck"
    try {
        & $Check
        Write-Host "PASS -> $Name"
    }
    catch {
        Write-Host "FAIL -> $Name -> $($_.Exception.Message)"
        throw
    }
    finally {
        Write-Host "Exiting -> AxiCore -> scripts -> Invoke-AxiCoreRegression.ps1 -> Invoke-RegressionCheck"
    }
}

function Assert-HttpSuccess {
    param(
        [string]$Name,
        [string]$Url,
        [string]$Method = "GET",
        [object]$Body = $null
    )

    Write-Host "Entering -> AxiCore -> scripts -> Invoke-AxiCoreRegression.ps1 -> Assert-HttpSuccess"
    try {
        $parameters = @{
            Uri             = $Url
            Method          = $Method
            UseBasicParsing = $true
        }

        if ($null -ne $Body) {
            $parameters.ContentType = "application/json"
            $parameters.Body = ($Body | ConvertTo-Json -Depth 12)
        }

        $response = Invoke-WebRequest @parameters
        if ($response.StatusCode -lt 200 -or $response.StatusCode -gt 299) {
            throw "$Name returned HTTP $($response.StatusCode)"
        }
    }
    finally {
        Write-Host "Exiting -> AxiCore -> scripts -> Invoke-AxiCoreRegression.ps1 -> Assert-HttpSuccess"
    }
}

function Assert-HttpStatus {
    param(
        [string]$Name,
        [string]$Url,
        [int]$ExpectedStatusCode,
        [string]$Method = "GET",
        [object]$Body = $null
    )

    Write-Host "Entering -> AxiCore -> scripts -> Invoke-AxiCoreRegression.ps1 -> Assert-HttpStatus"
    try {
        $parameters = @{
            Uri             = $Url
            Method          = $Method
            UseBasicParsing = $true
        }

        if ($null -ne $Body) {
            $parameters.ContentType = "application/json"
            $parameters.Body = ($Body | ConvertTo-Json -Depth 12)
        }

        $statusCode = $null
        try {
            $response = Invoke-WebRequest @parameters
            $statusCode = [int]$response.StatusCode
        }
        catch {
            if ($_.Exception.Response -and $_.Exception.Response.StatusCode) {
                $statusCode = [int]$_.Exception.Response.StatusCode
            }
            else {
                throw
            }
        }

        if ($statusCode -ne $ExpectedStatusCode) {
            throw "$Name returned HTTP $statusCode; expected HTTP $ExpectedStatusCode"
        }
    }
    finally {
        Write-Host "Exiting -> AxiCore -> scripts -> Invoke-AxiCoreRegression.ps1 -> Assert-HttpStatus"
    }
}

Invoke-RegressionCheck "AxiForge API health" {
    Assert-HttpSuccess "AxiForge API health" "$AxiForgeApi/api/health"
}

Invoke-RegressionCheck "AxiForge login page" {
    Assert-HttpSuccess "AxiForge login page" "$AxiForgeWeb/login"
}

Invoke-RegressionCheck "AxiForge practice page" {
    Assert-HttpSuccess "AxiForge practice page" "$AxiForgeWeb/practice"
}

Invoke-RegressionCheck "AxiForge roadmaps page" {
    Assert-HttpSuccess "AxiForge roadmaps page" "$AxiForgeWeb/roadmaps"
}

Invoke-RegressionCheck "AxiForge coding problems API" {
    Assert-HttpSuccess "AxiForge coding problems API" "$AxiForgeApi/api/coding/problems"
}

Invoke-RegressionCheck "AxiForge assessments API" {
    Assert-HttpSuccess "AxiForge assessments API" "$AxiForgeApi/api/assessments"
}

Invoke-RegressionCheck "AxiForge password reset request" {
    Assert-HttpSuccess "AxiForge password reset request" "$AxiForgeApi/api/auth/request-password-reset" "POST" @{ email = "regression.student@example.com" }
}

Invoke-RegressionCheck "AxiForge resend email confirmation" {
    Assert-HttpSuccess "AxiForge resend email confirmation" "$AxiForgeApi/api/auth/resend-confirmation" "POST" @{ email = "regression.student@example.com" }
}

Invoke-RegressionCheck "AxiForge invalid email confirmation token rejection" {
    Assert-HttpStatus "AxiForge invalid email confirmation token rejection" "$AxiForgeApi/api/auth/confirm-email" 400 "POST" @{ token = "invalid-token" }
}

Invoke-RegressionCheck "AxiPlus login page" {
    Assert-HttpSuccess "AxiPlus login page" "$AxiPlusWeb/login"
}

Invoke-RegressionCheck "AxiPlus Admin AxiForge page shell" {
    Assert-HttpSuccess "AxiPlus Admin AxiForge page shell" "$AxiPlusWeb/admin/axiforge"
}

Invoke-RegressionCheck "AxiPlus API swagger" {
    Assert-HttpSuccess "AxiPlus API swagger" "$AxiPlusApi/swagger/index.html"
}

Invoke-RegressionCheck "AxiHire API health" {
    Assert-HttpSuccess "AxiHire API health" "$AxiHireApi/api/health"
}

Invoke-RegressionCheck "AxiHire candidate queue page" {
    Assert-HttpSuccess "AxiHire candidate queue page" "$AxiHireWeb/"
}

Invoke-RegressionCheck "AxiHire candidate list and detail API" {
    $response = Invoke-WebRequest -Uri "$AxiHireApi/api/candidates" -UseBasicParsing
    $candidates = $response.Content | ConvertFrom-Json
    if ($null -eq $candidates -or $candidates.Count -lt 1) {
        throw "AxiHire candidate list returned no candidates."
    }

    $candidateId = $candidates[0].id
    Assert-HttpSuccess "AxiHire candidate detail API" "$AxiHireApi/api/candidates/$candidateId"
}

Write-Host "REGRESSION COMPLETE -> AxiCore -> AxiPlus/AxiForge/AxiHire shell and API smoke checks passed."
