# Sayarty (`سيارتي`) — Closed Clean Architecture & Proprietary Iraqi Algorithm Blueprint

**Official Brand:** `سيارتي` (**Sayarty**) — *"احچي بالعراقي، تلكة سيارتك!"*  
**Version:** 1.1 (Clean Architecture + SOLID) · **Date:** 26 December 2026  
**Repository:** `https://github.com/mozaki1/sayarty` (`Sayarty.slnx` for Visual Studio 2026)  
**Core Strategy:** Thin React Native Mobile Client + **100% Closed Server-Side Clean Architecture (`.NET 11`) Iraqi Voice Intelligence & Ranking Engine** (ready for future ML sidecar and shared reuse with the Iraq Zero-Paper Government Platform).

---

## 1. High-Level Closed Architecture

> **IP Protection Rule:** Zero prompts, zero AI API keys, zero Iraqi slang rules, and zero ranking weights ever ship inside the React Native app. The phone app is strictly a thin audio/photo/UI client.

```mermaid
flowchart LR
    subgraph Client ["Thin Client (Zero IP Exposed)"]
        RN["React Native App (Expo + TypeScript)<br/>Arabic RTL · Mic · Camera · In-App Chat"]
    end

    subgraph Edge ["Security & Anti-Scraping Edge"]
        GW["API Gateway / Security Middleware<br/>JWT (+964 OTP) · App Attest / Play Integrity · Rate Limiting"]
    end

    subgraph Core ["Closed Sayarty Server (ASP.NET Core / .NET)"]
        VOX["1. Iraqi Voice Orchestrator<br/>Audio -> Intent + Transcript"]
        ONT["2. Closed Iraqi Car Ontology<br/>أكو/ماكو · شدة/ورقة · مونيكا · وارد"]
        CLN["3. Condition & Cleanliness Scorer<br/>0-100 مقياس النظافة العراقي"]
        PRC["4. Iraqi Fair-Price & Deal Engine<br/>لقطة / سعر عادل / أعلى من السوق"]
        RNK["5. Proprietary 5-Factor Ranker<br/>SayartyScore + Smart ماكو... بس أكو Relaxer"]
        VTL["6. 15-Sec Voice-to-List Engine<br/>Showroom Auto-Listing"]
        FLY["7. Private Iraqi Data Flywheel<br/>Voice Queries + Corrections + Clicks"]
    end

    subgraph Data ["Data & AI Infrastructure"]
        PG[("PostgreSQL + pgvector<br/>Hybrid SQL + Semantic Search")]
        RD[("Redis Cache<br/>Sessions & Rate Limits")]
        BLOB[("Azure Blob Storage + CDN<br/>Car Photos & Ephemeral Audio")]
        LLM["Multimodal Audio AI Provider<br/>(Abstracted Behind Interface)"]
    end

    RN -- "TLS / Encrypted Audio + Auth" --> GW
    GW --> VOX
    GW --> VTL
    VOX --> LLM
    VOX --> ONT --> RNK
    VTL --> LLM
    VTL --> ONT --> CLN --> PRC --> PG
    RNK --> PG
    RNK --> RD
    RNK --> FLY
    FLY --> PG
    GW --> BLOB
```

### 1.1 Why C# / ASP.NET Core (`.NET 11`) for the Closed Server?
- **Native team strength:** Built on `.NET 11` + `Sayarty.slnx` for Visual Studio 2026, leveraging full C# typing, fast debugging, and Test Explorer.
- **Fast, strongly typed, and closed:** Compiled server binaries keep the Iraqi Ontology, Cleanliness Scorer, and Ranking weights completely server-side and fast.
- **Clean ML upgrade path:** V1 runs our closed deterministic + statistical Iraqi pricing/scoring engine behind `IFairPriceEngine`; V2 plugs in **ML.NET** or a private **Python ML sidecar** without changing a single mobile API or use case!
- **Direct synergy with Government Platform:** Swapping only `IIraqiOntologyProvider` (`Cars` ↔ `IraqGov`) lets the same Iraqi voice pipeline power voice-assisted Zero-Paper government transactions in a 100% isolated government deployment.

### 1.2 Clean Architecture & SOLID Layer Design (`backend/Sayarty.slnx`)
All dependencies strictly point **inward** toward `Sayarty.Domain` (zero circular dependencies; zero infrastructure leakage into business rules):

```mermaid
flowchart TB
    API["Sayarty.Api<br/>Thin Composition Root + Minimal API Endpoints<br/>(VoiceEndpoints · ListingEndpoints · FlywheelEndpoints)"]
    INF["Sayarty.Infrastructure<br/>Swappable Adapters: DefaultIraqiOntology · InMemory/Postgres Repo ·<br/>InMemory/Redis Sessions · FlywheelLogger · GeminiVoiceProvider"]
    APP["Sayarty.Application<br/>Segregated Interfaces (ISP) · IraqiDialectParser · SayartyRanker ·<br/>OCP Relaxation Strategies · IraqiReplyComposer · Focused Use Cases"]
    DOM["Sayarty.Domain (0 Dependencies)<br/>Entities (CarListing, ShowroomInfo, FlywheelLogEntry) ·<br/>Value Objects (IraqiPriceFormatter, ParsedIraqiQuery) ·<br/>Domain Services (ICleanlinessScorer, IFairPriceEngine)"]

    API --> APP
    API --> INF
    INF --> APP
    INF --> DOM
    APP --> DOM
```

| SOLID Principle | How It Is Implemented in `Sayarty` |
| :--- | :--- |
| **S — Single Responsibility** | Every class has one job: `VoiceSearchUseCase`, `VoiceListingUseCase`, `CarCatalogQueryUseCase`, `FlywheelQueryUseCase`, `IraqiReplyComposer`, `IraqiDialectParser`, `CleanlinessScorer`, `FairPriceEngine`, `SayartyRanker`, `VoiceListingExtractor`. |
| **O — Open / Closed** | Add new *"ماكو ... بس أكو"* relaxation steps by registering a new `IRelaxationStrategy`; tune ranking via `RankingWeightsOptions`; swap Car/Gov vocabulary via `IIraqiOntologyProvider` — **zero edits to existing ranker/parser code**. |
| **L — Liskov Substitution** | Clean composition and immutable records; any `IMultimodalVoiceProvider`, `IRelaxationStrategy`, or repository implementation cleanly honors its contract. |
| **I — Interface Segregation** | Endpoints inject narrow ports only: `VoiceEndpoints` → `IVoiceSearchUseCase` & `IVoiceListingUseCase`; `ListingEndpoints` → `ICarCatalogQueryUseCase`; `FlywheelEndpoints` → `IFlywheelQueryUseCase`. |
| **D — Dependency Inversion** | High-level use cases depend 100% on abstractions (`ICarCatalogRepository`, `IVoiceSessionStore`, `IFlywheelLogger`, `IMultimodalVoiceProvider`, `IFairPriceEngine`). Swapping In-Memory → PostgreSQL/`pgvector` + Redis requires **only 1 line in `Infrastructure/DependencyInjection.cs`**. |

> **Full-Stack Visibility in Visual Studio 2026:** `backend/Sayarty.slnx` also includes `/mobile/` (React Native Expo screens, hooks, API client, `eas.json`) and `/docs/` as solution folders so the entire product is browsable in one Solution Explorer without affecting `dotnet build`.

---

## 2. The 5 Closed Algorithmic Layers (Our Defensible Moat)

### Layer 1: Closed Iraqi Automotive Ontology (`IIraqiOntologyProvider` + `IraqiDialectParser`)
Generic AI models hallucinate Iraqi currency math, street nicknames, and import condition nuances. Our closed server enforces a deterministic **Iraqi Normalization Pipeline** *after* multimodal speech understanding:

| Category | Raw Iraqi Dialect / Slang | Canonical Structured Value |
| :--- | :--- | :--- |
| **Currency Units** | `ورقة` / `ورقتين` / `35 ورقة` | `× $100` (`$100`, `$200`, `$3,500`) |
| **Currency Bundles** | `شدة` / `دفتر` / `شدتين ونص` / `3 شدات و20 ورقة` | `× $10,000` (`$10,000`, `$25,000`, `$32,000`) |
| **Dinar Disambiguation** | `20 مليون` (IQD) vs. `شدتين` (USD) | Converted using configurable Baghdad parallel/market USD-IQD rate |
| **Price Operators** | `جوة / أقل من` (`<=`), `بحدود / تقريباً` (`±10%`), `فوك` (`>=`) | Structured `MinPriceUsd`, `MaxPriceUsd` |
| **Negotiation & Swap** | `بيها مجال` / `أكو مجال` · `قفل` · `مراوس` | `IsNegotiable = true` · `Fixed` · `AcceptsTradeIn = true` |
| **Iraqi Car Nicknames** | `مونيكا` (Land Cruiser), `أوباما` (Chrysler 300), `تشارجر / جارجر` (Charger), `سبورتج`, `توسان`, `سانتافي`, `جيب لاريدو`, `بطة` | Canonical `(MakeId, ModelId, TrimAliases)` |
| **Import Spec (`الوارد`)** | `خليجي` · `أمريكي` · `كندي` · `كوري` · `أوروبي` · `شركة (وكالة)` | Enum `ImportSpec`: `GCC`, `US`, `Canada`, `Korea`, `EU`, `OfficialDealer` |
| **Plate & Registration** | `رقم بغداد` · `رقم أربيل / شمالي` · `رقم البصرة / جنوبي` · `منافيست` · `مرقمة` | `PlateGovernorate` + `RegistrationStatus` (`Registered`, `Manifest`) |
| **Conversational Anchors** | `أكو` ("there is / do you have"), `ماكو` ("none / isn't there"), `تدلل`, `بس`, `شوية أرخص` | Drives intent classification & multi-turn session memory |

---

### Layer 2: Iraqi Cleanliness & Damage Scorer (`مقياس النظافة العراقي`, 0–100)
Instead of treating condition text as unsearchable words, every listing is assigned a closed **0–100 `CleanlinessScore`** calculated server-side when published (and updated if verified):

- **Baseline:** `100`
- **Deductions (Closed Server Rules):**
  - `دعامية لدعامية بدون صبغ` (Zero paint, clean): `-0`
  - `صبغ بارد / تعديل بارد` (Paintless dent repair): `-3` per panel
  - `صبغ تجميلي قطعة واحدة` (1 cosmetic panel): `-5` per panel
  - `تبديل قطعة بدون دواخل` (Replaced fender/door, intact internals): `-8`
  - `إيرباك طالع` (Deployed airbag): `-18`
  - `ضرر شاصي / دواخل` (Chassis / structural impact): `-30`
  - `غركانة` (Flood damage): `-45` (hard-excluded whenever buyer says `مو غركانة` or `نظيفة`)
  - Mileage penalty adjusted relative to vehicle age (`km / max(1, currentYear - modelYear)`)
- **Trust Boost:** `+5` (capped at `100`) for Verified Showrooms or Phase-2 VIN-verified clean history.

---

### Layer 3: Iraqi Fair-Price & "Loqta" Engine (`تقييم السعر العادل`)
Every Iraqi car's fair value depends heavily on **Model + Year + Import Spec (`خليجي` trades at a clear premium over `أمريكي` in Iraq!) + Plate Origin + Cleanliness Score + Mileage**.

- **V1 (Statistical Market Benchmark in C#):** Computes dynamic segment medians `(Make, Model, Year, ImportSpec)` adjusted by `CleanlinessScore` and `PlateCategory` (Baghdad/Federal vs. Kurdistan vs. Manifest):
  - `DeltaPct = (ListingPrice - EstimatedFairPrice) / EstimatedFairPrice`
  - **`لقطة` (`Loqta` / Great Deal):** `DeltaPct <= -0.06` (≥ 6% below fair market value AND `CleanlinessScore >= 80` so wrecked junk is never falsely labeled `لقطة`!)
  - **`سعر عادل` (`Fair`):** `-0.06 < DeltaPct <= +0.06`
  - **`أعلى من السوق` (`AboveMarket`):** `DeltaPct > +0.06`
- **V2 (Trained ML Pricing Model):** Gradient-boosted regression trained on live Sayarty showroom prices, price drops, and confirmed buyer-to-dealer call outcomes.

---

### Layer 4: Proprietary 5-Factor Hybrid Ranking Formula + Smart `ماكو... بس أكو` Relaxer
When an Iraqi buyer speaks, our server runs a **Hybrid Search** (strict PostgreSQL filters + `pgvector` semantic similarity for soft intent like *"عائلية واقتصادية بالبنزين"*) and ranks every candidate using our closed server formula:

$$\text{SayartyScore}(c, q) = 0.32 \cdot S_{\text{intent}}(c, q) + 0.23 \cdot S_{\text{deal}}(c) + 0.22 \cdot S_{\text{clean}}(c) + 0.13 \cdot S_{\text{trust}}(c) + 0.10 \cdot S_{\text{fresh}}(c)$$

Where:
- $S_{\text{intent}}$: Exact filter match + semantic vector similarity to buyer's natural-language preference
- $S_{\text{deal}}$: Value score from our Iraqi Fair-Price model (rewards genuine `لقطة` deals)
- $S_{\text{clean}}$: Normalized `CleanlinessScore / 100`
- $S_{\text{trust}}$: Showroom verification tier, response speed, and historical listing accuracy
- $S_{\text{fresh}}$: Time-decay score keeping active, unsold inventory at the top

#### Smart `ماكو ... بس أكو` Relaxation Algorithm
A buyer should **never** hit a dead empty screen if a tiny constraint caused 0 hits:
1. If strict query returns `0` cars, the engine relaxes **one soft constraint at a time** in priority order:
   - Step A: Expand budget by `+10%` (e.g., 15–20 `ورقة` difference)
   - Step B: Expand model year by `±1 year`
   - Step C: Relax color or neighboring governorate plate
2. Returns the closest top matches with an authentic Iraqi spoken explanation:
   > *"بهذا السعر بالضبط ماكو هسه، بس أكو وحدة 2021 أنظف بفرق 15 ورقة — تحب تشوفها؟"*

---

### Layer 5: Self-Learning Iraqi Voice Data Flywheel
Logged privately on our server from **Day 1** (never shared externally):
- Every voice session stores: `SessionId`, raw transcript, extracted JSON filters, user follow-up corrections (*"لا قصدت..."*), viewed cars, in-app chats, and dealer call events.
- Every **15-Second Voice-to-List** session logs the AI-extracted listing **and** any manual field edits made by the dealer before tapping Publish — automatically creating **gold-standard Iraqi labeled training data** for fine-tuning our private Iraqi NLU model in V2!

---

## 3. Core Database Schema (PostgreSQL + `pgvector`)

| Table | Purpose | Key Columns |
| :--- | :--- | :--- |
| `users` | Buyers & dealer staff | `id`, `phone_e164` (`+964...`), `display_name`, `role` (`Buyer`, `Dealer`, `Admin`), `preferred_lang`, `created_at` |
| `showrooms` | Verified Iraqi car dealers | `id`, `name_ar`, `name_en`, `governorate`, `district` (`البياع`, `النهضة`, etc.), `phone`, `is_verified`, `trust_score` |
| `car_listings` | All published vehicles | `id`, `showroom_id`, `seller_user_id`, `make_ar/en`, `model_ar/en`, `year`, `color_ar/en`, `price_usd`, `is_negotiable`, `accepts_trade_in`, `import_spec`, `plate_city`, `registration_status`, `mileage_km`, `engine_summary`, `paint_status`, `chassis_status`, `airbags_intact`, `flood_free`, `cleanliness_score`, `estimated_fair_price_usd`, `deal_badge`, `description_embedding` (`vector(768)`), `status`, `created_at` |
| `car_photos` | Vehicle gallery | `id`, `listing_id`, `blob_url`, `sort_order`, `is_cover` |
| `voice_sessions` | Multi-turn conversation memory | `id`, `user_id`, `active_filters_json`, `last_intent_summary`, `updated_at` |
| `voice_interactions` | **Private Data Flywheel** | `id`, `session_id`, `transcript_ar`, `parsed_filters_json`, `relaxed_applied`, `result_count`, `clicked_listing_id`, `called_dealer`, `created_at` |
| `voice_listing_drafts` | Dealer Voice-to-List audit & training | `id`, `dealer_user_id`, `transcript_ar`, `ai_extracted_json`, `dealer_final_json`, `published_listing_id`, `created_at` |
| `in_app_messages` | Keeps buyers & dealers inside Sayarty | `id`, `listing_id`, `buyer_id`, `dealer_id`, `message_text`, `created_at` |

---

## 4. Clean Thin-Client REST API Contract (React Native ↔ `.NET` Server)

| Endpoint | Method | Purpose |
| :--- | :--- | :--- |
| `/health` | `GET` | Health probe reporting architecture, service status, and whether server-side `GEMINI_API_KEY` is configured. |
| `/api/v1/voice/search` | `POST` | Accepts audio file (`audioBase64`) or `transcriptText` + optional `sessionId`. Runs Layers 1–4 server-side via `IVoiceSearchUseCase`. |
| `/api/v1/voice/refine` | `POST` | Multi-turn follow-up on an existing `sessionId` (e.g., *"ماكو أرخص شوية؟"*, *"أكو بيها مجال؟"*). |
| `/api/v1/voice/listing-draft` | `POST` | Accepts dealer's 15-sec Iraqi audio → returns auto-filled structured listing draft + instant `CleanlinessScore` & `FairPrice` estimate (`IVoiceListingUseCase`). |
| `/api/v1/listings` | `GET / POST` | Browse ranked listings (`ICarCatalogQueryUseCase`) or publish a confirmed Voice-to-List draft (`IVoiceListingUseCase`). |
| `/api/v1/listings/{id}` | `GET` | Full car detail, specs, cleanliness breakdown, showroom trust badge. |
| `/api/v1/listings/{id}/contact-event` | `POST` | Logs tracked Call / In-App Chat / Share events (proves ROI to showrooms + feeds ranking flywheel). |
| `/api/v1/flywheel/logs` | `GET` | Private Data Flywheel feed (`IFlywheelQueryUseCase`) used to review real Iraqi voice test phrases from Abu Zainab & beta testers. |

---

## 5. Delivery Status & Next Steps
- **Done (Verified & Pushed to GitHub):**
  1. **Clean Architecture + SOLID `.NET 11` Backend (`sayarty/backend/`)** — `Domain`, `Application`, `Infrastructure`, `Api`, and `UnitTests` (0 warnings, **10/10 xUnit tests passing**), plus Azure `Dockerfile` and `deploy-azure.ps1` (`uaenorth`).
  2. **Thin React Native (Expo SDK 58 + TypeScript) Mobile App (`sayarty/mobile/`)** — 4 Arabic RTL screens, real microphone recording (`expo-audio`), phone photo picker (`expo-image-picker`), `eas.json` configured for Android `.apk` & iOS TestFlight (0 TypeScript errors).
- **Next Milestones (Field Test With Abu Zainab in Iraq → Beta → Launch):**
  1. **Local Phone Test:** Run `Sayarty.Api` (`lan-phone-test` profile) + `npx expo start` and test live on your phone via Expo Go.
  2. **Deploy Closed Backend to Azure (`uaenorth`):** Run `backend/deploy-azure.ps1` with server-side `GEMINI_API_KEY` so Abu Zainab has 24/7 low-latency HTTPS access from Iraq.
  3. **Ship App to Abu Zainab:** Build standalone Android `.apk` via `eas build --platform android --profile preview` (or iOS TestFlight / Expo Go preview) and tune Iraqi dialect phrases from `/api/v1/flywheel/logs`.
  4. **Production Persistence Swap (1-Line DI Change):** Swap `InMemoryCarCatalogRepository` → **PostgreSQL + `pgvector`**, `InMemoryVoiceSessionStore` → **Redis**, and add `+964` phone OTP auth + App Attest / Play Integrity before public App Store & Google Play launch.
