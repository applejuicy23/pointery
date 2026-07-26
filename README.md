# Pointery

Windows mouse pointer packs — backup, import, one-click apply.

## Download

Grab the latest build from [Releases](https://github.com/applejuicy23/pointery/releases).

- **Pointery-v*-win-x64.zip** — self-contained, no .NET install needed
- Windows **x64** only for now

## How to run

1. Download the zip from Releases
2. Extract anywhere
3. Run `Pointery.exe`

Portable: no installer. Packs are stored under `%LocalAppData%\Pointery\packs\`.

## What it does

- **Save current setup** — snapshot the live Windows cursor scheme
- **Import .zip / folder** — packs with `.cur` / `.ani` and optional `install.inf`
- **Click a pack** — apply it immediately
- Auto-repair older imports that only mapped a couple of pointers

## Dev

```powershell
dotnet run --project src/Pointery
```

Requires .NET 8 SDK.

## Notes

Cursor utilities sometimes trip antivirus — that's common for this niche.
