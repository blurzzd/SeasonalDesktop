# Contributing to Solstice (SeasonalDesktop)

Thank you for your interest in contributing to **Solstice**!

## Prerequisites
- Windows 11 (64-bit)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Inno Setup 6+](https://jrsoftware.org/isinfo.php) (only required to compile the Windows installer)

## Building & Testing Locally
```powershell
# Restore & run unit tests
dotnet test Solstice.sln -c Release

# Build and run the desktop application
dotnet run --project src/Solstice.App/Solstice.App.csproj -c Release

# Build full Release packages (Inno Setup installer + Portable ZIP + SHA256SUMS.txt)
powershell -ExecutionPolicy Bypass -File scripts/build-release.ps1
```

## Guidelines
- Keep particle and rendering loops allocation-free (use structs and pre-allocated pools in `Solstice.Engine`).
- Never introduce unnecessary admin/UAC elevation requirements.
- Test multi-monitor DPI scaling and selective click-through behavior when modifying `Solstice.Platform` or `OverlayWindow`.
- Add unit tests in `tests/Solstice.Tests` for new simulation or persistence logic.

## Pull Requests
1. Fork the repository and create a feature branch (`git checkout -b feat/my-feature`).
2. Ensure `dotnet test Solstice.sln -c Release` passes with zero warnings or errors.
3. Open a Pull Request describing your changes and how they were tested on Windows 11.
