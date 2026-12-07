# THE GRAIL

**THE GRAIL** is an interactive game development encyclopedia, multi-engine cheatsheet, visual scene architecture viewer, 60Hz playable mechanic sandbox, and downloadable starter project repository built with **C#**, **ASP.NET Core Blazor Web App (.NET 10 LTS)**, **Entity Framework Core**, and **Supabase PostgreSQL** (with **SQLite WAL + FTS5** fallback for offline local development and tests).

> *"Everything you need to build a game, in one place."*

---

## Features Implemented

- **Codex (`/learn/*`, `/resources/patterns`, `/resources/debugging`):**
  - **7 Programming Languages:** C#, C++, GDScript, Lua, JavaScript, Python, GLSL
  - **4 Game Engines:** Unity, Godot 4, Unreal Engine 5, MonoGame
  - **Core Disciplines:** Graphics & Rendering, Game Mathematics, Game Architecture, Design Patterns, Debugging Reference
- **Mechanics Library (`/build/mechanics`):**
  - 10 standardized gameplay mechanics (2D Platformer Movement, 2D Top-Down Movement, 3D First-Person, 3D Third-Person, Jumping & Double Jumping, Dash & Sprint, Finite State Machine, Health & Damage, Projectile System, Enemy Patrol & Chase) with engine-specific code, scene hierarchies, setup notes, common mistakes, and variations.
- **Visual Scene Blueprints (`/build/blueprints`):**
  - Interactive expandable node hierarchy tree and live component/property inspector across Godot, Unity, and Unreal Engine.
- **Interactive Browser Demonstrations & User Code Sandbox (`/build/demos`, `/build/sandbox`):**
  - 5 playable 60Hz HTML5 `<canvas>` simulations (Playable Platformer Controller, Top-Down Movement, Finite State Machine Visualizer, AABB & Swept Collision Lab, Smooth Camera Follow & Trauma Shake) with live parameter sliders, keyboard + touch controls, and `prefers-reduced-motion` trauma clamping.
  - Multi-language live **User Code Sandbox** supporting Top-Down, Platformer, and 3D modes across C#, GDScript, C++, Lua, JavaScript, and Python.
- **Project Forge (`/resources/forge`):**
  - Downloadable, validated ZIP starter archives for 8 templates (Godot 2D Platformer, Unity 2D Platformer, Godot Top-Down, Unity Top-Down, Unity Third-Person, Unreal Third-Person, C# Finite State Machine, MonoGame Basic Project) with deterministic `.meta` GUIDs, Windows reserved-name blocking, and `README.md` + `LICENSE` included.
- **Global FTS5 Search & Personalization (`/search`, `Ctrl+K`, `/personal/*`):**
  - SQLite FTS5 full-text search with `C#`/`C++` token normalization, category/engine/language/difficulty filters, SQLite-backed Bookmarks, and Recently Viewed history.

---

## Design System & Accessibility

- **Tailwind CSS v4 + Charcoal & Warm Gold Theme:** Compiled via `@tailwindcss/cli` (`src/Grail.Web/Styles/app.css` → `wwwroot/css/tailwind.css`) with custom `@theme` tokens matching the calm technical reference palette (`#0B0D10` / `#181D24` / `#F0F0EC` / `#C5A45D`) and a persisted **Light / Dark theme toggle** (`localStorage` + `prefers-color-scheme`) initialized before first paint via CSP-safe external `theme-init.js`.
- **Reading Ergonomics:** Inter + JetBrains Mono typography, `16px` base scale, `72ch` prose reading measure, high-contrast syntax highlighting, and scrollable code blocks with live-region copy feedback.
- **WCAG 2.2 AA Accessibility:** Keyboard-accessible disclosure dropdown navigation, `Ctrl+K` command palette and mobile drawer focus trapping/restoration, skip-to-content link, `aria-live="polite"` announcements, 44px mobile tap targets, and `prefers-reduced-motion` support across CSS and `<canvas>` simulations.

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (verified on `10.0.404`)
- [Node.js 20+](https://nodejs.org/) *(optional — only needed to rebuild `wwwroot/css/tailwind.css` after editing Tailwind classes)*

---

## Installation & Launch

```bash
# 1. Restore dependencies
dotnet restore

# 2. (Optional) Rebuild Tailwind CSS v4 bundle after editing Razor/CSS
cd src/Grail.Web && npm install && npm run build:css && cd ../..

# 3. Build the solution
dotnet build

# 4. Run the automated test suite (xUnit, bUnit, WebApplicationFactory)
dotnet test

# 5. Launch THE GRAIL web application
dotnet run --project src/Grail.Web
```

On first launch without `DATABASE_URL`, `GrailDbInitializer` automatically applies EF Core SQLite migrations, seeds the knowledge base into `grail.db`, and builds the `GlobalSearchFts` virtual table.

---

## Supabase PostgreSQL & Live Deployment

1. **Database Schema & RLS:**
   - The full idempotent PostgreSQL schema, GIN full-text index (`SearchDocuments`), foreign-key relationships (`MechanicImplementations -> Mechanics`, `Bookmarks -> BookmarkCollections`), and Row Level Security (`ENABLE ROW LEVEL SECURITY` + `anon`/`authenticated` policies) are defined in [supabase/001_schema_and_rls.sql](supabase/001_schema_and_rls.sql).
   - When `DATABASE_URL` points to PostgreSQL, `GrailDbInitializer` also ensures the schema, RLS policies, seed data, and PostgreSQL full-text search index are ready on startup (using `DIRECT_URL` when provided).
2. **Environment Variables (never commit `.env` or secret keys):**
   - Copy `.env.example` to `.env` or configure these variables in your hosting provider:
     - `DATABASE_URL`: Supabase transaction-mode pooler (`port 6543`, `?pgbouncer=true`)
     - `DIRECT_URL`: Supabase session-mode pooler (`port 5432`) for schema bootstrap
     - `SUPABASE_URL`: Your Supabase project URL
     - `SUPABASE_PUBLISHABLE_KEY`: Public publishable/anon key (used by `/account` for Supabase Auth; never place `SUPABASE_SECRET_KEY` in the app)
3. **Render Deployment (Blazor Interactive Server via Docker):**
   - A Render Blueprint [render.yaml](render.yaml) and multi-stage [Dockerfile](Dockerfile) are included at the repository root (`region: singapore`, `PORT=10000`, `ForwardedHeaders` configured for TLS-terminating reverse proxies & WebSockets/SignalR, and SignalR `ReconnectModal` enabled).
   - In Render, choose **New → Blueprint** (or **New → Web Service** with Docker), connect the GitHub repo, and supply the secret env vars (`DATABASE_URL`, `DIRECT_URL`, `SUPABASE_PUBLISHABLE_KEY`).
   - Health check endpoint: `GET /api/health` verifies live database connectivity.

---

## Project Structure

```text
TheGrail.slnx
├── src/
│   ├── Grail.Core/             # Domain entities, enums, repository & service contracts
│   ├── Grail.Application/      # DTOs, FTS5 query sanitizer, syntax highlighter, dashboard service
│   ├── Grail.Infrastructure/   # EF Core 10, SQLite WAL interceptor, migrations, FTS5 search, Forge ZIP builder, seed data
│   └── Grail.Web/              # Blazor Web App (.NET 10), Static SSR pages, InteractiveServer Forge, Minimal APIs, Canvas JS
└── tests/
    └── Grail.Tests/            # xUnit unit tests, bUnit component tests, WebApplicationFactory integration tests
```

---

## Development Notes

- **EF Core Migrations:** Local tool `dotnet-ef` (`10.0.15`) is configured in `dotnet-tools.json`. To add a migration:
  ```bash
  dotnet tool run dotnet-ef migrations add <Name> --project src/Grail.Infrastructure --startup-project src/Grail.Infrastructure --output-dir Persistence/Migrations
  ```
- **Security:** Markdig runs with `.DisableHtml()` and URI scheme filtering; strict CSP (`script-src 'self'`) is enforced in `Program.cs`; Project Forge validates project names against Windows reserved device names and blocks path traversal.
