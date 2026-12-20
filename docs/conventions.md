# Conventions

> Yalnızca gerçek kurallar: her kural ya araçla zorlanır (tercih edilen) ya da incelemede kontrol edilir.

## Language
- Chat language (interviews, sessions): Turkish (`tr`)
- Document language (docs/, specs, plans, ADRs, review and verify reports): Turkish (`tr`)
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: English. UI metinleri Türkçe (kaynak dosyalarından).
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.

## Language & framework versions
| Alan | Sürüm |
|---|---|
| .NET SDK / runtime | 10 (LTS) — `global.json` ile sabit, `rollForward: latestFeature` |
| C# | 14 · `Nullable` enable · `TreatWarningsAsErrors` true |
| ASP.NET Core / EF Core / Npgsql | 10.x |
| Doğrulama | FluentValidation |
| CQRS | Kendi dispatcher + pipeline'ımız (MediatR yok) |
| Node | 26 (LTS) · paket yöneticisi pnpm 11 (`packageManager` alanı ile sabit) |
| Frontend | React 19 · TypeScript 6 (strict; typescript-eslint TS 7 desteklemediği için) · Vite 8 · TanStack Query 5 · React Router 7 |
| Veri | PostgreSQL 18 · Redis 8 (Docker imajları sürümle etiketli, `latest` yasak) |
| Gözlemlenebilirlik | OpenTelemetry .NET SDK → OTLP → Grafana LGTM (yerel) |
| Yük testi | k6 (Docker imajı `grafana/k6:1.8.3`) |
| Test | xUnit v3 (MTP) · Shouldly · FsCheck · NetArchTest · Testcontainers (PostgreSQL 18) · Vitest 5 · Testing Library · MSW 3 · vitest-axe |
NuGet sürümleri `Directory.Packages.props` (Central Package Management) ile, npm sürümleri `pnpm-lock.yaml` ile sabittir.

## Naming
- Kod tanımlayıcıları İngilizce ve `docs/domain.md` sözlüğüne bağlı: `Quote`, `QuoteRevision`, `Job`,
  `RevenueLine`, `Collection`, `Expense`, `Target`, `Scorecard`. Sözlükte olmayan alan terimi uydurulmaz.
- Komutlar emir kipinde: `OpenQuote`, `AddRevision`, `ConcludeQuote`, `RecordCollection`, `UpdateTarget`.
  Sorgular `Get…`: `GetScorecard`, `GetPipeline`, `GetRevenuePlan`. Handler: `<Name>Handler`, doğrulayıcı: `<Name>Validator`.
- Klasörler modül + özellik: `Application/Quotes/OpenQuote/…`.
- C#: .NET isimlendirme varsayılanları (`.editorconfig`). TS: bileşenler `PascalCase.tsx`, hook'lar `useX.ts`.
- Testler: `Method_Durum_Beklenen` (ör. `Conclude_WhenLostWithoutReason_ReturnsValidationError`); React: `X.test.tsx`.
- Branch ve commit: `docs/git.md`.

## Error handling
- Beklenen hatalar (doğrulama, kural ihlali, bulunamadı, çakışma) Domain/Application'da `Result<T>` olarak döner;
  exception yalnızca beklenmedik durumlar içindir. Kontrol akışı için exception fırlatılmaz.
- API hataları **RFC 9457 ProblemDetails**; yanıtta stack trace, SQL, iç tip adı yoktur — yalnızca `traceId`.
- Başka kiracıya ait ya da yetkisi olmayan kayıt → **404** (403 değil; varlık sızdırılmaz).
- Beklenmedik exception merkezi middleware'de loglanır (OTel), kullanıcıya genel mesaj döner.

## Data rules
- **Para:** `Money` değer nesnesi; tutar **tam sayı kuruş** (`long`, DB'de `bigint`) + kurum para birimi.
  `double`/`float`/`decimal` ile para hesabı yasak (`decimal` yalnızca biçimlendirme/girişte ara adım).
  Arayüzde kuruş varsayılan olarak gösterilmez; girişte bin ayracı.
- **Yuvarlama:** N eşit taksitte kalan kuruşlar son taksite eklenir; satır toplamı = sözleşme tutarı (BR-9).
- **Dönem:** `YearMonth` değer nesnesi, `YYYY-AA`.
- **Zaman:** zaman damgaları UTC (`DateTimeOffset`, DB'de `timestamptz`). Gün/dönem hesapları kurum saat
  diliminde (v1 varsayılanı `Europe/Istanbul`). "Şimdi" yalnızca `TimeProvider` üzerinden.
- **Kimlikler:** DB anahtarı UUIDv7. İş kimlikleri kurum başına sıralı: `TKF-YYYY-NNN`, `İŞ-NNN`
  (kodda/URL'de ASCII `IS-NNN`, arayüzde `İŞ-NNN`).
- **Kiracı:** her iş tablosunda `tenant_id uuid NOT NULL`; EF global filtresi zorunlu.
- **Salt ekleme tabloları** (QuoteRevision, EventLog, onay kaydı, hedef sürümleri): UPDATE/DELETE yok.

## Known traps
- EF Core global filtresi ham SQL'i (`FromSql…`, `ExecuteSql…`) kapsamaz — ham SQL'de `tenant_id` koşulu elle yazılır ve incelemede işaretlenir — from bootstrap 2026-12-20.
- `DateTime.Now` / `DateTime.UtcNow` yasak — `TimeProvider` enjekte edilir, testlerde `FakeTimeProvider` — from bootstrap 2026-12-20.
- Redis anahtarında tenant ve dönem eksikse kiracılar arası sızıntı olur — anahtar yalnızca tek bir `CacheKeys` yardımcısıyla üretilir: `karne:{tenantId}:{yyyy-MM}:{metric}` — from bootstrap 2026-12-20.
- Web Crypto `randomUUID` ve `navigator.locks` yalnız güvenli bağlamda (HTTPS/localhost) var; LAN üzerinden düz HTTP ile açılan sayfada yoktur — her kullanımda yedek yol zorunlu (`getRandomValues`, kilitsiz akış) — from spec 0001 review round 2 (L-1), 2026-12-20.

## Enforced by tooling
- Derleyici: nullable, `TreatWarningsAsErrors`, .NET analyzer'ları (`AnalysisLevel latest-recommended`).
- `dotnet format --verify-no-changes` (`.editorconfig`).
- Mimari testleri (NetArchTest): `docs/architecture.md` "Forbidden dependencies" 1–6.
- TS: `tsc --noEmit` (strict), ESLint, Prettier `--check`.
- Bağımlılık açıkları: `dotnet list package --vulnerable --include-transitive`, `pnpm audit --prod` (High/Critical → kırmızı).
