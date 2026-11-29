---
name: rm-coding-ui-styling-companion
description: redmuffin.Blazor.StaticWeb styling stack, SCSS pipeline, and daisyUI migration. Load when writing or building this repo's styles. General CSS standards live in rm-coding-ui-styling.
purpose: Repo-specific styling stack and migration state for redmuffin.Blazor.StaticWeb.
---

# rm-coding-ui-styling-companion

This skill is the companion to `rm-coding-ui-styling`. The global skill owns the CSS standards, accessibility, and the framework pattern catalogs; this one owns only this repo's stack and migration. Where the two conflict, this skill wins for this repo.

## Current stack

- **Foundation 6**: self-hosted SCSS, with 10 of about 38 modules pulled in through selective `@include`.
- **Font Awesome 6.7.0**: self-hosted as woff2.
- **Build**: the `dart-sass` CLI produces `app.min.css`.
- **Migration target:** daisyUI v5 and Tailwind CSS v4, because Foundation 6 is in maintenance mode. The full mapping, the dev CDN workflow, and the production CLI live in [migration-daisyui.md](references/migration-daisyui.md).

## Reference routing

| Topic                        | Read when                                  | File                                                    |
| ---------------------------- | ------------------------------------------ | ------------------------------------------------------- |
| SCSS rules & build           | Writing or building any pre-migration SCSS | [scss-architecture.md](references/scss-architecture.md) |
| Current stack summary        | Checking what the current stack uses       | [foundation-patterns.md](references/foundation-patterns.md) |
| daisyUI + Tailwind v4 migration | Planning or doing the migration         | [migration-daisyui.md](references/migration-daisyui.md) |
