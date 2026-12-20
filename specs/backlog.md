# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Fiyatlama modeli (kurum başı sabit mi, kullanıcı başı mı) — Source: bootstrap 2026-12-20 (brief §12) — Severity: Info
  — Recommendation: satış kararı; v1 kodunu etkilemez, faturalama spec'inden önce karara bağlanmalı — Deferred by: Engin Demirog, 2026-12-20, ürün/satış kararı
- **B-2** — Public onayın hukuki değeri (sipariş teyidi; e-imza değil) — Source: bootstrap 2026-12-20 (brief §12) — Severity: Medium
  — Recommendation: public onay spec'inin SHIP'inden önce hukuk görüşü; v1 ekranda "sipariş teyidi; e-imza değildir" notu (BR-14) — Deferred by: Engin Demirog, 2026-12-20, hukuk görüşü bekleniyor
- **B-3** — Rate limit eşikleri ve token ömrünün kalibrasyonu — Source: bootstrap 2026-12-20 (brief §12) — Severity: Low
  — Recommendation: v1 konfigüre edilebilir varsayılanlarla (21 gün, sıkı public limit) çıkar; pilot verisiyle ayarlanır — Deferred by: Engin Demirog, 2026-12-20, pilot verisi gerekli
- **B-4** — Tahakkuk (hak ediş) esaslı gerçekleşme parametresi — Source: bootstrap 2026-12-20 (brief §12) — Severity: Low
  — Recommendation: v1 yalnız nakit esası (BR-5); pilot hizmet şirketlerinden talep gelirse spec olarak açılır — Deferred by: Engin Demirog, 2026-12-20, kapsam sabit
- **B-5** — Geçmiş ay kapanış kilidi — Source: bootstrap 2026-12-20 (brief §12) — Severity: Low
  — Recommendation: v1 kilitsiz + EventLog (BR-12); pilot geri bildirimi belirler — Deferred by: Engin Demirog, 2026-12-20, pilot geri bildirimi gerekli
- **B-6** — Ek hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) ve KDV dahil gösterim — Source: bootstrap 2026-12-20 (brief §12) — Severity: Info
  — Recommendation: v1 yalnız tahsil edilen gelir, KDV hariç; v2 planlamasında değerlendirilir — Deferred by: Engin Demirog, 2026-12-20, kapsam sabit
- **B-7** — Ters vekil arkasında HSTS: `UseForwardedHeaders` olmadan `Request.IsHttps` false, başlık gitmez — Source: spec 0001 review round 2 (I-3) — Severity: Info
  — Recommendation: dağıtım spec'inde ForwardedHeaders (bilinen vekil listesi) ve HSTS birlikte; entegrasyon testi vekil başlığıyla — Deferred by: Engin Demirog, 2026-12-20, üretim topolojisi henüz yok
- **B-8** — Açıklanamayan tek integration hatası (spec 0001 @ae8b830, ayrıntı kaydedilmedi) — Source: spec 0001 review round 4 (L-1) — Severity: Low
  — Recommendation: bir sonraki integration hatasında check çıktısı ve başarısız test adı kaydedilir, R-03'e göre sınıflandırılır (test adı → flaky prosedürü; altyapı → neden yazılır) — Deferred by: Engin Demirog, 2026-12-20, yeniden üretilecek somut iz yok
  — Update 2026-12-20 (fix-4): olası kaynak bulundu (@ae8b830 hatasıyla aynı olduğu çıkarım, kanıt değil) — `RequestIdTests::RequestId_Valid_IsTaggedOnTrace_InvalidIsIgnored` sunucu aktivitesinin yanıttan sonra kapanmasıyla yarışıyordu (assert anında etiket henüz yoktu; çıktı kaydedildi). R-03'e göre deterministik yapıldı (bilinen traceparent + aktivite kapanışını olayla bekleme), 5/5 ardışık yeşil, ardından tam check yeşil. B-8 açık kalır; bir sonraki açıklanamayan integration hatasında yukarıdaki kayıt kuralı uygulanır.
- **B-9** — Filtre model testi Organization'ı kapsamıyor (Organization `ITenantOwned` değil; filtresi yalnız tam profildeki integration testleriyle korunuyor) — Source: spec 0001 VERIFY round 1 (I-1) — Severity: Info
  — Recommendation: `TenantFilterModelTests` Organization'ın `Id == tenant` filtresini açıkça doğrulasın; bir sonraki kiracı entity'siyle birlikte — Deferred by: Engin Demirog, 2026-12-20, kanıt eksiği yok (tam profil yakalıyor)
- **B-10** — Backlog/plan notlarında çıkarımı kanıt gibi yazma (B-8 güncellemesi "kaynak bulundu" diyordu) — Source: spec 0001 review round 5 (I-1) — Severity: Info
  — Recommendation: B-8 metni ship commit'inde "olası kaynak" olarak düzeltildi; ileride kanıtlanmamış neden "olası" diye yazılır — Deferred by: Engin Demirog, 2026-12-20, davranış ve kanıta etkisi yok
- **B-11** — ANEW selftest fixture'ı projenin gerçek `scripts/check.conf`'unu kopyalıyordu; adımlar etkinleşince 6 pre-push senaryosu fixture'da `Karne.slnx` bulamayıp düştü — Source: spec 0001 SHIP, yerel `scripts/ci` — Severity: Low
  — Recommendation: fixture check.conf'u şablon durumuna (adımsız) getirildi (`scripts/selftest`, Approvals satırının normalleştirildiği yer); ANEW'e upstream olarak bildirilmeli, `/upgrade`'de bu yerel değişiklik çakışabilir. Aynı turda `scripts/ci` ve `docs/ci/pre-push` çalıştırılabilir (100755) yapıldı (Windows `core.filemode=false` bootstrap'ta 100644 bırakmıştı) — Decided by: Engin Demirog, 2026-12-20
