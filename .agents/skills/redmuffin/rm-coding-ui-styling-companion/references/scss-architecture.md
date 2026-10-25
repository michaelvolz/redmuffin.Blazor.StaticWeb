## SCSS Architecture and Build Pipeline

> **Migration notice**: this reference describes the current SCSS pipeline, which is Foundation 6 with dart-sass. The project is moving to daisyUI v5 and Tailwind CSS v4, a CSS-only framework that replaces SCSS entirely; see the `migration-daisyui.md` reference. During the migration, this reference remains the source of truth for existing SCSS code, and new components should use daisyUI classes. After the migration, this reference will be archived.
>
> Research: `docs/research/daisyui-blazor-wasm-integration.md`, `docs/research/daisyui-long-term-ui-styling-evaluation.md`, and `docs/research/scss-foundation-tailwind-daisyui-landscape-2026-05-19.md`

## Design Philosophy

_These principles are portable, and they outlive any specific framework._

### Semantic Class Naming

Classes describe **what something is**, not what it looks like.

| ✅ Good (semantic) | ❌ Bad (presentational) |
| ------------------ | ----------------------- |
| `.callout`         | `.colored-box`          |
| `.button`          | `.blue-rounded-thing`   |
| `.metrics-card`    | `.left-column-widget`   |
| `.cell`            | `.column`               |

A developer who reads the HTML understands the **role** of each element without seeing the rendered output.

### Modifier Pattern

The base class names the component, and modifiers are separate classes that you add alongside it. Never smash the two together.

```html
<!-- ✅ Modifier as separate class -->
<button class="button secondary">Cancel</button>
<div class="callout alert">Error occurred</div>

<!-- ❌ Modifier baked into the name -->
<button class="button-secondary">Cancel</button>
<div class="callout--alert">Error occurred</div>
```

In SCSS, that pattern looks like this:

```scss
.button {
  // base button styles
  &.secondary {
    background: $color-secondary;
  }
  &.alert {
    background: $color-alert;
  }
}
```

### Mobile-First Authoring

Base styles target the smallest screen, and each breakpoint builds **up** from there, never down.

```scss
// ✅ Mobile-first — base is mobile
.cell {
  flex: 1;
}
@media (min-width: 768px) {
  .cell.medium-6 {
    flex: 0 0 50%;
  }
}

// ❌ Desktop-first — wrong direction
.cell {
  flex: 0 0 50%;
}
@media (max-width: 767px) {
  .cell {
    flex: 1;
  }
}
```

### Consistent Spacing Scale

Use rem-based spacing, and never set an arbitrary pixel value. Foundation's scale, in 1rem increments, is the baseline:

| Name         | Size    | Use                       |
| ------------ | ------- | ------------------------- |
| `$space-xs`  | 0.25rem | Tight internal padding    |
| `$space-sm`  | 0.5rem  | Icon padding, inline gaps |
| `$space-md`  | 1rem    | Standard padding/margin   |
| `$space-lg`  | 1.5rem  | Section spacing           |
| `$space-xl`  | 2rem    | Major section separation  |
| `$space-xxl` | 3rem    | Page-level spacing        |

### Single Responsibility

A CSS class does **one thing**. When a class controls both layout and color, split it in two.

```scss
// ✅ Separated concerns
.grid-x {
  display: flex;
} // layout only
.callout.alert {
  color: red;
} // color only

// ❌ Mixed concerns
.alert-box {
  display: flex;
  color: red;
  margin: 1rem;
}
```

## Architecture

### Folder Structure — 4-Folder Pattern

The 7-1 pattern is more structure than a project under 50 partials needs. Use four folders:

```
scss/
├── app.scss                  # Single entry point
├── abstracts/                # Variables, mixins, functions, design tokens
│   ├── _index.scss
│   ├── _variables.scss       # Colors, spacing, breakpoints
│   ├── _mixins.scss          # Reusable @mixin blocks
│   └── _design-tokens.scss   # CSS custom properties (:root)
├── base/                     # Element-level defaults, fonts, reset
│   ├── _index.scss
│   ├── _fonts.scss
│   ├── _reset.scss
│   ├── _typography.scss
│   └── _global.scss
├── components/               # Reusable UI components
│   ├── _index.scss
│   ├── _grid.scss
│   ├── _button.scss
│   ├── _callout.scss
│   ├── _card.scss
│   └── …
└── vendor/                   # Third-party (Foundation core, FA imports)
    ├── _index.scss
    └── _foundation-core.scss # ONLY the Foundation pieces we actually use
```

### Entry Point (`app.scss`)

Order matters. Sass imports each `@use` target once and deduplicates repeated references automatically.

```scss
// 1. Design tokens first (CSS custom properties at :root)
@use "abstracts/index" as *;

// 2. Vendor core (Foundation subset we depend on)
@use "vendor/index" as *;

// 3. Base element styles
@use "base/index" as *;

// 4. Components (depends on base + abstracts)
@use "components/index" as *;
```

### Partial Naming

- A filename starts with `_`, as in `_button.scss`.
- An `_index.scss` in each folder `@forward`s its contents.
- A partial holds one component. When a partial passes 200 lines, split it.

## SCSS Rules

- Never edit compiled CSS directly.
- **Do not use `.razor.css`** for global styles. Use Blazor CSS isolation only for styles that serve one component and are not reusable design system pieces.
- **Use `@use` and `@forward`**, not the deprecated `@import`. The Dart Sass `@import` deprecation is live, so migrate Foundation sources during the extraction described under Foundation Selective Inclusion.
- **CSS custom properties over SCSS variables** for anything that changes at runtime, such as theming or dark mode. Use SCSS variables for build-time constants.
- **Third-party CSS inlining**: use `@import "path/to/file"` without the `.css` extension in `vendor/`, which inlines the third-party CSS into the single compiled output file and removes the extra HTTP requests.

## Build Pipeline

**Compiler**: the `dart-sass` CLI, version 1.99.0 or later. Install it through the system package manager; neither NuGet nor MSBuild is involved.

| Task            | Command                                                                                    |
| --------------- | ------------------------------------------------------------------------------------------ |
| Dev (watch)     | `sass --watch scss:wwwroot/css`                                                            |
| Prod (one-shot) | `sass --style=compressed --no-source-map scss/app.scss:wwwroot/css/app.min.css`            |
| JS minify       | `npx --yes terser wwwroot/js/page-load-timing.js -o wwwroot/js/page-load-timing.min.js -c` |

**Why the CLI, not NuGet**: MSBuild is the wrong tool for SCSS compilation. The `sass` CLI watches files, compiles them on save, and works cleanly with `dotnet watch`, where a CSS change triggers a Blazor hot reload. It needs no manual build step and carries no Windows-only limitation.

**Install**: `sudo pacman -S dart-sass` on Arch, or `winget install Sass.DartSass` on Windows 11.

**Watch integration**: start `sass --watch` once per session and leave it running in the background. `dotnet watch` sees the compiled CSS change and reloads the browser, so active development needs no manual compilation.

Pre-migration rules: write SCSS in `scss/` and never modify compiled CSS. A partial starts with `_` and is included from `app.scss`. Never use a `<table>` for page layout, which belongs to `rm-coding-ui-html`.

## Blazor Integration

### CSS Isolation (`.razor.css`)

Use when all three conditions are met:

1. The styles serve a single component only.
2. No other component shares these styles.
3. The styles never need to be composed or overridden.

```razor
@* Counter.razor *@
<button class="increment-btn">+1</button>
```

```css
/* Counter.razor.css — scoped to this component only */
.increment-btn {
  background: green;
}
```

### Global SCSS (this skill)

Use for:

- Design tokens for colors, spacing, and typography
- Reusable component styles such as button, callout, and grid
- Layout primitives
- Reset and base element styles

### Never Mix

A style lives in **one** place. When a button variant lives in `_button.scss`, do not override it in a `.razor.css` file.

## Foundation Selective Inclusion (Incremental Extraction)

`foundation-everything(true, true)` compiles all ~38 Foundation modules, so include only the modules we use instead.

### Pattern

```scss
// app.scss — NOT foundation-everything()
@use "../lib/foundation-sites/scss/foundation" as foundation;

$global-flexbox: true !global;
$prototype: true !global;

// Only the modules we actually use (10 of ~38)
@include foundation.foundation-global-styles;
@include foundation.foundation-xy-grid-classes;
@include foundation.foundation-typography;
@include foundation.foundation-button;
@include foundation.foundation-button-group;
@include foundation.foundation-callout;
@include foundation.foundation-card;
@include foundation.foundation-breadcrumbs;
@include foundation.foundation-forms;
@include foundation.foundation-prototype-classes;
```

### Gotchas

1. **Mixin names differ from the names in wrapper comments.** Read `lib/foundation-sites/scss/foundation.scss` to find the real `@include foundation-<name>` calls inside `foundation-everything()`, and never trust the comments in a wrapper file.

2. **`@use` rules must precede every other SCSS statement.** Variables and `@include` calls must come after all `@use` directives.

3. **`$global-flexbox: true !global` must be set explicitly** when you bypass `foundation-everything()`. Without it, xy-grid falls back to the legacy float grid classes.

### Result

Compiled CSS fell from 152 KB to 100 KB, a 34% reduction, and no library file was modified.
The audit is recorded in `docs/research/foundation-module-audit-2026-05-14.md`.

Foundation 6 is in maintenance mode: volunteers run it, and its last release was in September 2024. We are extracting the pieces we actually use:

| Foundation Feature | Our Replacement                        | Complexity                      |
| ------------------ | -------------------------------------- | ------------------------------- |
| XY Grid            | CSS Grid in `_grid.scss`               | Low — CSS Grid is more powerful |
| Button             | `_button.scss`                         | Low — 3 variants                |
| Callout            | `_callout.scss`                        | Low — 5 color variants          |
| Card               | `_card.scss`                           | Low — simple container          |
| Visibility classes | CSS `display` utilities or just delete | None — zero production usage    |
| Forms              | CSS defaults                           | None — zero production usage    |
| Helpers            | CSS utilities                          | None — zero production usage    |

**Goal**: delete the entire `lib/foundation-sites/` directory and ship no framework CSS. The target is about 300 lines of SCSS replacing 127 KB of compiled framework CSS.

## Design Tokens (Future Target)

CSS custom properties at the `:root` level form the long-term backbone of the design system:

```scss
// abstracts/_design-tokens.scss
:root {
  // Colors — role-based naming
  --color-brand-black: #1a1a1a;
  --color-brand-burgundy: #800020;
  --color-surface: #ffffff;
  --color-surface-muted: #f5f5f5;
  --color-text: #333333;
  --color-text-muted: #666666;
  --color-accent-good: #0cce6b;
  --color-accent-warning: #ffae42;
  --color-accent-poor: #ff4e42;
  --color-diagnostic: #9e9e9e;

  // Spacing
  --space-md: 1rem;
  --space-lg: 1.5rem;
  --space-xl: 2rem;

  // Typography
  --font-body: "Outfit", sans-serif;
  --font-size-base: 16px;
  --line-height-base: 1.6;
}
```

Name tokens by role: `--color-accent-good` rather than `--color-green`. The name says what the color is for.
