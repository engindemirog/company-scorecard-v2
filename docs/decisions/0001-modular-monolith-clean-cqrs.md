# ADR 0001 — Modüler monolit, Clean Architecture + CQRS, satır bazlı kiracı izolasyonu

- Status: Accepted
- Date: 2026-12-20

## Context
Şirket Karnesi çok kiracılı bir SaaS'tır; hedef ölçek kurum başına ≤10 kullanıcı ve ≤2.000 teklif/yıl,
karne <2 sn (brief §7). Brief §8 Clean Architecture + CQRS, tek veritabanı + satır bazlı izolasyon ve
public teklif onayı için ayrı bir modül ister. Ekip küçüktür; ürün aynı zamanda bir kursun vaka ürünüdür,
yani mimarinin okunabilir ve testle denetlenebilir olması önemlidir. Bootstrap görüşmesinde (2026-12-20) karar verildi.

## Decision
Tek deploy edilen bir .NET 10 **modüler monolit** kuruyoruz: Domain → Application (CQRS, kendi pipeline'ımız)
→ Infrastructure → Api katmanları, ayrı `Karne.PublicApi` modülü, tek PostgreSQL'de `tenant_id` + EF Core
global filtresiyle satır bazlı izolasyon; modül sınırları NetArchTest mimari testleriyle CHECK'te zorlanır.

## Consequences
- **Kazandırdıkları:** tek deploy, tek transaction (teklif kazanıldı → iş açıldı atomik), basit yerel ortam;
  katman ve modül kuralları testle denetlenir; kiracı izolasyonu tek bir yerde (global filtre + pipeline) uygulanır.
- **Maliyetleri:** modül sınırları derleyici değil test tarafından korunur — disiplin gerekir; satır bazlı
  izolasyonda tek bir eksik filtre (ör. ham SQL) sızıntıdır — bu yüzden izolasyon paketi her PR'da koşar;
  bir modülü ayrı servise ayırmak ileride ek iş gerektirir.
- Kendi CQRS dispatcher'ımızı yazmak ~100 satırlık bakım yüküdür; karşılığında ticari lisans riski yoktur.

## Alternatives considered
- **Mikroservisler:** bu ölçekte dağıtık transaction, ağ hataları ve operasyon yükü getirir; hiçbir ihtiyaç bunu gerektirmiyor.
- **Kiracı başına şema / veritabanı:** izolasyonu güçlendirir ama migrasyon, bağlantı havuzu ve maliyeti kiracı sayısıyla çarpar; brief satır bazlı modeli seçti.
- **MediatR:** ticari lisansa geçti; ihtiyacımız olan pipeline küçük.
- **Katmansız (vertical slice only):** brief'in Domain'i çerçevesiz tutma kuralını zorlamayı zorlaştırır.

## Revisit triggers
- Kurum başına kullanıcı/veri hedefin 10 katına çıkarsa veya karne p95 hedefi önbellekle tutturulamıyorsa.
- Bir müşteri sözleşmesi fiziksel veri ayrımı (ayrı DB) isterse.
- Bir modülün bağımsız ölçeklenmesi veya ayrı ekip tarafından deploy edilmesi gerekirse.
