# Architecture

> Karar verilmiş mimari (bootstrap, 2026-12-20). Gerekçe: `docs/decisions/0001-modular-monolith-clean-cqrs.md`.

## System overview
Şirket Karnesi tek deploy edilen bir **.NET 10 modüler monolit**tir: Clean Architecture katmanları
(Domain → Application → Infrastructure → API), Application'da CQRS ve dikey alan modülleri. Tek PostgreSQL 18
veritabanı, **satır bazlı kiracı izolasyonu** (her iş tablosunda `tenant_id`, EF Core global filtresi), Redis 8
yalnızca karne agregasyonları için önbellek. React 19 SPA iç API'yi kullanır; müşteriye açık public teklif
onayı ayrı bir API modülüdür. Hedef ölçek (kurum başına ≤10 kullanıcı, ≤2.000 teklif/yıl) mikroservisi
gerektirmez — ADR 0001.

## Solution layout
```
src/Karne.Domain           zincir kuralları, Money, YearMonth, durum makineleri — çerçevesiz
src/Karne.Application      CQRS komut/sorgular, pipeline, port arayüzleri
src/Karne.Infrastructure   EF Core/Npgsql, Redis, e-posta, Excel okuyucu, OTel
src/Karne.Api              iç API (JWT) — host
src/Karne.PublicApi        token'lı anonim teklif görüntüleme/onay — ayrı modül
web/                       React 19 + TS + Vite SPA
tests/                     Domain, Application, Architecture, Integration testleri
deploy/                    docker-compose (PostgreSQL, Redis, Grafana LGTM), k6 senaryoları
```

## CQRS pipeline
Her komut/sorgu kendi dispatcher'ımızdan geçer (MediatR kullanılmaz — ticari lisans):
**doğrulama → yetki (RBAC) → tenant bağlamı → telemetri → (sorgularda) önbellek**. Yazan komutlar
ilgili tenant+dönem önbellek anahtarlarını aynı pipeline'da geçersiz kılar.
Komutlar: `OpenQuote`, `AddRevision`, `ConcludeQuote`, `RecordCollection`, `UpdateTarget`, …
Sorgular: `GetScorecard`, `GetPipeline`, `GetRevenuePlan`, …

## Modules / components and ownership

| Module | Single responsibility | Owns |
|---|---|---|
| Kurum ve Kimlik (`Identity`, `Tenancy`) | Kurum, kullanıcı, rol, giriş, tenant çözümleme | Organization, User, rol atamaları, yenileme token'ları |
| Müşteri (`Customers`) | Hafif müşteri kartı | Customer |
| Teklif (`Quotes`) | Teklif yaşam döngüsü, revizyon zinciri, public bağlantı | Quote, QuoteRevision, PublicLink, onay kaydı |
| İş ve Gelir (`Jobs`, `Revenue`) | İş, dağıtım şablonları, gelir planı, tahsilat | Job, RevenueLine |
| Gider (`Expenses`) | Gider girişi, tekrarlı gider önerisi | Expense, gider kategorileri |
| Hedef (`Targets`) | Ay hedefleri ve tarihçesi | Target, hedef sürümleri |
| Karne (`Scorecard`) | Hesaplanan görünüm ve projeksiyon | — (yalnız okuma; Redis önbelleği) |
| İçe Aktarım (`Import`) | Excel'den müşteri, açık teklif, gider aktarımı | — (diğer modüllerin komutlarını çağırır) |
| Denetim (`Audit`) | Olay ve güvenlik olayı kaydı | EventLog |
| Public (`Karne.PublicApi`) | Token'lı teklif görüntüleme/onay ucu | — (Quotes'un dar arayüzünü çağırır) |

## Communication rules
- Modüller aynı süreç içinde birbirinin **Application arayüzünü** doğrudan çağırır. Örnek: `ConcludeQuote`
  (kazanıldı) aynı transaction içinde `Jobs` modülünden iş açar. Mesaj kuyruğu/broker yoktur.
- Bir modül başka bir modülün verisine **yalnızca onun komutu üzerinden yazar**. `Scorecard` okuma tarafında
  diğer modüllerin tablolarını sorgulayabilir.
- `tenant_id` hiçbir zaman istek gövdesinden alınmaz; yalnızca JWT claim'inden (iç API) ya da public
  token çözümlemesinden (PublicApi) gelir.
- Web uygulaması yalnızca `Karne.Api` ile, public onay sayfası yalnızca `Karne.PublicApi` ile konuşur.

## Forbidden dependencies (make them testable)
Hepsi `tests/Karne.Architecture.Tests` (NetArchTest) ile CHECK içinde doğrulanır:
1. `Karne.Domain` hiçbir projeye ve hiçbir çerçeveye (EF Core, ASP.NET Core, StackExchange.Redis, …) bağımlı değildir.
2. `Karne.Application`, `Karne.Infrastructure`'a, `Karne.Api`'ye ve `Karne.PublicApi`'ye bağımlı değildir.
3. Bir modül başka bir modülün entity'lerine/DbSet'lerine yazmaz; yalnızca onun public Application arayüzünü kullanır (`Scorecard` sorguları hariç, salt okuma).
4. `Karne.PublicApi`, `Karne.Api`'ye ve iç kimlik doğrulama tiplerine referans vermez; yalnızca teklif görüntüleme/onay arayüzünü çağırır.
5. `IgnoreQueryFilters` yalnızca izin verilen iki yerde kullanılır: kiracı bağlamından önce çalışan kimlik sorguları
   (`src/Karne.Infrastructure/Identity/CredentialStore.cs` — giriş, yenileme, oturum geçerliliği; plan 0001 Risk 1) ve public token
   çözümleme (henüz yok). Başka her kullanım `RequestTests.IgnoreQueryFilters_IsUsedOnlyInAllowedFiles` tarafından reddedilir.
6. Her komut ve sorgu bir yetki niteliği taşır (varsayılan reddetme); taşımayan tip mimari testi kırar.

## Deliberately out of scope
Mikroservis, mesaj kuyruğu, ayrı okuma veritabanı, SSR, on-prem kurulum, dış API, muhasebe entegrasyonu,
çoklu para birimi, teklif PDF'i, SSO (brief §11: v2/v3).
