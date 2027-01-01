# سيارتي (Sayarty) — Voice Search & Baghdadi Iraqi Accent Guide

> Complete end-to-end study reference tracing a single Iraqi voice query from the React Native Mic button through the closed `.NET 11` Clean Architecture backend and back to hands-free Baghdadi speech playback.

---

## End-to-End Execution Trail (Start → Finish)

```text
[1] VoiceHomeScreen.tsx  (User taps Mic -> stopIraqiSpeech + unlockWebAudio)
         │
[2] useVoiceRecorder.ts  (Records WebM/MP4 -> VAD auto-stops after 950ms silence -> base64)
         │
[3] App.tsx -> sayartyApi.ts  (POST /api/v1/voice/search with deferTts: true)
         │
[4] VoiceEndpoints.cs    (.NET 11 Minimal API -> injects IVoiceSearchUseCase)
         │
[5] VoiceSearchUseCase.cs -> GeminiIraqiBrain.cs
         │   (1-call multimodal: Audio + 21 SQLite cars + last 10 turns -> Transcript + JSON, ~2.5s)
         │
[6] IraqiDialectParser + SayartyRanker + IraqiReplyComposer (< 5ms deterministic C#)
         │   (Shadda/Waraqa math, CleanlinessScore, FairPriceEngine, smart relaxation, Baghdadi script)
         │
[7] App.tsx -> ResultsScreen.tsx  (Cars + Arabic transcript + chips render immediately at ~3.3s!)
         │
[8] App.tsx (playDeferredIraqiVoice) -> POST /api/v1/voice/speak -> GeminiIraqiTtsProvider.cs
         │   (gemini-3.8-flash-lite-tts + Baghdadi phonetics + PCM16->WAV)
         │
[9] iraqiSpeaker.ts -> ResultsScreen.tsx  (Plays Baghdadi WAV -> 250ms pause -> auto-opens Mic!)
```

---

## Part 1 — How Sayarty's Voice Search Works (7 Points)

1. **Hands-Free Recording + Auto-Silence (VAD):**
   - `mobile/src/hooks/useVoiceRecorder.ts` records audio (`audio/webm` via `MediaRecorder` on Web, `audio/mp4` via `expo-audio` on iOS/Android).
   - Every `100ms`, a Web Audio `AnalyserNode` checks microphone volume (`rms > 0.022`). Once you speak and pause for **`950ms`**, recording stops automatically, encodes the audio to `base64`, and triggers `onAutoStop`.
2. **Single-Call Multimodal AI Brain (`~2.5s`, saves `~3.2s`):**
   - Instead of calling a separate Speech-to-Text service and then a separate LLM, `backend/src/Sayarty.Infrastructure/VoiceAi/GeminiIraqiBrain.cs` sends **raw Iraqi audio + the real 21-car SQLite catalog + your last 10 conversation turns** in **ONE call** to `gemini-flash-latest` (`thinkingConfig: { thinkingBudget: 0 }`).
   - Returns the Arabic transcript, intent (`search`, `qa`, `list_all`, `clarify`, `thanks_goodbye`), and compact JSON filters in one round-trip.
3. **Closed Iraqi Dialect & Currency Parser (Zero AI Math Hallucinations):**
   - `backend/src/Sayarty.Application/Ontology/IraqiDialectParser.cs` verifies Iraqi automotive slang and exact currency math deterministically in C#:
     - **Slang:** `أكو / ماكو`, `مونيكا` (Land Cruiser), `أوباما` (Chrysler 300), `شلعة وسرعة توب` (V8/V6/GT performance).
     - **Currency:** `شدة` / `دفتر` = \$10,000, `ورقة` = \$100, `شدتين ونص` = \$25,000.
4. **Conversation Memory & Follow-Up Merging:**
   - `backend/src/Sayarty.Application/UseCases/VoiceSearchUseCase.cs` stores your active `ParsedIraqiQuery` and last 10 chat turns per `sessionId`.
   - Follow-ups (*«ماكو أرخص شوية؟»*, *«بيها صبغ؟»*, *«اي والله»*, *«ممتاز يعطيك الف عافيه»*) seamlessly refine filters, answer direct car Q&A, or end hands-free listening politely.
5. **Deterministic 5-Factor Ranking + Smart Relaxation (`< 5ms`):**
   - `backend/src/Sayarty.Application/Algorithms/SayartyRanker.cs` ranks **only real SQLite listings** using `CleanlinessScore`, `FairPriceEngine` (`لقطة` deal badge), and buyer criteria.
   - Protects buyers from flooded/salvage cars during *«أرخص شوية»* refinement and gracefully falls back with *«ماكو ... بس أكو ...»* instead of an empty screen.
6. **Instant Cars via `deferTts: true` (`~3.3s` to results):**
   - `mobile/App.tsx` (`handleVoiceSearch` / `handleRefine`) sends `deferTts: true` so `/api/v1/voice/search` returns the transcript, Baghdadi reply text, and matching cars immediately without blocking on audio generation.
   - `playDeferredIraqiVoice` then fetches audio in the background using a race-condition counter (`ttsGenerationRef`) so older requests are automatically discarded if the user interrupts.
7. **100% Closed Server-Side Moats & Reliability:**
   - All AI keys stay strictly in `.NET` User Secrets / Azure (never shipped in the mobile bundle).
   - `DependencyInjection.cs` uses named `IHttpClientFactory` (`"GeminiApi"`) with `45s` idle timeout + 1-time transient retry to prevent stale socket errors after laptop sleep.
   - Every turn logs into SQLite's Flywheel table for real Iraqi demand analytics.

---

## Part 2 — How We Create the Authentic Baghdadi Iraqi Accent (6 Points)

1. **Colloquial Iraqi Script (Never Formal Fusha!):**
   - `backend/src/Sayarty.Application/Algorithms/IraqiReplyComposer.cs` and `GeminiIraqiBrain.cs` compose replies in natural Baghdadi street wording (*«إي أكو وتدلل»*, *«خويه»*, *«لكيتلك»*, *«شدتين و 15 ورقة»*) instead of stiff news-anchor Arabic.
2. **Baghdadi Phonetic Pre-Processor (`PrepareBaghdadiScript`):**
   - Inside `backend/src/Sayarty.Infrastructure/VoiceAi/GeminiIraqiTtsProvider.cs`, words and numbers are normalized right before synthesis so the voice nails true Iraqi **`گ` (hard G)** and spoken years/prices:
     - `لكيتلك` → `لگيتلك`, `كولّي` → `گولّي`, `لقطة` → `لگطة`, `وهذي` → `وهاي`
     - `2021` → `ألفين وواحد وعشرين`, `5 شدات` → `خمس شدات`
3. **Silent Accent Stage Direction (`[...]` Tag — Zero Spoken English!):**
   - `GeminiIraqiTtsProvider.cs` sends:
     ```text
     [warm casual Baghdadi Iraqi Arabic street accent] {spokenBaghdadi}
     ```
     to **`gemini-3.8-flash-lite-tts`** (voice: `Charon`). The `[...]` tag controls accent and warmth silently without reading any English aloud.
4. **Raw PCM16 → Standard WAV Packaging:**
   - Gemini TTS returns raw `24 kHz` mono 16-bit PCM; `WrapPcm16MonoAsWav` prepends a standard 44-byte `RIFF/WAVE` header so Chrome, iOS, and Android all decode it natively.
5. **Unblocked Audio Playback + 0ms Replay Cache:**
   - `mobile/src/utils/iraqiSpeaker.ts` unlocks Chrome's singleton Web Audio `AudioContext` synchronously inside tap handlers (eliminating browser autoplay blocks) and resets loudspeaker mode (`allowsRecording: false`) on iOS/Android via `expo-audio`.
   - `App.tsx` saves the returned WAV onto the assistant bubble in `conversation` so tapping **🔊 اسمع بالعراقي** replays in `0ms` without calling Gemini again.
6. **Hands-Free Conversation Loop + Polite Stop:**
   - When playback ends, `iraqiSpeaker.ts` fires `onFinished` → `App.tsx` waits `250ms` (echo decay) and increments `autoListenNonce` → `ResultsScreen.tsx` auto-opens the mic for your next follow-up.
   - When the user says goodbye (*«ممتاز يعطيك الف عافيه»*), the backend returns `shouldAutoListen: false`, cleanly stopping the auto-mic loop.

---

## Part 3 — Full-Stack Debugging Cheatsheet (TypeScript → C#)

1. **Backend C# Breakpoints (Visual Studio 2026):**
   - Open `backend/Sayarty.slnx` → Set `Sayarty.Api` as Startup Project → Profile `http` or `lan-phone-test` → Press **F5**.
   - Recommended breakpoints:
     - `VoiceEndpoints.cs` (`await useCase.SearchAsync(req, ct)`)
     - `VoiceSearchUseCase.cs` (`conversationBrain.UnderstandTurnAsync(...)` & `ranker.Rank(...)`)
     - `GeminiIraqiBrain.cs` (`UnderstandTurnAsync`)
2. **Frontend TypeScript Breakpoints (Chrome DevTools):**
   - Open `http://localhost:8081` → Press **F12** → **Sources** tab → **Ctrl+P** → open `App.tsx`.
   - Set breakpoints on `handleVoiceSearch` (right before `sayartyApi.voiceSearch(...)` and right after on `setSearchResult(res)`).
   - **Tip:** Use the text box or tap one of the 3 Iraqi example prompts to step through the full TS → HTTP → C# → TS round-trip without racing the microphone!
