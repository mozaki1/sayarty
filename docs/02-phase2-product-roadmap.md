# سيارتي (Sayarty) — Phase 2 Product & Monetization Roadmap

> Saved while studying the Phase 1 MVP codebase. Every feature below plugs cleanly into the existing **Clean Architecture + SOLID `.NET 11`** backend (`Sayarty.slnx`) and thin **React Native (Expo)** client without breaking Phase 1.

---

## 1. Showroom Video-to-Listing + AI-Curated 8–10 Photo Gallery

### Why this is a killer feature in Iraq
Baghdad, Erbil, and Basra showrooms already record 20–45 second walkaround videos in Iraqi Arabic for Facebook Reels and TikTok. Typing forms and uploading separate photos is the #1 reason dealers hate listing apps.

> **Legal & Trust Boundary:** We never scrape Facebook or third-party platforms. Dealers upload **their own** video directly from their phone gallery (or later sync **their own** Facebook Page via official Meta Graph API OAuth / forward to Sayarty's official WhatsApp Business bot).

### End-to-End Flow
1. **1-Tap Video Upload (Tab 3 — `بيع بصوتك`):** Dealer picks the walkaround video they already shot for Reels/TikTok.
2. **Single-Call Multimodal Gemini Analysis (`gemini-flash-latest`):**
   - **Listens to Iraqi speech:** Extracts Make, Model, Year, Price (`شدة` / `دفتر` / `ورقة`), Paint status (`بدون صبغ`, `صبغ قطعتين`, `تعديل بارد`), Plate governorate, Mileage, Import spec (`وارد خليجي` / `أمريكي`), Negotiable/Trade-in.
   - **Watches the video frames:** Detects exterior color, interior trim, sunroof/panorama, screen, and wheels — even details not spoken aloud.
   - **Picks 8–10 sharpest timestamps:** Returns clean, centered, non-blurry frame timestamps for:
     1. `أمامي` (Front)
     2. `الجانب الأيمن` (Right side)
     3. `الجانب الأيسر` (Left side)
     4. `خلفي` (Rear)
     5. `المقصورة` (Cockpit / Screen)
     6. `العداد` (Odometer km — major trust factor in Iraq)
     7. `المقاعد والبانوراما` (Rear seats / Sunroof)
     8. `الشنطة / المحرك / الويل` (Trunk / Engine bay / Wheels)
3. **Fast Media Pipeline:**
   - Extract those 8–10 frames via `FFmpeg` on `Sayarty.Api` (or on-device preview).
   - Compress each to **800px HD (`~50 KB` JPEG)** + **320px card thumbnail (`~12 KB` JPEG)** so a 10-photo gallery is only `~500 KB` total on Iraqi 4G.
   - Store `.jpg` files on disk / Azure Blob Storage + CDN (short URLs in SQLite/Postgres instead of raw base64 blobs).
4. **Dealer Review & Publish:** Dealer previews extracted specs + 8–10 photo slots (can swap/delete any frame) → taps **نشر (Publish)** → live in 10 seconds.
5. **Buyer Experience (`CarDetailScreen`):** Already supports dynamic N-photo horizontal scrolling, `1 / 10` counter, `Image.prefetch()`, and full-screen Lightbox zoom. Optionally add a **`▶ شاهد فيديو المعرض`** button to play the compressed walkaround clip.

---

## 2. Advertising & Showcase Rails (Monetization + Daily Habit)

Place a sleek, swipeable horizontal showcase strip **below the Mic** on `VoiceHomeScreen` (so the Voice-First identity stays clean), plus 1 contextual **`مميّز · إعلان`** card at the top of `ResultsScreen`:

| Showcase Rail | Arabic Label | Monetization Model | Buyer Value |
|---|---|---|---|
| **Best Deals** | **🔥 لقطات اليوم** | \$10–\$25/day featured pin | Verified by `FairPriceEngine` as genuinely below market (`لقطة`) |
| **Latest Arrivals** | **🆕 وصلت حديثاً** | \$3–\$5 bump-to-top boost | Fresh 24–48h showroom stock — builds a daily browsing habit |
| **VIP & New Numbers** | **🔢 أرقام مميزة / جديدة** | \$20–\$50 featured listing | Iraqi VIP license plates (`بغداد 777`, `أربيل 5050`) + brand-new 0-km (`أصفار / زيرو`) |

### Golden Trust Rule
- Always mark paid slots transparently with a clean **`إعلان · مميّز`** badge.
- **Never** let a paid ad distort Sayarty's AI honesty (never hide paint damage, airbag deployment, or flood flags).

---

## 3. 100% Voice-Searchable Deals, Latest & Numbers

Every showcase category must work **both** by tapping on the Home screen **and** naturally by speaking in Iraqi Arabic:

| Buyer Speaks in Iraqi Arabic | Detected Intent | Engine Behavior |
|---|---|---|
| *"شكو لقطات اليوم؟"* / *"طلع لي أفضل صفقة"* / *"أكو عروض رخيصة؟"* | `OnlyBestDeals = true` | Filters `DealBadgeKey == "loqta"` + active `BestDeal` promos, ranked by highest verified savings vs `FairPriceEngine`. |
| *"شكو سيارات نازلة جديد؟"* / *"طلع لي أحدث السيارات"* | `SortByLatest = true` | Orders by `ListedAtUtc DESC` (last 24–72h first) with Baghdadi summary of newest arrivals. |
| *"أكو أرقام بغداد مميزة؟"* / *"شوفني رقم أربيل ثلاثي جوه 50 ورقة"* | `SearchCategory = PlateNumbers` | Queries `PlateNumberListing` by governorate, digit count (`ثنائي/ثلاثي/رباعي/خماسي`), pattern (`مكرر/متسلسل`), and price in `ورقة/شدة`. |
| *"أكو سيارات أصفار زيرو جديدة؟"* | `ZeroKmOnly = true` | Filters brand-new 0-km (`MileageKm == 0`) / newest model year inventory. |

---

## 4. Phase 3 — Uncopyable Iraqi Moats (What Competitors Cannot Clone)

### 4.1 مستشار سيارتي الصادق — Iraqi Fair-Price Verification & US Import VIN / Sonar Reader *(Top Priority Moat)*
- **The #1 Fear in Iraq:** Hidden American salvage/flood/airbag/odometer fraud (`وارد أمريكي / سونار / رقم الشاصي`) and overpaying by 20–30 Waraqa.
- **Buyer Experience:** Buyer snaps a photo of the **17-digit VIN (`رقم الشاصي`)** or **Sonar inspection sheet (`ورقة السونار`)** — or asks by voice: *«هاي التوسان تسوى شدتين ونص لو غالية؟»*
- **3-Stage Iraqi Price Truth Engine (behind `IFairPriceEngine`):**
  1. **Stage 1 (Day 1 — Already Built!):** `FairPriceEngine` + `CleanlinessScorer` baseline table calibrated monthly with Abu Zainab & trusted Al-Bayaa dealers for the top 30 Iraqi models (~80% of Baghdad volume).
  2. **Stage 2 (US Import Fraud Killer — Legitimate VIN APIs):**
     | API | Coverage | Pricing | Role in Sayarty |
     |---|---|---|---|
     | **NHTSA vPIC API** *(US Gov)* | Factory Make, Model, Year, Trim, Engine, Cylinders, Recalls | **100% FREE** (no key) | Day-1 free verification of year/engine/trim (`DecodeVinValues/{vin}?format=json`) |
     | **ClearVin API** | Official **NMVTIS** salvage/flood/rebuilt titles **+ real US Auction Crash Photos** + odometer & theft | Free sandbox; paid B2B API / bulk plans | #1 Iraq killer feature — reveals real US crash photos + flood/airbag damage |
     | **VinAudit API** | Official **NMVTIS** salvage/flood/total-loss, mileage rollback check, theft, US market value | Free eval (~100 calls); from ~\$100/mo | Budget-friendly NMVTIS history adapter |
     | **VehicleDatabases / Auto.dev** | Modular VIN decode, auction history, US market valuation & repair estimates | Sandbox / 1,000 free calls/mo; from ~\$100–\$249/mo | Optional US valuation & repair cost layer |
     - **Profit & Cost Strategy (Pay-Once, Cache-Forever):** Store every fetched VIN in a `VinReports` DB table so repeat lookups cost **\$0**. Charge buyers **\$2–\$3** per full VIN + Baghdadi Fair-Price report (vs. \$5–\$10 at local shops) or bundle into Showroom Pro!
  3. **Stage 3 (Month 3+ — Uncopyable Baghdad Comps):** Compute live **Baghdad/Erbil comparable medians** from 500+ active listings + anonymous dealer closing prices (`خصم الفصال` 3%–7%) → turns Sayarty into the **Kelley Blue Book of Iraq**, speaking an honest fair range + negotiation advice in Baghdadi:
     > *«خويه سعر السوق ببغداد شدتين و 20 ورقة، المعرض طالب شدتين و 45 — يعني غالية بـ 25 ورقة وبيها صبغ باب، فاصل وياه على شدتين و 15!»*

### 4.2 شوفني سيارتك لايف — Live Video Car Viewing & Live AI Camera
- **Version 1 — Buyer ↔ Showroom Live Video Viewing (WebRTC via LiveKit / Agora, ~1¢/min):** Verified showrooms get a **«📹 شوف السيارة لايف»** button on `CarDetailScreen` for a 2-minute live walkthrough (engine start, odometer, AC, paint) — solves cross-governorate trust (Basra/Najaf/Erbil ↔ Baghdad) and kills fake/bait listings.
- **Version 2 — Live AI Camera Car Expert (Gemini Live API):** Buyer or seller walks around any car live while Sayarty watches through the camera and speaks back in Baghdadi — capped at 60–90s free buyer checks/day (unlimited for paid dealers) to control streaming token cost.

### 4.3 رادار سيارتي الصوتي & تقييم صدق المعرض
- **Live Voice Demand Radar:** When a car isn't in stock, Sayarty registers a 1-tap voice alert and shows verified showrooms live Baghdad buyer demand (*«18 مشتري ببغداد يدورون هسه على توسان 2021 بيضة جوة شدتين ونص»*) — supply follows live buyers.
- **Verified Showroom Honesty Score:** Post-visit 1-tap buyer feedback (*«طلعت السيارة نفس الوصف والصبغ؟»*) builds Iraq's first trusted `مطابق للوصف 98%` showroom badge.

---

## 5. Clean Architecture (`.NET 11`) Integration Plan

| Layer | Planned Additions |
|---|---|
| **`Sayarty.Domain`** | `PlateNumberListing`, `ListingPromotion` (`BestDeal`, `LatestBoost`, `FeaturedSearch`, `VipPlate`), `VinReport`, `PriceVerificationReport`, `BuyerDemandAlert`, extended `ParsedIraqiQuery` flags (`OnlyBestDeals`, `SortByLatest`, `ZeroKmOnly`, `SearchCategory`, `PlateDigitCount`). |
| **`Sayarty.Application`** | `VideoListingUseCase`, `GetShowcaseUseCase`, `VerifyCarPriceUseCase`, `IVinHistoryProvider` port, `IVideoFrameExtractor` port, `IPlateNumberRepository` port, updated `IraqiDialectParser` + `SayartyRanker` + `IraqiReplyComposer` for Deals / Latest / Numbers voice queries. |
| **`Sayarty.Infrastructure`** | `NhtsaVinProvider` (free), `ClearVinProvider` / `VinAuditProvider` (NMVTIS + auction photos), `SqliteVinReportCache`, `GeminiVideoListingAnalyzer` (video+audio → JSON + 8–10 timestamps), `GeminiSonarVinReader`, `FfmpegFrameExtractor`, `LocalOrBlobMediaStorage`, SQLite/Postgres tables for `Promotions`, `PlateNumbers`, `VinReports`, and `DemandRadar`. |
| **`Sayarty.Api`** | `GET /api/v1/showcase`, `POST /api/v1/voice/video-listing-draft`, `POST /api/v1/valuation/verify-price`, `GET /api/v1/vin/{vin}`, `GET /api/v1/plates`, `POST /api/v1/promotions/track-click`. |
| **`mobile/`** | Swipeable 3-rail showcase strip on `VoiceHomeScreen`, video picker + 10-photo editor on `SellByVoiceScreen`, raise photo limit from `4` → `10`, VIN/Sonar price-check scanner, optional `▶ شاهد الفيديو` & `📹 شوف السيارة لايف` buttons on `CarDetailScreen`. |

---

## 6. Sequence of Work (Stay Disciplined!)

1. **Now:** Finish learning the Phase 1 codebase (React Native frontend + `.NET 11` backend).
2. **Pre-Pilot Hardening:** Rotate Gemini API key → Deploy `Sayarty.Api` to Azure Container Apps (`uaenorth`) → Build installable Android `.apk` / iOS TestFlight via EAS for **Abu Zainab's** Baghdad showroom pilot.
3. **Phase 2 Build:** Ship **Voice-Searchable Showcase Rails (Best Deals / Latest / New & VIP Numbers)** + **Showroom Video-to-Listing (8–10 Photo Gallery)** + **Free NHTSA VIN Decode**.
4. **Phase 3 Moat:** Ship **Iraqi Fair-Price Verification (ClearVin/VinAudit + Cached `VinReports` + Baghdad Comps)** + **Live Showroom Video / AI Camera** + **Live Voice Demand Radar & Honesty Score**.
