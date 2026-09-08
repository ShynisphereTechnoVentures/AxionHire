# Local Startup Notes

Date: June 29, 2026

## Current Web URLs

- AxiForge.Web: `http://localhost:5242`
- AxiPlus.Web: `http://localhost:5099`
- AxiHire.Web: `http://localhost:5268`

## Current API URLs

- AxiForge.API: `http://localhost:5055`
- AxiPlus.API: `http://localhost:5235`
- AxiHire.API: `http://localhost:5068`

## What Happened

AxiForge.Web was already running on port `5242`, so starting it again failed with:

`Failed to bind to address http://127.0.0.1:5242: address already in use.`

That means the app is already started, not broken.

AxiPlus.Web uses launch settings from:

`AxiPlus/AxiPlus.Web/Properties/launchSettings.json`

Its HTTP URL is `http://localhost:5099`. Opening `http://localhost:5092` will fail unless you explicitly start it on that port.

## Recommended Terminal Commands

Start AxiForge Web:

```powershell
dotnet run --project AxiForge\AxiForge.Web\AxiForge.Web.csproj --no-build
```

Open:

```text
http://localhost:5242/login
```

Start AxiPlus Web:

```powershell
dotnet run --project AxiPlus\AxiPlus.Web\AxiPlus.Web.csproj --no-build
```

Open:

```text
http://localhost:5099/login
```

Start AxiHire API:

```powershell
dotnet run --project AxiHire\AxiHire.API\AxiHire.API.csproj --no-build
```

Open:

```text
http://localhost:5068/api/health
```

Start AxiHire Web:

```powershell
dotnet run --project AxiHire\AxiHire.Web\AxiHire.Web.csproj --no-build
```

Open:

```text
http://localhost:5268/
```

## If A Port Is Already In Use

Find the process:

```powershell
netstat -ano | Select-String ':5242'
netstat -ano | Select-String ':5099'
netstat -ano | Select-String ':5268'
```

Stop a specific process:

```powershell
Stop-Process -Id <PID> -Force
```

Only stop the PID shown for the port you want to free.

## Silent Terminal Is Normal

The web apps may not print much after startup because logging is filtered to warning and above. If the terminal command does not exit and the port is listening, the app is running.
