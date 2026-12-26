# Sayarty (`سيارتي`) — Step 1: Closed Architecture & Proprietary Iraqi Algorithm Blueprint

**Official Brand:** `سيارتي` (**Sayarty**) — *"احچي بالعراقي، تلكة سيارتك!"*  
**Version:** 1.0 (MVP Blueprint) · **Date:** 26 December 2026  
**Core Strategy:** Thin React Native Mobile Client + **100% Closed Server-Side Iraqi Voice Intelligence & Ranking Engine** (built on **ASP.NET Core / .NET**, ready for future ML sidecar and shared reuse with the Iraq Zero-Paper Government Platform).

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

### Why C# / ASP.NET Core for the Closed MVP Server?
- **Already installed & native strength:** `.NET` SDK is already installed locally, and the team already knows C#, ASP.NET, EF Core, and clean API design.
- **Fast, strongly typed, and closed:** Compiled server binaries keep the Iraqi Ontology, Cleanliness Scorer, and Ranking weights completely server-side and fast (< 150ms database + ranking execution).
- **Clean ML upgrade path:** V1 runs our closed deterministic + statistical Iraqi pricing/scoring engine directly in C#; V2 plugs in **ML.NET** or a private **Python ML sidecar** (LightGBM/XGBoost + fine-tuned Iraqi NLU) without changing a single mobile API!
- **Direct synergy with Government Platform:** The `Sayarty.VoiceCore` library (Iraqi speech → structured JSON + dialect normalizer) swaps only its Domain Pack (`Cars` ↔ `IraqGov`) to power voice-assisted Zero-Paper government transactions later (in a 100% isolated government deployment).

---

## 2. The 5 Closed Algorithmic Layers (Our Defensible Moat)

### Layer 1: Closed Iraqi Automotive Ontology (`Sayarty.Ontology`)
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
| `/api/v1/voice/search` | `POST` | Accepts audio file (or text fallback during testing) + optional `sessionId`. Runs Layers 1–4 server-side. Returns `{ sessionId, transcriptAr, spokenReplyAr, understoodChips, exactMatch, relaxedNote, cars[] }`. |
| `/api/v1/voice/refine` | `POST` | Multi-turn follow-up on an existing `sessionId` (e.g., *"ماكو أرخص شوية؟"*, *"أكو بيها مجال؟"*). |
| `/api/v1/voice/listing-draft` | `POST` | Accepts dealer's 15-sec Iraqi audio → returns auto-filled structured listing draft + instant `CleanlinessScore` & `FairPrice` estimate. |
| `/api/v1/listings` | `GET / POST` | Browse/filter listings or publish a confirmed Voice-to-List draft. |
| `/api/v1/listings/{id}` | `GET` | Full car detail, specs, cleanliness breakdown, showroom trust badge. |
| `/api/v1/listings/{id}/contact-event` | `POST` | Logs tracked Call / In-App Chat open (proves ROI to showrooms + feeds ranking flywheel). |

---

## 5. Next Steps (Week 1–4 Execution)
1. **Scaffold `.NET` Closed Backend (`sayarty/backend/`)** — Implement Layers 1–4 (`Sayarty.Ontology` Iraqi Slang Parser, `CleanlinessScorer`, `FairPriceEngine`, `SayartyRanker`, `MakuBasAkowRelaxer`), ~50–100 realistic Iraqi seed listings, and Swagger + unit tests proving all Iraqi slang (`أكو / ماكو / شدة / ورقة / دفتر / مونيكا / دعامية لدعامية / بيها مجال / مراوس`) parses with 100% precision!
2. **Install Node.js LTS & Scaffold React Native (Expo) App (`sayarty/mobile/`)** — Build the exact 4 clean screens from our approved UI sample connected live to the `.NET` API!
3. **Wire Live Multimodal Iraqi Audio AI** — Connect real microphone recording in Iraqi dialect → live search & 15-second Voice-to-List on your real phone via Expo Go!
