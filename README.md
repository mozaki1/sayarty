# سيارتي (Sayarty) — Iraqi-Accent AI Voice Car Marketplace

> **«احچي بالعراقي، تلكة سيارتك!»**

## Clean Architecture + SOLID Repository Structure
Open **`backend/Sayarty.slnx`** in **Visual Studio 2026** to see the full stack (Backend + Mobile + Docs) in one Solution Explorer:

- `backend/src/Sayarty.Domain` — Pure entities, enums, value objects, `ICleanlinessScorer`, `IFairPriceEngine` *(zero external dependencies)*
- `backend/src/Sayarty.Application` — Segregated SOLID interfaces (ISP/DIP), `IraqiDialectParser`, `SayartyRanker`, OCP `IRelaxationStrategy` pipeline, `IraqiReplyComposer`, `VoiceListingExtractor`, and focused Use Cases (`VoiceSearchUseCase`, `VoiceListingUseCase`, `CarCatalogQueryUseCase`, `FlywheelQueryUseCase`)
- `backend/src/Sayarty.Infrastructure` — Swappable adapters (`DefaultIraqiAutomotiveOntologyProvider`, `InMemoryCarCatalogRepository` → PostgreSQL/pgvector, `InMemoryVoiceSessionStore` → Redis, `InMemoryFlywheelLogger`, `GeminiVoiceProvider`)
- `backend/src/Sayarty.Api` — Thin ASP.NET Core (`.NET 11`) composition root + Minimal API endpoints + Azure-ready `Dockerfile` & `deploy-azure.ps1`
- `backend/tests/Sayarty.UnitTests` — Automated xUnit suite covering Iraqi slang, Cleanliness/Fair-Price guardrails, OCP relaxation, DIP audio stubs, and Voice-to-List
- `mobile/` — Thin React Native (Expo + TypeScript) mobile app for Android (`.apk`) & iOS (TestFlight / Expo Go)
- `docs/` — Blazor-to-React-Native crash course & closed algorithm blueprint

## Running & Testing Locally
```powershell
cd backend
dotnet test Sayarty.slnx
dotnet run --project src/Sayarty.Api --launch-profile lan-phone-test
```

### Enabling Live Iraqi Microphone Transcription (Server-Side Only!)
Never put any AI API key inside the mobile app. Set it strictly on the server (or Azure Key Vault / Azure Container Apps secret):
```powershell
$env:GEMINI_API_KEY = "YOUR_SERVER_KEY"
dotnet run --project src/Sayarty.Api --launch-profile lan-phone-test
```
