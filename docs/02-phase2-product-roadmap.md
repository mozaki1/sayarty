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

1. **مستشار سيارتي الصادق — Iraqi Fair-Price Verification & VIN / Sonar Sheet Reader *(Top Priority Moat)*:**
   - Buyers snap a photo of a car's **VIN (`رقم الشاصي`)** or **Sonar inspection sheet (`ورقة السونار`)** — or ask by voice: *«هاي التوسان تسوى شدتين ونص لو غالية؟»*
   - Sayarty cross-checks real Iraqi street prices (Baghdad, Erbil, Basra, Mosul, Najaf), paint/airbag/flood deductions, and historical closed listings to reply in Baghdadi:
     > *«خويه سعر السوق ببغداد شدتين و 20 ورقة، المعرض طالب شدتين و 45 — يعني غالية بـ 25 ورقة وبيها صبغ باب، فاصل وياه على شدتين و 15!»*
   - Turns Sayarty into the **Kelley Blue Book of Iraq**, continuously calibrated by real showroom prices and closed deals.
2. **رادار سيارتي الصوتي — Live Voice Demand Radar (2-Sided Network Effect):**
   - When a buyer asks for a car not currently listed, Sayarty offers 1-tap voice alert registration (*«أول ما تنزل هيچ سيارة أنبّهك فوراً»*).
   - Verified showrooms see live aggregated Baghdad buyer demand (*«18 مشتري ببغداد يدورون هسه على توسان 2021 بيضة جوة شدتين ونص»*) — supply follows live buyers.
3. **تقييم صدق المعرض — Verified Showroom Honesty Score:**
   - Post-visit 1-tap buyer confirmation (*«طلعت السيارة نفس الوصف والصبغ؟»*) builds Iraq's first trusted `مطابق للوصف 98%` showroom badge.

---

## 5. Clean Architecture (`.NET 11`) Integration Plan

| Layer | Planned Additions |
|---|---|
| **`Sayarty.Domain`** | `PlateNumberListing` entity, `ListingPromotion` (`BestDeal`, `LatestBoost`, `FeaturedSearch`, `VipPlate`), `PriceVerificationReport`, `BuyerDemandAlert`, extended `ParsedIraqiQuery` flags (`OnlyBestDeals`, `SortByLatest`, `ZeroKmOnly`, `SearchCategory`, `PlateDigitCount`). |
| **`Sayarty.Application`** | `VideoListingUseCase`, `GetShowcaseUseCase`, `VerifyCarPriceUseCase`, `IVideoFrameExtractor` port, `IPlateNumberRepository` port, updated `IraqiDialectParser` + `SayartyRanker` + `IraqiReplyComposer` for Deals / Latest / Numbers voice queries. |
| **`Sayarty.Infrastructure`** | `GeminiVideoListingAnalyzer` (multimodal video+audio → JSON + 8–10 timestamps), `GeminiSonarVinReader`, `FfmpegFrameExtractor`, `LocalOrBlobMediaStorage`, SQLite/Postgres tables for `Promotions`, `PlateNumbers`, and `DemandRadar`. |
| **`Sayarty.Api`** | `GET /api/v1/showcase`, `POST /api/v1/voice/video-listing-draft`, `POST /api/v1/valuation/verify-price`, `GET /api/v1/plates`, `POST /api/v1/promotions/track-click`. |
| **`mobile/`** | Swipeable 3-rail showcase strip on `VoiceHomeScreen`, video picker + 10-photo editor on `SellByVoiceScreen`, raise photo limit from `4` → `10`, VIN/Sonar price-check scanner, optional `▶ شاهد الفيديو` modal on `CarDetailScreen`. |

---

## 6. Sequence of Work (Stay Disciplined!)

1. **Now:** Finish learning the Phase 1 codebase (React Native frontend + `.NET 11` backend).
2. **Pre-Pilot Hardening:** Rotate Gemini API key → Deploy `Sayarty.Api` to Azure Container Apps (`uaenorth`) → Build installable Android `.apk` / iOS TestFlight via EAS for **Abu Zainab's** Baghdad showroom pilot.
3. **Phase 2 Build:** Ship **Voice-Searchable Showcase Rails (Best Deals / Latest / New & VIP Numbers)** + **Showroom Video-to-Listing (8–10 Photo Gallery)**.
4. **Phase 3 Moat:** Ship **Iraqi Fair-Price Verification (VIN / Sonar Reader)** + **Live Voice Demand Radar** + **Showroom Honesty Score**.
