## Target Migration: daisyUI v5 + Tailwind CSS v4

Foundation 6 is in maintenance mode and has no future path; the research docs cover why. The migration target is **daisyUI v5 + Tailwind CSS v4**.

- **Why daisyUI**: it supplies semantic, CSS-only component classes such as `btn`, `card`, `alert`, and `modal`, with more than 55 components, more than 30 built-in themes, no JavaScript, and the MIT license.
- **Why Tailwind v4**: it supplies utility classes for layout, spacing, and typography, purges unused classes so that only the used ones ship, compiles with a fast Rust compiler, and ships as a standalone CLI that needs no Node.js.
- **Relationship**: daisyUI is a Tailwind CSS plugin, so it runs inside the Tailwind compiler at build time. The full dependency analysis is in `docs/research/daisyui-blazor-wasm-integration.md` §1.

### Dev Workflow (Post-Migration)

**Development**: the CDN scripts give instant CSS feedback, with no watchers and no build step.

```html
<!-- wwwroot/index.html — conditional dev-only CDN loading -->
<script src="_framework/blazor.webassembly.js"></script>
<script>
  if (window.location.hostname === "localhost") {
    var link = document.createElement("link");
    link.rel = "stylesheet";
    link.href = "https://cdn.jsdelivr.net/npm/daisyui@5";
    document.head.appendChild(link);
    var s = document.createElement("script");
    s.src = "https://cdn.jsdelivr.net/npm/@tailwindcss/browser@4";
    document.head.appendChild(s);
  }
</script>
```

- The daisyUI CDN serves static CSS with all 55+ component classes, at about 51 KB compressed.
- The Tailwind CDN generates utility classes from the DOM as it changes. It adds 67 KB of JavaScript and 150-300ms of render-blocking on the initial load, which matters only in development and is irrelevant on localhost.
- A MutationObserver detects new class names from hot-reloaded components, so the CSS updates instantly.

**Production**: the site serves precompiled static CSS, which you generate once with the Tailwind CLI.

```bash
./tools/tailwindcss/tailwindcss -i wwwroot/css/input.css -o wwwroot/css/output.css --minify
```

- `output.css` is committed to the repository, as `app.min.css` is today.
- An MSBuild safety net runs on `dotnet publish` in Release builds only, and it catches a recompile that someone forgot.
- The result is about 10-15 KB gzipped, with no JavaScript and no CDN dependency.

The full workflow is in `docs/research/daisyui-blazor-wasm-integration.md` §2.1.

### daisyUI Component Class Mapping (Foundation → daisyUI)

| Foundation                               | daisyUI                                 | Notes                                           |
| ---------------------------------------- | --------------------------------------- | ----------------------------------------------- |
| `button`                                 | `btn`                                   | Same color modifiers: primary, secondary, error |
| `button-group`                           | `join` + `btn join-item`                | Different pattern, equivalent result            |
| `callout`                                | `alert`                                 | `callout.alert` → `alert alert-error`           |
| `card` / `card-divider` / `card-section` | `card` / `card-title` / `card-body`     | Structural difference in title location         |
| `grid-x grid-padding-x` / `cell`         | `grid grid-cols-N gap-4` / `col-span-N` | CSS Grid replaces XY-Grid                       |
| `breadcrumbs`                            | `breadcrumbs`                           | Direct equivalent                               |
| `input-group`                            | `join` + `input join-item`              | Different pattern                               |

The full component mapping is in `docs/research/scss-foundation-tailwind-daisyui-landscape-2026-05-19.md` §3.

### Migration Strategy: Gradual Coexistence

**Do not big-bang.** Foundation and daisyUI use different CSS class names, so their selectors do not collide, and both can coexist in the same project during the migration.

**Load order during migration:**

```html
<!-- daisyUI first, Foundation second (wins reset conflicts) -->
<link href="css/output.css" rel="stylesheet" />
<link href="css/app.min.css" rel="stylesheet" />
```

Foundation loads second, so its CSS reset wins any conflict with Tailwind Preflight, and components that use Foundation classes keep rendering correctly.

**Grid vocabulary decision:** use Tailwind's `grid grid-cols-3 gap-4` syntax. Foundation's `grid-x cell medium-6` reads better, but the Tailwind grid classes appear throughout LLM training data, and every major LLM writes them with about 95% accuracy or better. A custom grid vocabulary would have no training data, so every LLM-generated layout would need a manual translation.

**Migration rules:**

1. **Use Foundation classes on unmigrated pages and daisyUI classes on migrated pages.** That is the whole rule.
2. **Migrate a whole layout context at once.** Foundation `grid-x` and Tailwind `grid` cannot compose inside one DOM tree.
3. **Migrate card components as complete units.** Both frameworks use `.card`, but their internals differ: `card-divider` against `card-title`.
4. **Start with the pages that use Foundation least**: Icons.razor → Redirect.razor → Counter.razor → CallApiExample.razor → NavMenu.razor → Articles.razor → Videos.razor → FoundationExamples.razor → CacheReset.razor → LocalStorageDebug.razor.

**At any point, the site works.** Both stylesheets load, some pages use the Foundation vocabulary and others use daisyUI. The only visible cost is a visual inconsistency, such as two different button styles, and it shrinks with each page you migrate.

**Completion:** once no Foundation class remains in any `.razor` file, delete `scss/`, `app.min.css`, and `lib/foundation-sites/`. The `sass` binary is no longer needed.

The detailed migration plan is in `docs/research/daisyui-blazor-wasm-integration.md` §10.
