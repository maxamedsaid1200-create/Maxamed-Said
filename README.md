# DSMNETWORK — Content Publishing Platform

DSMNETWORK (DeepScope Media Network) is a full-stack content publishing website built with **ASP.NET Core 10 MVC**, **Entity Framework Core**,
**PostgreSQL (hosted on Supabase)** and **Bootstrap 5**. It has a public website organised around four sections — **Programs**,
**Topics**, **Regions** and **Events** — and a secure admin dashboard at `/admin` where all content is created,
edited, published and deleted.

---

## Features

**Public website**

- Homepage with hero, featured content, latest programs, featured topics, regions, upcoming events and an About strip — all loaded from the database.
- Programs → program details → all episodes → episode page with an embedded YouTube/Vimeo player and previous/next navigation.
- Topics with category pages, tag pages, reading time, author box, related topics and share links (X, Facebook, LinkedIn, WhatsApp, email, copy link).
- Regions grouped by type (global, continent, regional group, country) with nesting (e.g. *Africa → Horn of Africa → Somalia*). A region page also shows content linked to its sub-regions.
- Events split automatically into upcoming / past from their dates, with “Add to calendar” (.ics) and registration links.
- Search across all four sections with filters for content type, category, region and publication date, plus server-side pagination.
- SEO: clean slugs, page titles, meta descriptions, Open Graph tags, canonical URLs, `/sitemap.xml`, `/robots.txt`, lazy-loaded images.
- Responsive design built on a small design system (CSS variables for colours, type, spacing, radius, shadows and widths).

**Admin dashboard (`/admin`)**

- **Public accounts:** visitors can sign up (`/account/register`) and sign in (`/account/login`) with their email address, edit their profile and change their password. They get the `Member` role and cannot open the admin dashboard; the admin lists and removes them under **Members**. E-mail addresses are not verified yet (no e-mail sender is configured).
- Sign-in with a username and password through ASP.NET Core Identity (hashed passwords, lockout after 5 failed attempts), change password, sign out.
- Dashboard: totals, published/draft/archived counts per type, recent activity, upcoming events, unread messages.
- Full CRUD for Programs, Episodes, Topics, Regions, Events, Categories, Tags and Authors, plus a contact-message inbox.
- Search, status/category/program filters and pagination on every list.
- Draft → Published → Archived workflow, one-click publish/unpublish, scheduled publishing (future publication date), featured flag.
- Preview: administrators can open draft/archived content on the public site with a “Preview” banner (hidden from everyone else and marked `noindex`).
- Image management: upload (validated by extension, MIME type, file signature and 5 MB size limit; stored with unique names in `wwwroot/uploads`), pick from the media library, or remove; live preview in the form; fallback artwork when no image is set.
- Region and tag pickers, new tags typed inline, automatic slug generation, character counters and confirmation dialogs for deletes.

---

## Technology

| Layer | Choice |
|---|---|
| Framework | ASP.NET Core 10 MVC with Razor views |
| Data | Entity Framework Core 10 + PostgreSQL via Npgsql, hosted on Supabase |
| Auth | ASP.NET Core Identity with an `Administrator` role |
| UI | Bootstrap 5, Bootstrap Icons, custom CSS (`wwwroot/css/site.css`, `admin.css`), small vanilla JS files |

---

## Project structure

```
dsmnetwork/                         ← solution folder (dsmnetwork.slnx, dotnet-tools.json, README.md)
└── dsmnetwork/                     ← web project
    ├── Areas/Admin/Views/    Admin views (layout, sidebar, lists, forms, sign-in)
    ├── Controllers/          Public controllers (Home, Programs, Topics, Regions, Events, Search, Seo)
    │   └── Admin/            Admin controllers (one per module + Account, Dashboard, Messages)
    ├── Data/                 ApplicationDbContext, SeedData, Migrations/
    ├── Helpers/              Query helpers, safe text formatter, video embed helper, display helpers
    ├── Models/               Entities (MediaProgram, ProgramEpisode, Topic, Region, Event, Category, Tag, Author, …)
    ├── Services/             ContentService (slugs, region tree), ImageService (uploads, media library)
    ├── ViewModels/           Public page models and admin form models
    ├── Views/                Public views and shared partials (cards, pagination, navigation, footer)
    └── wwwroot/              css, js, images (placeholder artwork), uploads (created on first upload)
```

> The program entity is called `MediaProgram` in code (table name `Programs`) so that it does not clash with the
> application's own `Program` entry-point class.

---

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (a newer SDK that can target `net10.0` also works)
- A PostgreSQL database — this project uses a **Supabase** project. Any PostgreSQL 14+ server also works.

### ⚠️ Windows Smart App Control

If **Smart App Control** is turned on (Windows Security → App & browser control), Windows blocks locally built,
unsigned `.dll` files. Both `dotnet run` and `dotnet ef` then fail with:

```
Could not load file or assembly '...\dsmnetwork.dll'. An Application Control policy has blocked this file. (0x800711C7)
```

This is a Windows security setting, not a bug in the project. To develop .NET applications on that machine you need
to turn Smart App Control off (Windows Security → App & browser control → Smart App Control settings → Off), or run
the project on another machine, VM or container. Note that on some Windows versions Smart App Control cannot be
switched back on without resetting Windows, so decide deliberately.

---

## Getting started

All commands are run from the **solution folder** (the folder that contains `dsmnetwork.slnx`).

### 1. Restore packages and tools

```powershell
dotnet restore
dotnet tool restore
```

`dotnet tool restore` installs the project-local `dotnet-ef` tool listed in `dotnet-tools.json`.

### 2. Connect the database (Supabase)

The connection string is **never stored in the project files** (`appsettings.json` leaves it empty).

1. In Supabase open your project → **Connect** → choose **Session pooler** (port 5432). The direct connection
   needs IPv6 and the transaction pooler (port 6543) does not suit migrations.
2. Convert the URI it shows (`postgresql://USER:PASSWORD@HOST:5432/postgres`) into this form and save it as a
   user secret (development) — URL-encoded characters in the password must be decoded, e.g. `%23` → `#`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=aws-0-REGION.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.PROJECTREF;Password=YOUR-PASSWORD;SSL Mode=Require;Maximum Pool Size=10;Timeout=30" --project dsmnetwork
```

On a server use the environment variable `ConnectionStrings__DefaultConnection` instead.
If you reset the database password in Supabase, run the command again with the new password.

**Security:** all tables are created in a private PostgreSQL schema called `app`. Supabase's auto-generated
REST/GraphQL API only exposes the `public` schema, so the `anon` / `authenticated` API keys cannot read or change
the site's data. Do not add `app` to *Settings → API → Exposed schemas*. The site itself connects as the
`postgres` user through the connection string, and the `anon` and `service_role` keys are not used.

### 3. Create / apply migrations

The migration in `dsmnetwork/Data/Migrations` is applied automatically when the application starts. You can also apply
it manually:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet ef database update --project dsmnetwork
```

After changing an entity, add a migration with a descriptive name, for example:

```powershell
dotnet ef migrations add AddEventCapacity --project dsmnetwork --output-dir Data/Migrations
```

### 4. The first administrator

Administrators sign in with a **username** and password. On start-up the app creates the `Administrator` role
and, if the account does not exist yet, an administrator from the `Admin` configuration section
(`UserName`, `Password` and an optional `Email`):

- **Development:** `dsmnetwork/appsettings.Development.json` sets the username (`admin`); the password is kept out of
  the repository in user secrets: `dotnet user-secrets set "Admin:Password" "your-password" --project dsmnetwork`.
  Once the account exists, change its password from the user menu → **Change password**.
- **Production:** the default `appsettings.json` has no password, so no account is created until you provide one
  through user secrets or environment variables — never commit a real password:

```powershell
dotnet user-secrets init --project dsmnetwork
dotnet user-secrets set "Admin:UserName" "admin" --project dsmnetwork
dotnet user-secrets set "Admin:Password" "a-long-unique-passphrase-2027" --project dsmnetwork
```

or, on a server: `Admin__UserName` and `Admin__Password` environment variables. Passwords need at least 8
characters with letters and a digit; use a long, unique password on any public server. Once the account exists
you can remove the password from configuration — the seed never overwrites an existing account's password.

### 5. Run

```powershell
dotnet run --project dsmnetwork
```

Open the URL printed in the console (by default <http://localhost:5027>, or <https://localhost:7215> with the
`https` launch profile).

On an empty database the app seeds realistic sample content: 5 programs (one draft) with episodes, 12 topics
(including one draft and one archived example), 8 nested regions, 6 events (upcoming and past), categories, tags,
authors and a sample contact message. Set `"Seed": { "SampleContent": false }` to start with an empty site.

### 6. Admin dashboard

Go to **`/admin`** (you are redirected to `/admin/account/login`) and sign in with the administrator username
and password.

---

## Deploying to Render

The repository contains a `Dockerfile`, so Render builds and runs the site as a Docker web service.

1. Render → **New → Web Service** → connect the GitHub repository.
2. **Language:** `Docker` · **Branch:** `main` · **Root Directory:** leave empty · **Dockerfile Path:** `./Dockerfile`.
3. **Environment Variables → Add from .env**, then paste or upload a file like this (quote the connection string):

```
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
PORT=8080
ConnectionStrings__DefaultConnection="Host=aws-0-REGION.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.PROJECTREF;Password=YOUR-PASSWORD;SSL Mode=Require;Maximum Pool Size=10;Timeout=30"
Admin__UserName=admin
Admin__Password=YOUR-ADMIN-PASSWORD
```

4. **Deploy web service.** On start-up the app applies any pending migrations to Supabase.

Notes:
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` lets the app know it is behind Render's HTTPS proxy (secure cookies,
  https links in the sitemap and canonical tags).
- Sign-in keys are stored in the database (`DataProtectionKeys` table), so administrators stay signed in when the
  free instance sleeps or a new version is deployed.
- Render's disk is temporary: **images uploaded through the admin are lost on every redeploy or restart.** Use
  images from the media library, or move uploads to Supabase Storage or a Render persistent disk for production.

## Editing content

- **Status:** *Draft* and *Archived* content is only visible in the admin. *Published* content appears on the site
  once its publication date (UTC) is reached, so a future date schedules it.
- **Preview:** use the eye icon in any list (or the Preview button on the edit page) to see unpublished content on
  the real page.
- **Episodes** are public only when both the episode and its program are published.
- **Video:** paste a normal YouTube or Vimeo link; it is converted to an embed automatically. Other links are shown
  as an external “Watch” button. Videos are embedded, not hosted.
- **Text formatting** (topics, descriptions): blank line = new paragraph, `## Heading`, `### Sub-heading`,
  `- bullet`, `1. numbered`, `> quote`, `**bold**`, `*italic*`, `[link](https://…)`. HTML is always escaped.
- **Images:** JPG, PNG, GIF or WebP up to 5 MB. Uploads are added to the media library and can be reused.
- **Regions:** set *Part of* to nest regions; content linked to a country also appears on its parent regions.

## Site settings

`dsmnetwork/appsettings.json` → `Site` holds the site name, description, contact email/phone/address and social links
shown in the footer and on the contact page. The social links ship pointing at the platforms' home pages —
replace them with your own profile URLs (or remove a line to hide that icon).

## Public routes

| Page | URL |
|---|---|
| Home / About / Contact / Privacy | `/`, `/about`, `/contact`, `/privacy` |
| Programs | `/programs`, `/programs/category/{slug}`, `/programs/{slug}`, `/programs/{slug}/episodes`, `/programs/{slug}/episodes/{number}` |
| Topics | `/topics`, `/topics/category/{slug}`, `/topics/tag/{slug}`, `/topics/{slug}` |
| Regions | `/regions`, `/regions/{slug}` |
| Events | `/events`, `/events/upcoming`, `/events/past`, `/events/{slug}`, `/events/{slug}/calendar.ics` |
| Accounts | `/account/register`, `/account/login`, `/account/profile`, `/account/password` |
| Search | `/search?q=…&type=…&category=…&region=…&from=…&to=…` |
| SEO | `/sitemap.xml`, `/robots.txt` |
| Admin | `/admin` |

## Security notes

- The database connection string is kept in user secrets / environment variables, not in source files.
- Tables live in the private `app` schema, which Supabase's public Data API does not expose.
- All admin controllers require the `Administrator` role; public users cannot reach admin actions.
- Every POST is protected by an anti-forgery token (global `AutoValidateAntiforgeryToken` filter).
- Forms use dedicated view models (no over-posting), with server-side validation and unique-slug checks.
- Uploaded files are checked by extension, MIME type and magic-number signature, renamed with a GUID and stored
  under `wwwroot/uploads`; SVG and executable uploads are rejected.
- User-entered text is HTML-encoded; the formatter only emits a fixed set of safe tags. Video iframes are limited
  to YouTube (privacy-enhanced mode) and Vimeo.
- Security headers: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`; HSTS outside development.

## Known limitations

- Dates are stored and compared in UTC and shown as entered; there is no per-event time-zone handling.
- Uploaded images are stored on the web server in `wwwroot/uploads`, not in Supabase Storage.
- Fonts (Google Fonts) and icons (Bootstrap Icons) load from public CDNs; the site still works offline with
  system fonts but icons will be missing.
- No video hosting, ticketing or payments (by design).
