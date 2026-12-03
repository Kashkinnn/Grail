# The Grail — Incremental Git Rebuild & UI/Accessibility Redesign Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Rebuild and push The Grail (.NET 10 Blazor + SQLite/FTS5) to `https://github.com/Kashkinnn/Grail.git` in clean, buildable conventional-commit slices while overhauling the UI to the Charcoal & Warm Gold design system with a persisted Light/Dark theme toggle, simplified keyboard-accessible navigation, improved reading ergonomics, and WCAG 2.2 AA accessibility.

**Architecture:** Snapshot the existing working codebase safely outside the repository, initialize `main` with `origin = https://github.com/Kashkinnn/Grail.git`, and incrementally stage, build-verify, commit, and push the solution layer by layer (`Core` -> `Application` -> `Infrastructure` -> `Seed` -> `Web` -> `Tests`). Once the baseline test suite is green on `main`, implement the design/readability/accessibility overhaul as genuine feature/style/fix/test/docs commits verified by `dotnet build` and `dotnet test`.

**Tech Stack:** C# / .NET 10 LTS, ASP.NET Core Blazor Web App (Static SSR + InteractiveServer Project Forge), EF Core 10, SQLite (WAL + FTS5), xUnit, bUnit, WebApplicationFactory, Git + GitHub (`gh`).

**Spec:** [2026-12-03-grail-rebuild-and-redesign-design.md](file:///home/kashkin/Desktop/AppDev/Grail/docs/superpowers/specs/2026-12-03-grail-rebuild-and-redesign-design.md)

## Global Constraints

- `.NET 10 SDK` must be installed user-locally (`~/.dotnet`) before running build/test verification; every command uses `export PATH="$HOME/.dotnet:$PATH"`.
- Every commit pushed to `origin/main` must follow Conventional Commits (`chore:`, `feat:`, `style:`, `refactor:`, `fix:`, `test:`, `docs:`) and compile cleanly (`dotnet build` exits 0).
- `.gitignore` must exclude `bin/`, `obj/`, `*.db`, `*.db-wal`, `*.db-shm`, `.vs/`, `.idea/`, `.omagy/`, and `.agents/`.
- `Program.cs` Content Security Policy must keep `script-src 'self'` without `'unsafe-inline'`; pre-paint theme initialization must live in an external script (`wwwroot/js/theme-init.js`).
- All client-side JS hooks must be idempotent and re-bind cleanly on `Blazor.addEventListener('enhancedload', ...)`.
- Dark default palette: `#0B0D10` primary, `#111419` secondary, `#181D24` surface, `#292F38` border, `#F0F0EC` primary text, `#B4BAC3` secondary text, `#8E96A3` muted text, `#C5A45D` accent.
- Light theme palette: `#F7F6F2` primary, `#EFECE6` secondary, `#FFFFFF` surface, `#D5D1C8` border, `#15181E` primary text, `#444B56` secondary text, `#59616E` muted text, `#8A6620` accent; canvas viewports remain framed dark (`#0E1116`).
- All existing routes, Minimal APIs, and `Grail.Tests` must pass; when Task 7 intentionally removes `#grail-nav-popup`, update `WebIntegrationTests` in that same commit so `dotnet test` stays green on every commit.

## Review Focus

1. **CSP blocks inline theme scripts:** Putting `<script>` inline in `App.razor` triggers CSP violations under `script-src 'self'` — pinned by `WebIntegrationTests.AppShell_IncludesCspSafeThemeScriptAndToggle` asserting external `theme-init.js` and intact `script-src 'self'` header.
2. **Stale `grail.db` or `bin/`/`obj/` committed accidentally:** `git status` must never stage binary DBs or build outputs — pinned by checking `git ls-files` against forbidden patterns in Task 1 and final verification.
3. **Theme toggle loses state or breaks across Blazor Enhanced Navigation:** Clicking links after toggling Light/Dark must preserve `html.light`/`html.dark`, `aria-pressed`, and `meta[name="theme-color"]` — pinned by idempotent `syncThemeToggle()` on `enhancedload` and `WebIntegrationTests` shell assertions.
4. **Keyboard trap or orphan `aria-expanded` on desktop dropdowns:** Opening a desktop nav dropdown and pressing `Escape`, clicking outside, or opening another dropdown must close the first and reset `aria-expanded="false"` — pinned by `NavMenu.razor` ARIA attributes (`aria-controls`, `aria-expanded`) and `app.js` single-open dropdown controller.
5. **Reduced-motion demos freeze or keep shaking:** Under `prefers-reduced-motion: reduce`, interactive demos must remain playable while camera shake/decorative flashes are suppressed — pinned by inspecting and verifying `prefers-reduced-motion` handling in `grail.css` and `demo-harness.js`.

---

### Task 1: Install .NET 10 SDK & Snapshot Existing Workspace

**Files:**
- Backup outside repo: `/tmp/grail-backup-20261203/`
- Create: `.gitignore`

**Interfaces:**
- Produces: Working `~/.dotnet/dotnet` (.NET 10 SDK), safe backup of all existing source files, initialized `main` branch connected to `https://github.com/Kashkinnn/Grail.git`.

- [ ] **Step 1: Install .NET 10 SDK user-locally into `~/.dotnet`**

Run:
```bash
curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh && bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
dotnet --version
```
Expected: Prints `10.0.x` and exits 0.

- [ ] **Step 2: Verify baseline solution builds and passes all existing tests before touching files**

Run:
```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test --nologo -v minimal
```
Expected: Build succeeded, all tests in `Grail.Tests` pass.

- [ ] **Step 3: Snapshot existing project files to `/tmp/grail-backup-20261203/` and initialize Git repo**

Copy `src/`, `tests/`, `TheGrail.slnx`, `dotnet-tools.json`, `README.md`, and `docs/` to `/tmp/grail-backup-20261203/` (excluding `bin/`, `obj/`, `*.db*`), then initialize Git:
```bash
git init -b main
git remote add origin https://github.com/Kashkinnn/Grail.git
```

- [ ] **Step 4: Create `.gitignore` excluding build outputs, SQLite DBs, IDE files, `.omagy/`, and `.agents/`**

Write `.gitignore` covering `bin/`, `obj/`, `*.db`, `*.db-shm`, `*.db-wal`, `.vs/`, `.idea/`, `*.user`, `.omagy/`, `.agents/`, `.DS_Store`.

- [ ] **Step 5: Stage and push Commit 1 (`chore(repo): initialize solution structure, .gitignore, and dotnet tools`)**

Temporarily remove `src/` and `tests/` from working tree (all safely in `/tmp/grail-backup-20261203/`), create minimal `TheGrail.slnx` (empty `<Solution></Solution>`), commit `.gitignore`, `TheGrail.slnx`, `dotnet-tools.json`, and push `origin main`.

---

### Task 2: Incremental Rebuild — Core, Application & Infrastructure Layers (Commits 2–6)

**Files:**
- Restore & commit incrementally from `/tmp/grail-backup-20261203/`:
  - Commit 2: `src/Grail.Core/**` + add `Grail.Core` to `TheGrail.slnx`
  - Commit 3: `src/Grail.Application/**` + add `Grail.Application` to `TheGrail.slnx`
  - Commit 4: `src/Grail.Infrastructure/Grail.Infrastructure.csproj`, `DependencyInjection.cs`, `Persistence/GrailDbContext.cs`, `Persistence/DesignTimeDbContextFactory.cs`, `Persistence/SqlitePragmaInterceptor.cs`, `Persistence/Migrations/**` (with `DependencyInjection.cs` registering only `DbContext` initially, or staging Infrastructure cleanly so it compiles!)
  - Commit 5: `src/Grail.Infrastructure/Persistence/Repositories/**`, `src/Grail.Infrastructure/Services/**`, full `DependencyInjection.cs`
  - Commit 6: `src/Grail.Infrastructure/Persistence/Seed/**`

**Interfaces:**
- Produces: Compiling `Grail.Core`, `Grail.Application`, and `Grail.Infrastructure` projects on `main`.

- [ ] **Step 1: Restore `src/Grail.Core/**`, update `TheGrail.slnx`, verify `dotnet build`, commit**
Commit message: `feat(core): add domain entities, enums, and repository contracts`

- [ ] **Step 2: Restore `src/Grail.Application/**`, update `TheGrail.slnx`, verify `dotnet build`, commit**
Commit message: `feat(application): add content models, FTS5 query sanitizer, syntax highlighter, and dashboard service`

- [ ] **Step 3: Restore EF Core persistence & migrations in `src/Grail.Infrastructure/`, update `TheGrail.slnx`, verify `dotnet build`, commit**
Note: Keep `DependencyInjection.cs` compiling before Repositories/Services exist (register `GrailDbContext` and `SqlitePragmaInterceptor` in Commit 4, then register repositories and services in Commit 5).
Commit message: `feat(infrastructure): add EF Core SQLite context, WAL pragma interceptor, and initial migration`

- [ ] **Step 4: Restore Repositories, Services, and complete `DependencyInjection.cs`, verify `dotnet build`, commit**
Commit message: `feat(infrastructure): add repositories, Markdown sanitizer, FTS5 search, and Project Forge ZIP builder`

- [ ] **Step 5: Restore `Persistence/Seed/**`, verify `dotnet build`, commit and push**
Commit message: `feat(seed): add knowledge base seed data for codex, mechanics, blueprints, demos, and templates`
Run: `git push origin main`

---

### Task 3: Incremental Rebuild — Blazor Web Shell, Vertical Features & Baseline Tests (Commits 7–12)

**Files:**
- Restore & commit incrementally from `/tmp/grail-backup-20261203/`:
  - Commit 7: `src/Grail.Web` shell (`Grail.Web.csproj`, `Program.cs`, `appsettings*.json`, `Properties/**`, `Components/App.razor`, `Routes.razor`, `_Imports.razor`, `Layout/**`, `Shared/**`, `Pages/Home.razor`, `Pages/Error.razor`, `Pages/NotFound.razor`, `wwwroot/favicon.png`, `wwwroot/css/grail.css`, `wwwroot/js/app.js` — ensure `app.js` doesn't fail static asset build if `demo-harness.js` is added in Commit 10, or include a minimal stub/import in Commit 7 and full `demo-harness.js` in Commit 10)
  - Commit 8: `Pages/CodexList.razor`, `Pages/CodexDetail.razor`, `Pages/SnippetsIndex.razor`
  - Commit 9: `Pages/MechanicsIndex.razor`, `Pages/MechanicDetail.razor`, `Pages/BlueprintsIndex.razor`, `Pages/BlueprintDetail.razor`
  - Commit 10: `Pages/DemosIndex.razor`, `Pages/DemoDetail.razor`, `Pages/Sandbox.razor`, `wwwroot/js/demo-harness.js`
  - Commit 11: `Pages/ProjectForge.razor`, `Pages/SearchPage.razor`, `Pages/PersonalBookmarks.razor`, `Pages/PersonalRecent.razor`
  - Commit 12: `tests/Grail.Tests/**` + add `Grail.Tests` to `TheGrail.slnx`

**Interfaces:**
- Produces: Complete baseline application on `main` with all existing tests passing (`dotnet test`).

- [ ] **Step 1: Restore `src/Grail.Web` core shell & APIs, update `TheGrail.slnx`, verify `dotnet build`, commit**
Commit message: `feat(web): configure Blazor Web App shell, Minimal APIs, CSP, and shared components`

- [ ] **Step 2: Restore Codex & Snippets pages, verify `dotnet build`, commit**
Commit message: `feat(codex): add technical encyclopedia list, detail, and snippets pages`

- [ ] **Step 3: Restore Mechanics & Scene Blueprints pages, verify `dotnet build`, commit**
Commit message: `feat(mechanics): add mechanics library and visual scene blueprint inspector pages`

- [ ] **Step 4: Restore Interactive Canvas Demos, Sandbox & `demo-harness.js`, verify `dotnet build`, commit**
Commit message: `feat(demos): add 60Hz interactive canvas demonstrations and user code sandbox`

- [ ] **Step 5: Restore Project Forge, Global Search, and Personal Workspace pages, verify `dotnet build`, commit**
Commit message: `feat(forge): add Project Forge configurator, global search, and personal workspace pages`

- [ ] **Step 6: Restore `tests/Grail.Tests/**`, update `TheGrail.slnx`, verify `dotnet test`, commit and push**
Run: `export PATH="$HOME/.dotnet:$PATH" && dotnet test --nologo -v minimal`
Expected: All existing tests pass.
Commit message: `test: add xUnit, bUnit, and WebApplicationFactory integration test suites`
Run: `git push origin main`

---

### Task 4: Charcoal & Warm Gold Design Tokens & Light Theme Palette (Commit 13)

**Files:**
- Modify: `src/Grail.Web/wwwroot/css/grail.css`
- Modify: `src/Grail.Web/Components/App.razor` (update `meta[name="theme-color"]` to `#0B0D10` and `color-scheme` to `dark light`)

**Interfaces:**
- Produces: Complete WCAG AA dark (`:root, html.dark`) and light (`html.light`) CSS variable token system in `grail.css`, including warm gold accents (`#C5A45D` dark / `#8A6620` light), high-contrast text tokens (`#F0F0EC`/`#B4BAC3`/`#8E96A3` dark; `#15181E`/`#444B56`/`#59616E` light), syntax highlighting tokens, and framed dark canvas viewport (`--canvas-bg: #0E1116`) in both themes.

- [ ] **Step 1: Replace Framer monochrome/blue tokens in `src/Grail.Web/wwwroot/css/grail.css` with Charcoal & Warm Gold dark + light tokens**

Ensure:
- Dark: `--bg-primary: #0B0D10`, `--bg-secondary: #111419`, `--bg-surface: #181D24`, `--bg-elevated: #1E242D`, `--bg-code: #0E1116`, `--border-default: #292F38`, `--border-strong: #39424F`, `--text-primary: #F0F0EC`, `--text-secondary: #B4BAC3`, `--text-muted: #8E96A3`, `--accent: #C5A45D`, `--accent-hover: #D6B977`, `--on-accent: #0B0D10`.
- Light (`html.light`): `--bg-primary: #F7F6F2`, `--bg-secondary: #EFECE6`, `--bg-surface: #FFFFFF`, `--bg-elevated: #F4F2EC`, `--bg-code: #F1EFE9`, `--border-default: #D5D1C8`, `--border-strong: #B8B2A6`, `--text-primary: #15181E`, `--text-secondary: #444B56`, `--text-muted: #59616E`, `--accent: #8A6620`, `--accent-hover: #735316`, `--on-accent: #FFFFFF`, `--canvas-bg: #0E1116`.
- Update `App.razor` `<meta name="color-scheme" content="dark light" />` and `<meta name="theme-color" content="#0B0D10" />`.

- [ ] **Step 2: Build and run tests**
Run: `export PATH="$HOME/.dotnet:$PATH" && dotnet test --nologo -v minimal`
Expected: PASS.

- [ ] **Step 3: Commit and push**
Commit message: `style(theme): adopt Charcoal & Warm Gold design tokens and high-contrast light palette`

---

### Task 5: Persisted Light/Dark Theme Toggle with CSP-Safe Pre-Paint Init (Commit 14)

**Files:**
- Create: `src/Grail.Web/wwwroot/js/theme-init.js`
- Modify: `src/Grail.Web/Components/App.razor`
- Modify: `src/Grail.Web/Components/Layout/MainLayout.razor`
- Modify: `src/Grail.Web/wwwroot/js/app.js`
- Modify: `src/Grail.Web/wwwroot/css/grail.css`

**Interfaces:**
- Produces:
  - `wwwroot/js/theme-init.js`: synchronous external script reading `localStorage.getItem('grail-theme')` (falling back to `matchMedia('(prefers-color-scheme: light)')`), applying `html.light` / `html.dark` and `meta[name="theme-color"]` (`#F7F6F2` or `#0B0D10`) before first paint.
  - `[data-theme-toggle]` button in `MainLayout.razor` topbar with `aria-pressed`, accessible label, and sun/moon icons.
  - `toggleTheme()` / `syncThemeToggle()` in `app.js` synced on load and `enhancedload`.

- [ ] **Step 1: Create `src/Grail.Web/wwwroot/js/theme-init.js` and load it in `<head>` of `App.razor` via `@Assets["js/theme-init.js"]`**
- [ ] **Step 2: Add the `[data-theme-toggle]` button to `MainLayout.razor` topbar and style it in `grail.css`**
- [ ] **Step 3: Wire click delegation, `localStorage` persistence, `meta[name="theme-color"]` update, and `enhancedload` sync in `app.js`**
- [ ] **Step 4: Build and run tests**
Run: `export PATH="$HOME/.dotnet:$PATH" && dotnet test --nologo -v minimal`
Expected: PASS.
- [ ] **Step 5: Commit and push**
Commit message: `feat(ui): add persisted Light/Dark theme toggle with CSP-safe pre-paint initialization`

---

### Task 6: Simplify Desktop Navigation & Update Nav Integration Test (Commit 15)

**Files:**
- Modify: `src/Grail.Web/Components/Layout/MainLayout.razor` (remove `#grail-nav-popup` modal markup)
- Modify: `src/Grail.Web/Components/Layout/NavMenu.razor` (use `aria-haspopup="true"`, `aria-controls="grail-nav-menu-{group}"`, `id="grail-nav-menu-{group}"`, clean accessible dropdown panel semantics without conflicting `role="menu"`/`aria-haspopup="dialog"`)
- Modify: `src/Grail.Web/wwwroot/js/app.js` (replace `openNavPopup`/`closeNavPopup` with single-open click/keyboard/Escape/outside-click dropdown controller)
- Modify: `src/Grail.Web/wwwroot/css/grail.css` (remove dead `.grail-nav-popup*` rules, add `.grail-nav-item.open .grail-nav-hover-menu` visible state)
- Modify: `tests/Grail.Tests/WebIntegrationTests.cs` (update `SandboxAndHeaderNavigation_RenderModesLanguagesAndPopupMiniMenu` -> assert `data-nav-trigger="build"`, `grail-nav-hover-menu`, `id="grail-nav-menu-build"`, and absence of removed `id="grail-nav-popup"`)

**Interfaces:**
- Produces: Single, consistent keyboard-accessible desktop dropdown navigation + mobile drawer, with `WebIntegrationTests` green.

- [ ] **Step 1: Remove `#grail-nav-popup` from `MainLayout.razor` and update `NavMenu.razor` ARIA attributes (`aria-controls`, `aria-expanded`, `id="grail-nav-menu-*"`)**
- [ ] **Step 2: Update `app.js` to toggle `.open` on `.grail-nav-item` cleanly on click/Escape/click-outside/navigation and keep `aria-expanded` in sync**
- [ ] **Step 3: Update `grail.css` to support `.grail-nav-item.open` dropdown visibility and clean up unused popup modal CSS**
- [ ] **Step 4: Update `tests/Grail.Tests/WebIntegrationTests.cs` lines 138–148 for the simplified accessible dropdown navigation**
- [ ] **Step 5: Build and run tests**
Run: `export PATH="$HOME/.dotnet:$PATH" && dotnet test --nologo -v minimal`
Expected: PASS.
- [ ] **Step 6: Commit and push**
Commit message: `refactor(nav): simplify desktop navigation and remove redundant popup modal`

---

### Task 7: Reading Ergonomics, Typography, Code Blocks & Responsive Polish (Commit 16)

**Files:**
- Modify: `src/Grail.Web/wwwroot/css/grail.css`
- Modify: `src/Grail.Web/Components/Shared/CodeBlock.razor` (if needed for cleaner header/copy semantics)
- Modify: `src/Grail.Web/Components/Pages/CodexDetail.razor` / `MechanicDetail.razor` / `Home.razor` (if needed for prose measure / section hierarchy)

**Interfaces:**
- Produces: `16px` base body font, `1.65` line-height, `max-width: 72ch` on `.grail-prose` and article/mechanic descriptions, improved `.grail-codeblock` contrast/padding/horizontal scrolling, calmer card borders and spacing (avoiding nested card clutter), and verified responsive layout from `360px` to `1920px`.

- [ ] **Step 1: Refine typography scale, `72ch` prose reading measure, heading spacing, and table/codeblock narrow-screen scrolling in `grail.css`**
- [ ] **Step 2: Polish `CodeBlock.razor` and detail page layouts for clear hierarchy without breaking existing routes or data**
- [ ] **Step 3: Build and run tests**
Run: `export PATH="$HOME/.dotnet:$PATH" && dotnet test --nologo -v minimal`
Expected: PASS.
- [ ] **Step 4: Commit and push**
Commit message: `style(readability): refine typography, 72ch prose measure, code blocks, and responsive spacing`

---

### Task 8: WCAG 2.2 AA Accessibility Hardening (Commit 17)

**Files:**
- Modify: `src/Grail.Web/Components/Layout/MainLayout.razor` (add `<div id="grail-live-region" class="grail-sr-only" aria-live="polite" aria-atomic="true"></div>`)
- Modify: `src/Grail.Web/wwwroot/js/app.js` (focus trap inside `#grail-search-modal`, focus restore on mobile drawer close, `aria-expanded` on mobile menu toggle, `announce()` helper for copy/bookmark/theme/search count)
- Modify: `src/Grail.Web/wwwroot/css/grail.css` (high-contrast `:focus-visible` outlines using `--focus-ring`, visible skip-link focus state, >=44px mobile tap targets, `@media (prefers-reduced-motion: reduce)` rules)
- Verify/Modify: `src/Grail.Web/wwwroot/js/demo-harness.js` (ensure `prefers-reduced-motion: reduce` keeps demos playable while clamping camera trauma shake / decorative flashes)

**Interfaces:**
- Produces: Keyboard focus traps, `aria-live="polite"` announcements, visible focus rings, proper `aria-expanded` on mobile drawer trigger, and verified reduced-motion behavior.

- [ ] **Step 1: Add polite ARIA live region to `MainLayout.razor` and `aria-expanded="false"` on mobile sidebar toggle**
- [ ] **Step 2: Add modal Tab focus-trap, mobile drawer focus restoration, and `announce(...)` calls for theme toggle, copy code, bookmark toggle, and search results in `app.js`**
- [ ] **Step 3: Harden `:focus-visible`, skip link, touch target sizes, and `prefers-reduced-motion` in `grail.css` (and verify `demo-harness.js` reduced-motion handling)**
- [ ] **Step 4: Build and run tests**
Run: `export PATH="$HOME/.dotnet:$PATH" && dotnet test --nologo -v minimal`
Expected: PASS.
- [ ] **Step 5: Commit and push**
Commit message: `fix(a11y): harden keyboard focus rings, ARIA states, live regions, and reduced-motion support`

---

### Task 9: UI & Accessibility Regression Tests + Documentation (Commits 18–19)

**Files:**
- Modify: `tests/Grail.Tests/WebIntegrationTests.cs`
- Modify: `README.md`
- Commit: `docs/superpowers/specs/2026-12-03-grail-rebuild-and-redesign-design.md`, `docs/superpowers/plans/2026-12-03-grail-rebuild-and-redesign.md`

**Interfaces:**
- Produces: Automated integration tests covering CSP-safe theme initialization, theme toggle control, live region, skip link, and simplified nav; updated `README.md`; clean final `git status` and `origin/main` fully pushed.

- [ ] **Step 1: Add `AppShell_IncludesCspSafeThemeScriptToggleAndA11yLandmarks` test to `tests/Grail.Tests/WebIntegrationTests.cs`**

Assert on `GET /`:
- Response `Content-Security-Policy` header contains `script-src 'self'` and does NOT contain `'unsafe-inline'` in `script-src`
- HTML contains `theme-init.js`
- HTML contains `data-theme-toggle`
- HTML contains `id="grail-live-region"` and `aria-live="polite"`
- HTML contains `class="grail-skip-link"` and `href="#grail-main"`

- [ ] **Step 2: Run full test suite and verify all tests pass**
Run: `export PATH="$HOME/.dotnet:$PATH" && dotnet test --nologo -v normal`
Expected: All tests PASS with 0 failures.

- [ ] **Step 3: Commit tests and push (Commit 18)**
Commit message: `test(ui): add regression tests for theme toggle, CSP, and accessibility landmarks`

- [ ] **Step 4: Update `README.md` with design system, Light/Dark theme, accessibility highlights, and setup notes; commit `README.md` + design/plan docs (Commit 19)**
Commit message: `docs: update README with Charcoal & Gold design system, accessibility features, and project docs`
Run: `git push origin main`

- [ ] **Step 5: Final hygiene & GitHub verification**
Run:
```bash
git status
git log --oneline -n 25
git ls-files | grep -E '\.(db|db-wal|db-shm)$|(^|/)(bin|obj|\.omagy|\.agents)/' || echo "CLEAN"
```
Expected: Clean working tree, 19 conventional commits on `origin/main`, `CLEAN` (zero forbidden files tracked), and all tests passing.
