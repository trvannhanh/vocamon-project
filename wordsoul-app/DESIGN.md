# WordSoul Design System Contract (`wordsoul-app`)

Single source of truth for visual tokens, craft constraints, and end-user copy across `wordsoul-app`. Grounded in `src/styles/tokens.css`, `src/styles/pixel.css`, `src/styles/book.css`, and `WordSoulApi/docs/CONTENT_BIBLE.md`.

## 1. Visual Direction
- **Identity**: **Grimoire Book OS + 16-bit Pixel RPG** — a physical 5-chapter field grimoire resting on a wooden/slate desk, adapting cleanly between **Daylight Parchment** (`:root` / `.ws-daylight`) and **Midnight Grimoire** (`.dark` / `.ws-midnight`).
- **Tailwind v4 dark mode**: Always bind `dark:` to the `.dark` class via `@custom-variant dark (&:where(.dark, .dark *));` in `src/index.css`. Never rely on OS media-query defaults.
- **Shape Lock**: Strictly sharp `border-radius: 0` across surfaces, buttons, badges, inputs, and modals. Do not introduce `rounded-lg`, `rounded-xl`, `rounded-2xl`, or `backdrop-blur`.

## 2. Color Tokens & Contrast Rules (WCAG AA ≥ 4.5:1)
Never hardcode `#ffffff`, `#000000`, `bg-slate-950`, or `text-zinc-300` on themed surfaces.

| Role | Daylight Parchment | Midnight Grimoire | Rule |
|---|---|---|---|
| Canvas / Desk (`--ws-desk`) | `#c8b99f` | `#070b16` | Outer viewport frame (`.desk-bg`) |
| Page Ground (`--ws-paper`) | `#fbf7ed` | `#101729` | Primary reading surface |
| Secondary Surface (`--ws-paper-alt`) | `#f3ecda` | `#162038` | Ledger cards, inset headers |
| Recessed Surface (`--ws-paper-back`) | `#ede2cb` | `#17213b` | Tab trays, fore-edge stacks |
| Primary Ink (`--ws-ink`) | `#1e232c` | `#f3ead8` | Body & headings (AAA > 14:1) |
| Muted Ink (`--ws-ink-muted`) | `#5a534a` | `#9aa7bd` | Subtitles & metadata (> 6.4:1) |
| Subdued Ink (`--ws-text-muted`) | `#61584b` | `#8b99b3` | Disabled/secondary hints (≥ 4.5:1) |
| Readable Accent Text (`--ws-brass`) | `#9a4406` | `#fbbf24` | **Always use `--ws-brass` for warm accent text**, NEVER `--ws-amber` (`#f59e0b` fails at 2.01:1 on Daylight) |
| Primary CTA Fill (`--ws-amber`) | `#f59e0b` | `#f59e0b` | Pair exclusively with `--ws-amber-ink` (`#1c1205`), NEVER `#ffffff` |
| Soul Fill (`--ws-soul`) | `#0e7490` | `#22d3ee` | Pair with `--ws-text-on-soul` (auto-flips light/dark) |
| Emerald Fill (`--ws-emerald`) | `#047857` | `#34d399` | Pair with `--ws-text-on-emerald` |
| Crimson Fill (`--ws-crimson`) | `#b91c1c` | `#f87171` | Pair with `--ws-text-on-crimson` |

- **Biome colors**: Use `BIOME_BACKDROPS` in `src/shared/utils/biomeBackdrop.ts` as the single source of truth. Do not duplicate per-page `THEME_COLORS` tables.

## 3. Typography
- **Display / UI headings**: `Chakra Petch` (`--font-pixel`, Vietnamese-complete)
- **Body prose**: `Noto Sans` (`--font-sans`)
- **Bitmap wordmarks / Roman numerals**: `Silkscreen` (`--font-bitmap`, weight 400 only — **never** use for numeric metrics, percentages, decimals, or units like `s`/`%` because bold Silkscreen collapses counters and uppercases `s` into `5`)
- **Numbers, metrics, counters, timers & IPA**: `JetBrains Mono` (`--font-mono`) with `tabular-nums`
- **Mobile inputs**: All text inputs must be `≥ 16px` (`text-base sm:text-sm`) to prevent iOS Safari auto-zoom.

## 4. Iconography, Motion & Accessibility
- **Icons**: Exclusively `src/shared/components/pixel-icons/PixelIcons.tsx`. Do not import `lucide-react` or use OS emojis as interface icons.
- **Focus**: Global `:focus-visible` ring (`2px solid var(--ws-focus-ring)`) is enforced in `src/index.css`. Never strip focus rings with bare `outline-none` / `focus:outline-none`.
- **Touch targets**: Minimum `44×44px` on mobile interactive controls.
- **Motion**: `App.tsx` wraps routes in `<MotionConfig reducedMotion="user">`, and `src/index.css` enforces `@media (prefers-reduced-motion: reduce)`. Avoid `transition-all`; animate specific properties only.
- **Viewport & Z-Index**: Use `100dvh` (`min-h-[100dvh]`), never `h-screen`/`min-h-screen`. Semantic z-index scale: nav `z-30/40`, modals `z-50`, onboarding `z-[60]`, toasts `z-[70]`. Never `z-[9999]`.

## 5. End-User Copy Rules (`CONTENT_BIBLE.md`)
- **Tone**: Concise, calm, direct. Avoid excessive `!`, hollow fantasy clichés, and em-dashes (`—`).
- **Terminology**:
  - Always **`Soulkin`** (not `Pet`, `Vocamon`, or `Vocadex` in end-user copy).
  - Always **`ký khế ước`** / **`bond`** (not `bắt Pet` / `thu phục`).
  - Always **`Thủ Hộ Vùng`** / **`Realm Warden`** and **`Ấn Ký Vùng`** / **`Region Seals`** (never `Hội Quán`, which is reserved for future social groups).
- **Zero Internal Jargon**: Never expose `SM-2`, `FSRS`, `SRS`, `Biome`, `UTC`/`UTC+7`, `policyVersion`, unlock criteria schema versions, `Event #id`, or developer WIP disclaimers to end users.

## 6. Mobile Pocket Grimoire (< 768px)
- **Simultaneous Top/Bottom Vertical 2-Page Spread**: On `< 768px`, `BookSpread` renders both chapter pages simultaneously (Top Page + `MobileHorizontalSpine` stitched horizontal book crease with 3 raised bands & centered crimson silk ribbon + Bottom Page), framed by `MobileForeEdgeHorizontal` stepped paper stacks at top & bottom at **100% full inner width**. `mobileSplit` balances top/bottom proportions (`equal` 50/50 or `top-compact` 45/55).
- **Compacted Mobile Content**: Mobile page headers collapse to single-line bars (hiding subtitles on `< md`), `UserDashboard` compacts `ActivePetWidget` (horizontal diorama strip) and `ProfileCard` (single 4-column stat strip) while hiding redundant jump links, `VocabularySet` hides static map hints, and `Pets` uses a single-row 3-column filter bar + 3-column Soulkin grid so both halves read cleanly together across the horizontal spine.
- **Hanging Bottom Bookmarks & Vertical Chapter Flip**: The 5 chapter tabs (`.mobile-bookmark-ribbon`) hang directly from beneath `.book-cover`; chapter switches run non-blocking 3D `rotateX` leaf flips (`.mobile-flip-up`/`.mobile-flip-down`) + page-flip SFX, disabled under `prefers-reduced-motion: reduce`.
- **Desk Header**: `DeskCornerBar` keeps all controls `44×44px` with zero horizontal overflow down to `375px` width.
