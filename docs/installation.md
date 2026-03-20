# Stocking Desktop Installation Guide

## Minimum System Requirements

- OS: Windows 10 (64-bit) or Windows 11 (64-bit)
- CPU: 2 cores or better
- RAM: 4 GB minimum (8 GB recommended)
- Disk: 300 MB free (plus log/data growth)
- Network: HTTPS access to the Stocking API endpoint

## Build Release Package (.exe)

From repository root:

```powershell
./scripts/publish-release.ps1
```

Publish output:

- `Stocking.Desktop/artifacts/publish/win-x64/`

Main executable:

- `Stocking.Desktop.exe`

## First-Run Configuration (API URL + Environment)

On first launch, the app creates a local user config file at:

- `%LOCALAPPDATA%\Stocking\user-settings.json`

Example:

```json
{
  "Environment": "Dev",
  "Api": {
    "BaseUrl": "https://localhost:5001"
  }
}
```

Update this file to point to your target API (Dev/Staging/Prod). Restart the app after changes.

Notes:

- `Api.BaseUrl` must be a valid **HTTPS** URL.
- Local file overrides packaged defaults.

## Install Steps (Internal Distribution)

1. Copy publish folder to target machine (or package with your internal software distribution tool).
2. Place app in an install directory (for example `C:\Program Files\Stocking Desktop\`).
3. Launch `Stocking.Desktop.exe`.
4. Configure `%LOCALAPPDATA%\Stocking\user-settings.json` if API/environment differs from default.
5. Sign in using valid credentials.

## Troubleshooting

- App fails on startup due to config: verify `%LOCALAPPDATA%\Stocking\user-settings.json` uses valid JSON and HTTPS URL.
- Cannot connect to API: verify base URL, firewall, certificate trust, and server health endpoint.
- Unexpected crash: inspect logs under app `logs/` directory.
