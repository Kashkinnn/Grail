# The Grail — Incremental Git Rebuild & UI/Accessibility Redesign

**Date:** 2026-12-03  
**Repository:** `https://github.com/Kashkinnn/Grail.git`  
**Stack:** C# / .NET 10 LTS, ASP.NET Core Blazor Web App (Static SSR + InteractiveServer Forge), EF Core 10 + SQLite (WAL + FTS5)

---

## 1. Intent & Why

**The Grail** is a college software-engineering project: an interactive game development encyclopedia, multi-engine cheatsheet, visual scene hierarchy inspector, 60Hz playable mechanic sandbox, and downloadable starter-project forge.

The entire working application was originally built locally in one sitting without version control. The course requires incremental updates pushed to GitHub using **Conventional Commits** (`chore:`, `feat:`, `style:`, `fix:`, `test:`, `docs:`). At the same time, the existing UI suffers from readability and accessibility shortcomings (harsh pure-black background, low-contrast muted text, faint borders, redundant navigation modals, and a missing Light/Dark theme toggle).

This project accomplishes two goals together:
1. Establish a clean, genuine, buildable Git history on `main` pushed to `https://github.com/Kashkinnn/Grail.git` using conventional commits.
2. Redesign the visual system, reading ergonomics, and WCAG 2.2 AA accessibility of The Grail without breaking any existing features or tests.

---

## 2. Goals, Non-Goals, and Anti-Goals

### Goals
- **Clean Conventional Commit History:** Rebuild/stage the existing .NET 10 solution onto `main` in ~14–18 logical, atomic commits, each following Conventional Commits (`type(scope): summary`), compiling cleanly, and pushed to `origin/main`.
- **Charcoal & Warm Gold Visual Identity:** Align `grail.css` with `.agents/skills/grail-ui-design/SKILL.md`:
  - Dark default palette: `#0B0D10` primary background, `#111419` secondary background, `#181D24` surface, `#292F38` border, `#F0F0EC` primary text, `#C5A45D` warm gold accent.
  - Accessible secondary/muted text colors tuned to pass WCAG AA contrast (`>= 4.5:1` for normal text, `>= 3:1` for UI components/large text) on every dark and light surface.
- **Working Light / Dark Theme Toggle:**
  - Accessible toggle button in the top bar (`aria-pressed` / clear label + icon).
  - Persists choice in `localStorage` (`grail-theme`), falls back to `prefers-color-scheme`, and applies before first paint via a tiny external `<script src="@Assets["js/theme-init.js"]">` in `<head>` (preserving strict `script-src 'self'` CSP without `'unsafe-inline'`).
  - Re-syncs cleanly across Blazor Enhanced Navigation (`enhancedload`).
- **Reading Ergonomics & Layout Polish:**
  - Constrain long-form documentation prose to a comfortable reading measure (`65–75ch`) with generous line-height (`1.65–1.75`) and clear heading rhythm.
  - Improve code block legibility (clear surface separation, readable monospace sizing, language/filename header, accessible Copy button with live-region confirmation).
  - Simplify desktop navigation: remove the redundant click-popup navigation modal in `MainLayout.razor` so top-bar dropdowns (accessible via click, keyboard, and Escape) and the mobile drawer are the single clear navigation mechanism.
- **WCAG 2.2 AA Accessibility Hardening:**
  - Visible, high-contrast `:focus-visible` outlines across all interactive controls, links, tabs, tree nodes, and cards.
  - Proper ARIA semantics (`aria-expanded`, `aria-controls`, `aria-current="page"`, modal focus trap and focus restoration on `Ctrl+K` search and mobile drawer, `aria-live="polite"` status announcements for copy/bookmark/search/theme changes).
  - Minimum 44×44px (or comfortable touch target) sizing on mobile controls and zero horizontal overflow from `360px` to `1920px`.
  - Respect `prefers-reduced-motion: reduce` across CSS transitions and `<canvas>` demos.
- **Verified Build & Tests:** Install `.NET 10 SDK` user-locally (`~/.dotnet`) so `dotnet build` and `dotnet test` run and pass before pushing.

### Non-Goals
- Rewriting the backend into the `.omagy` Markdown-as-code / `--build-index` CLI architecture.
- Removing or trimming any existing features (Codex, 10 Mechanics, Blueprints, 5 Demos, User Code Sandbox, Project Forge, FTS5 Search, Bookmarks/Recent).
- Adding user authentication, cloud databases, or external CSS/JS frameworks.

### Anti-Goals
- **Single giant initial commit:** Pushing the whole project in 1–2 commits defeats the course requirement.
- **Broken intermediate commits:** Every commit pushed to `main` must build cleanly (`dotnet build`) with no missing references or broken routes.
- **Committing build artifacts or local databases:** `bin/`, `obj/`, `*.db`, `*.db-wal`, `*.db-shm`, and local agent/tool folders (`.omagy/`, `.agents/`) must be excluded via `.gitignore` *(our call: keeps AI/agent scaffolding out of the public college submission repo)*.
- **Weakening CSP or breaking existing tests:** Do not add `'unsafe-inline'` to `script-src` and do not delete or weaken existing xUnit/bUnit/Integration tests. When an intentional UI change (such as removing `#grail-nav-popup` in Commit 15) alters markup asserted by an existing test, update that test in the **same commit** to assert the replacement accessible markup so `dotnet test` remains green on every commit.

---

## 3. Constraints

- **Environment:** Linux host where `git` (`kashkinnn <fridge862@gmail.com>`) and `gh` (authenticated as `Kashkinnn`) are configured, but `.NET 10 SDK` is not currently installed. The builder must install `.NET 10 SDK` into `~/.dotnet` using Microsoft's official `dotnet-install.sh` script (no root required) and verify `dotnet --version`.
- **Remote Repository:** `https://github.com/Kashkinnn/Grail.git` is currently empty. Local workspace is not yet a Git repository.
- **Security Headers:** `Program.cs` enforces `Content-Security-Policy` with `script-src 'self'`. All new JS (including pre-paint theme initialization) must live in external files under `src/Grail.Web/wwwroot/js/`.
- **Blazor Static SSR + Enhanced Navigation:** All client-side JS hooks (theme toggle, dropdown navigation, `Ctrl+K` search modal, copy buttons, bookmarks, demos) must be idempotent and re-bind cleanly on `Blazor.addEventListener('enhancedload', ...)`.
- **Preserve Existing Behavior:** All existing routes (`/`, `/search`, `/learn/*`, `/build/*`, `/resources/*`, `/personal/*`), APIs (`/api/health`, `/api/search`, `/api/search/suggestions`, `/api/forge/download`, `/api/bookmarks/toggle`), and tests (`Grail.Tests`) must continue to pass.

---

## 4. Approaches Considered

### Approach A: Linear Conventional Commit History on `main` (Selected)
Initialize Git on `main`, stage and commit the existing .NET 10 solution in logical, buildable vertical/architectural slices with conventional commits, then apply the Charcoal & Warm Gold redesign, Light/Dark toggle, navigation simplification, accessibility fixes, and verification tests as subsequent conventional commits — pushing cleanly to `origin/main`.
- **Trade-offs:** Clean, linear, easy-to-review commit log on GitHub; zero merge-commit noise; every commit compiles cleanly.

### Approach B: Feature Branches + Merged GitHub Pull Requests (Not Selected)
Create short-lived feature branches for each slice and merge via GitHub PRs (`gh pr create` / `gh pr merge`).
- **Trade-offs:** Useful only when a grading rubric explicitly requires PR history; adds extra ceremony and merge commits not requested here.

**Decision:** User selected **Approach A**.

---

## 5. Decided Architecture & Commit Plan

### 5.1 Incremental Commit Sequence (All on `main`, Conventional Commits)
To reconstruct a clean, genuine history without losing any existing files, the builder will safely snapshot the existing project files (outside the git working tree, e.g., in a temporary backup directory outside the repo or a clean staging workflow), initialize `git init -b main` with `origin = https://github.com/Kashkinnn/Grail.git`, and re-introduce and build-verify the codebase in logical slices:

1. `chore(repo): initialize solution structure, .gitignore, and dotnet tools` — `.gitignore`, `TheGrail.slnx`, `dotnet-tools.json`, project `.csproj` skeletons.
2. `feat(core): add domain entities, enums, and repository contracts` — `src/Grail.Core/**`.
3. `feat(application): add content models, FTS5 query sanitizer, syntax highlighter, and dashboard service` — `src/Grail.Application/**`.
4. `feat(infrastructure): add EF Core SQLite context, WAL pragma interceptor, and initial migration` — `GrailDbContext`, `DesignTimeDbContextFactory`, `SqlitePragmaInterceptor`, `Persistence/Migrations/**`, `DependencyInjection.cs`.
5. `feat(infrastructure): add repositories, Markdown sanitizer, FTS5 search, and Project Forge ZIP builder` — `GrailRepositories.cs`, `MarkdownService.cs`, `SqliteFtsSearchService.cs`, `ForgeService.cs`.
6. `feat(seed): add knowledge base seed data for codex, mechanics, blueprints, demos, and templates` — `Persistence/Seed/**`.
7. `feat(web): configure Blazor Web App shell, Minimal APIs, CSP, and shared components` — `Program.cs`, `appsettings*.json`, `App.razor`, `Routes.razor`, `_Imports.razor`, `Layout/**`, `Shared/**`, `Home.razor`, `Error.razor`, `NotFound.razor`, `wwwroot/favicon.png`, `wwwroot/css/grail.css`, `wwwroot/js/app.js`.
8. `feat(codex): add technical encyclopedia list, detail, and snippets pages` — `CodexList.razor`, `CodexDetail.razor`, `SnippetsIndex.razor`.
9. `feat(mechanics): add mechanics library and visual scene blueprint inspector pages` — `MechanicsIndex.razor`, `MechanicDetail.razor`, `BlueprintsIndex.razor`, `BlueprintDetail.razor`.
10. `feat(demos): add 60Hz interactive canvas demonstrations and user code sandbox` — `DemosIndex.razor`, `DemoDetail.razor`, `Sandbox.razor`, `wwwroot/js/demo-harness.js`.
11. `feat(forge): add Project Forge configurator, global search, and personal workspace pages` — `ProjectForge.razor`, `SearchPage.razor`, `PersonalBookmarks.razor`, `PersonalRecent.razor`.
12. `test: add xUnit, bUnit, and WebApplicationFactory integration test suites` — `tests/Grail.Tests/**` (verify full `dotnet test` green).
13. `style(theme): adopt Charcoal & Warm Gold design tokens and high-contrast light palette` — overhaul `grail.css` tokens to match `grail-ui-design` (`#0B0D10`, `#111419`, `#181D24`, `#292F38`, `#F0F0EC`, `#C5A45D`) + WCAG AA light mode (`#F8F7F4` / `#FFFFFF` / `#181A1F` / `#8A6A24`) + readable syntax colors.
14. `feat(ui): add persisted Light/Dark theme toggle with CSP-safe pre-paint initialization` — `wwwroot/js/theme-init.js`, toggle button in `MainLayout.razor`, theme state handling in `app.js`, and `meta[name="theme-color"]` updates.
15. `refactor(nav): simplify desktop navigation and remove redundant popup modal` — replace dual hover-menu + click-popup modal with clean, keyboard-accessible click/Escape dropdown menus in `NavMenu.razor`, `MainLayout.razor`, and `app.js`, and update `WebIntegrationTests.SandboxAndHeaderNavigation_RenderModesLanguagesAndPopupMiniMenu` in the same commit to assert the new accessible dropdown markup so `dotnet test` stays green.
16. `style(readability): refine typography, 65-75ch prose measure, code blocks, and responsive spacing` — improve `grail.css` and detail pages (`CodexDetail`, `MechanicDetail`, `BlueprintDetail`, `Home`, `SearchPage`, `ProjectForge`) for calmer visual hierarchy, scannable spacing, and zero horizontal overflow on mobile.
17. `fix(a11y): harden keyboard focus rings, ARIA states, live regions, and reduced-motion support` — audit and fix interactive controls, modal focus traps, skip link, button/link semantics, `aria-live` feedback, and CSS/canvas reduced-motion behavior (interactive demos remain playable under `prefers-reduced-motion: reduce` while clamping/suppressing camera trauma shake and decorative motion).
18. `test(ui): add regression tests for theme toggle, simplified navigation, and accessibility attributes` — extend `Grail.Tests` to cover the new markup, CSP-safe theme script, and accessibility landmarks/attributes.
19. `docs: update README with architecture overview, theme/a11y features, and setup guide` — refresh `README.md` and commit this design spec.

*(Note: During commits 1–11, the builder should ensure `TheGrail.slnx` and project references compile at each step — e.g., adding project references in the commit where that project is introduced — and push each verified milestone to `origin/main` during the build session *(our call: pushes immediately as requested rather than pacing across separate days)*.)*

### 5.2 Design & Accessibility Specification
- **Dark Theme (Default):**
  - `--bg-primary: #0B0D10`
  - `--bg-secondary: #111419`
  - `--bg-surface: #181D24`
  - `--bg-elevated: #1E242D`
  - `--bg-code: #0E1116`
  - `--border-default: #292F38` / `--border-strong: #39424F`
  - `--text-primary: #F0F0EC` (~16.8:1 on `#0B0D10`)
  - `--text-secondary: #B4BAC3` (~9.5:1 on `#0B0D10`, ~7.8:1 on `#181D24`)
  - `--text-muted: #8E96A3` (~5.9:1 on `#0B0D10`, ~4.8:1 on `#181D24` — passes WCAG AA)
  - `--accent: #C5A45D` / `--accent-hover: #D6B977` (warm gold; high-contrast `#0B0D10` text on filled gold buttons)
- **Light Theme:**
  - Warm paper/stone neutrals (`#F7F6F2` primary, `#EFECE6` secondary, `#FFFFFF` surface, `#D5D1C8` border)
  - Deep ink text (`#15181E` primary, `#444B56` secondary, `#59616E` muted — all >= 4.5:1)
  - Deep bronze/gold accent (`#8A6620` / `#735316` — >= 4.5:1 on white/paper surfaces)
  - **Canvas Stages in Light Mode *(our call)*:** The 60Hz `<canvas>` demos and User Code Sandbox keep a framed dark simulation viewport (`#0E1116` with clear border) in both themes so game-engine visuals stay crisp and readable without rewriting 86 KB of `demo-harness.js` draw calls.
- **Typography & Measure:**
  - Inter for UI/prose, JetBrains Mono for code.
  - Base font size `16px` (`1rem`), body line-height `1.65`, prose containers capped at `max-width: 72ch`.
- **Navigation:**
  - Single consistent desktop top bar with keyboard-accessible dropdown menus (Enter/Space/Click to toggle, Escape or click-outside to close, `aria-expanded` & `aria-controls` synced) + `Ctrl+K` Search trigger + Light/Dark toggle + Sandbox & Project Forge links.
  - Slide-in mobile drawer (`< 960px`) with focus management, scroll lock, and `Escape` close.

---

## 6. Left to the Builder

- Exact `.gitignore` entries and whether to keep `docs/superpowers/specs/` tracked in `main` (recommended: yes, as a clean `docs:` commit).
- Exact implementation details of `wwwroot/js/theme-init.js` and `app.js` event delegation, provided CSP `script-src 'self'` remains intact and Enhanced Navigation works without listener leaks.
- Exact CSS class organization inside `grail.css` and any minor markup adjustments in Razor pages needed to support the simplified nav, theme toggle, prose measure, and ARIA attributes without breaking existing tests.
- Exact bUnit / integration test assertions added in commit 18 to verify the redesigned shell and accessibility attributes.
