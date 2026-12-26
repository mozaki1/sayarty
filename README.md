# سيارتي (Sayarty) — Iraqi-Accent AI Voice Car Marketplace

> **«احچي بالعراقي، تلكة سيارتك!»**

## Repository Structure
- `docs/00-react-native-crash-course.md` — React Native (Expo) guide for Blazor / Angular / .NET MVC developers
- `docs/01-architecture-and-algorithm.md` — Closed 5-layer architecture, Iraqi Car Ontology, Cleanliness Scorer, Fair-Price (`لقطة`) Engine & 5-Factor Ranker
- `backend/` — Closed ASP.NET Core (`.NET 11`) API + proprietary Iraqi voice intelligence engine + xUnit tests + Azure-ready `Dockerfile`
- `mobile/` *(next step)* — Thin React Native (Expo + TypeScript) mobile app for Android (`.apk`) & iOS (TestFlight / Expo Go)

## Running & Testing the Closed Backend Locally
```powershell
cd backend
dotnet test Sayarty.slnx
dotnet run --project src/Sayarty.Api
```

### Enabling Live Iraqi Microphone Transcription (Server-Side Only!)
Never put any AI API key inside the mobile app. Set it strictly on the server (or Azure Key Vault / Azure Container Apps secret):
```powershell
$env:GEMINI_API_KEY = "YOUR_SERVER_KEY"
dotnet run --project src/Sayarty.Api
```

## Delivering to Abu Zainab in Iraq
1. Deploy `backend/` to a public HTTPS endpoint (e.g. **Azure Container Apps** using `backend/Dockerfile`).
2. Point `mobile/` to that public HTTPS URL.
3. Build an installable **Android `.apk`** via `eas build --platform android --profile preview` (send the `.apk` link directly over WhatsApp!) or **iOS TestFlight** for iPhone.
4. Review Abu Zainab's real Iraqi test phrases via `GET /api/v1/flywheel/logs` to tune local slang accuracy.
