# React Native (Expo) Crash Course — For Blazor, Angular & .NET MVC Developers

Welcome to **React Native** for **سيارتي (Sayarty)**!  
If you already know **Blazor**, **Angular**, and **ASP.NET MVC**, you already know **80% of React Native**. React is actually *simpler* than Angular—no `NgModule`, no complex DI decorators, and no two-way magic surprises.

---

## 1. Mental Model Translation (Blazor / Angular → React Native)

| Concept | Blazor / ASP.NET MVC | Angular | React Native (TypeScript + Expo) |
| :--- | :--- | :--- | :--- |
| **UI Component** | `CarCard.razor` | `@Component` class + HTML | A plain TypeScript function returning JSX (`CarCard.tsx`) |
| **Markup** | HTML (`<div>`, `<p>`, `<button>`) | HTML | Native primitives (`<View>`, `<Text>`, `<Pressable>`) |
| **Input Parameters** | `[Parameter] public CarDto Car { get; set; }` | `@Input() car: CarDto` | Function arguments (`props: { car: CarDto }`) |
| **Events / Callbacks** | `EventCallback<string> OnSelect` | `@Output() select = new EventEmitter()` | Callback prop (`onSelect: (id: string) => void`) |
| **Component State** | Private field + `StateHasChanged()` | Class property | `const [loading, setLoading] = useState(false);` |
| **Lifecycle (`OnInitializedAsync`)** | `OnInitializedAsync()` | `ngOnInit()` | `useEffect(() => { ... }, [])` |
| **Routing / Pages** | `@page "/car/{id}"` | `RouterModule` routes | File-based **Expo Router** (`app/car/[id].tsx`) |
| **Styling** | CSS / MudBlazor | SCSS / Material | `StyleSheet.create(...)` (Flexbox by default!) or NativeWind |
| **HTTP Calls** | `HttpClient.GetFromJsonAsync<T>()` | `HttpClient.get<T>()` | `fetch(...)` / `axios` + `TanStack Query` |
| **Project / Packages** | `.csproj` + NuGet | `package.json` + npm | `package.json` + npm / `npx expo` |

---

## 2. The 5 Golden Rules of React Native (Learn These First!)

### Rule 1: No HTML Tags — Use Native Building Blocks
React Native renders **real iOS & Android native views**, not a browser DOM:
- `<div>` → `<View>`
- `<p>` / `<span>` / `<h1>` → `<Text>` *(**Important:** ALL text must live inside `<Text>`—putting raw text inside `<View>` throws an error!)*
- `<button>` → `<Pressable onPress={...}>`
- `<input>` → `<TextInput>`
- `<img>` → `<Image source={{ uri: '...' }} />`
- Long scrollable lists (`@foreach`) → `<FlatList data={cars} renderItem={...} />` *(recycles memory smoothly on budget Android phones!)*

### Rule 2: Flexbox Is Always On (Vertical by Default!)
Unlike CSS on the web (where `flex-direction` defaults to `row`), in React Native every `<View>` is **already `display: flex`** with **`flexDirection: 'column'`** by default.
- Stack top-to-bottom: default (`column`)
- Place side-by-side: `flexDirection: 'row'`

### Rule 3: State Changes Automatically Re-Render (`useState`)
In Blazor, you mutate a variable and Blazor re-renders. In React, you **never** mutate state directly—you call its setter function:

```tsx
// Blazor equivalent:
// private bool isListening = false;
// void Toggle() { isListening = !isListening; StateHasChanged(); }

// React Native equivalent:
import { useState } from 'react';
import { Pressable, Text } from 'react-native';

export function MicButton() {
  const [isListening, setIsListening] = useState(false);

  return (
    <Pressable onPress={() => setIsListening(!isListening)}>
      <Text>{isListening ? 'أسمعك...' : 'اسأل سيارتي بصوتك'}</Text>
    </Pressable>
  );
}
```

### Rule 4: `useEffect` = `OnInitializedAsync` / `ngOnInit`
Whenever you need to fetch data from our closed `.NET` API when a screen opens (or when a filter changes):

```tsx
import { useEffect, useState } from 'react';

export function CarResultsScreen() {
  const [cars, setCars] = useState<CarDto[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    // Runs once when screen mounts (because of empty [] at the end)
    fetch('https://api.sayarty.iq/v1/cars')
      .then((res) => res.json())
      .then((data) => setCars(data))
      .finally(() => setLoading(false));
  }, []); // <-- [] = run once on load; [query] = re-run whenever `query` changes!
}
```

### Rule 5: Reusable Component = Pure Function With Typed Props
Just like a Blazor `.razor` component with `[Parameter]`:

```tsx
import { View, Text, Pressable, StyleSheet } from 'react-native';

type CarCardProps = {
  title: string;
  priceUsd: number;
  priceIraqi: string;
  onPress: () => void;
};

export function CarCard({ title, priceUsd, priceIraqi, onPress }: CarCardProps) {
  return (
    <Pressable style={styles.card} onPress={onPress}>
      <Text style={styles.title}>{title}</Text>
      <Text style={styles.price}>${priceUsd.toLocaleString()} · {priceIraqi}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: { backgroundColor: '#fff', padding: 16, borderRadius: 16, marginBottom: 12 },
  title: { fontSize: 16, fontWeight: '700' },
  price: { fontSize: 14, color: '#0f766e', marginTop: 4 },
});
```

---

## 3. Navigation in Expo (Feels Just Like Blazor `@page`!)

With **Expo Router**, your folder structure *is* your navigation—zero manual route tables:

```text
app/
  _layout.tsx          ← Root shell (Arabic RTL, theme, auth)
  (tabs)/
    _layout.tsx        ← Bottom 3-tab bar (Voice | Cars | Sell)
    index.tsx          ← Tab 1: Voice Home ("اسأل سيارتي")
    cars.tsx           ← Tab 2: Search Results
    sell.tsx           ← Tab 3: 15-Second Voice-to-List
  car/[id].tsx         ← Car Details screen (navigated via router.push('/car/car-1'))
```

Navigating between screens is one line:
```tsx
import { useRouter } from 'expo-router';
const router = useRouter();
router.push(`/car/${car.id}`);
```

---

## 4. Arabic RTL in React Native (Important for Iraq!)

React Native has native right-to-left layout built into `I18nManager`:
```tsx
import { I18nManager } from 'react-native';

// Force Arabic RTL for Iraq-first launch
if (!I18nManager.isRTL) {
  I18nManager.allowRTL(true);
  I18nManager.forceRTL(true);
}
```
- Use `marginStart` / `marginEnd` and `paddingStart` / `paddingEnd` instead of `Left` / `Right`, so every layout automatically mirrors cleanly between **العربية (RTL)** and **English (LTR)**!

---

## 5. How Expo Works on Your Real Phone (Zero Pain Setup)

With **Expo**, you don't even need Xcode or a heavy Android emulator on Day 1:
1. Install **Node.js LTS** on your Windows PC.
2. Install the free **Expo Go** app on your own iPhone or Android phone.
3. Run `npx expo start` in your terminal → scan the QR code with your phone camera.
4. Every time we save a `.tsx` file on Windows, **your real phone updates in under 1 second**—with real microphone recording and camera access!

---

## 6. The Thin-Client Rule for Sayarty (`سيارتي`)
Remember our IP protection rule:
- **React Native (`mobile/`)**: ONLY renders screens, records voice audio, captures photos, and sends HTTPS calls to our API. **Zero AI keys, zero Iraqi ontology, zero ranking weights!**
- **Closed Server (`backend/`)**: Written in **C# / ASP.NET Core** (your home turf!)—runs the entire closed Iraqi Voice AI, Slang Parser, Cleanliness Scorer, Fair-Price Engine, and Ranking Algorithm.
