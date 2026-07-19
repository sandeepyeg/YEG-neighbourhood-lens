# YegLens Web

Angular frontend for YEG Neighbourhood Lens.

## Development

From the repository root:

```bash
npm --prefix apps/web install --include=dev
npm --prefix apps/web start
```

Open `http://localhost:4200`.

For the full local stack, prefer Aspire from the repository root:

```bash
dotnet run --project apps/apphost/YegLens.AppHost.csproj
```

## Build

```bash
npm --prefix apps/web run build
```
