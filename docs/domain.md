# Domain

> Ortak dil: iş, insanlar ve ajanlar aynı kelimeyi aynı anlamda kullanır. Kaynak:
> `sirket-karnesi-domain-brief-v2.pdf` (v2.0, Aralık 2026) ve bootstrap kararları (2026-12-20).
> Burada olmayan bir terim için anlam uydurulmaz — R-ramp ile sorulur.

## Ürün ve hedef
Şirket Karnesi, 5–100 kişilik KOBİ'ler için çok kiracılı bir SaaS **yönetim karnesidir**: verilen
teklifler, kazanılan işler, planlanan ve tahsil edilen gelir, giderler ve dönemsel hedefler tek zincirde.
**Kurucu ilke:** hedef gerçekleşmesi elle girilmez; zincirden akar. Kullanıcıya çift veri girişi yaptıran
her tasarım reddedilir. Ürün **CRM değildir** (iletişim geçmişi, aktivite, pazarlama yok) ve **muhasebe
programı değildir** (fatura, KDV, resmi defter yok).

**v1 kapsamı:** 6 ekran (Karne, Teklif Hattı, İş ve Gelir Planı, Giderler, Hedefler, Public Teklif Onayı),
zincirin tamamı, token'lı public onay bağlantısı, Excel içe aktarım (zorunlu), 4 rol + RBAC, Redis önbellekli
karne, OTel/Grafana, k6 ay sonu paketi, haftalık e-posta özeti.
**v1 başarı ölçütü:** pilot şirket 4 hafta canlı; tekliflerin ≥%80'i sistemde; aylık kapanış ≤30 dk; GM karneyi
haftada ≥2 kez açıyor.
**Teslim sırası (dikey dilimler):** walking skeleton (giriş + tenant + boş karne) → teklif → iş/gelir planı →
karne → public onay → Excel içe aktarım; gider, hedef ve e-posta özeti araya serpiştirilir.

## Personalar ve roller
| Persona | Rol (kod) | İhtiyaç |
|---|---|---|
| Şirket Sahibi / GM | `Owner` | Tek bakışta "hedefin neresindeyiz"; hedefleri koyar. |
| Satış Sorumlusu | `Sales` | Açık tekliflerin yaşı/durumu, kazanma oranı. |
| Finans / Operasyon | `Finance` | Geciken tahsilat listesi, gider girişi, kolay ay kapanışı. |
| Görüntüleyici | `Viewer` | Salt okunur karne (ortak, yatırımcı, danışman). |

## Ubiquitous language

| Term (TR) | Kod (EN) | Meaning | Notes / not to be confused with |
|---|---|---|---|
| Kurum / Kiracı | `Organization` / tenant | Abone şirket; tüm veri ona aittir. | Müşteri ile karıştırılmaz. |
| Müşteri | `Customer` | Kurumun teklif verdiği firma: unvan, iletişim, etiketler. | CRM kartı değildir; yalnızca çapa. |
| Teklif | `Quote` | `TKF-YYYY-NNN` kimlikli, sürümlü satış teklifi. | Revizyon ayrı teklif değildir. |
| Revizyon | `QuoteRevision` | Teklifin bir sürümü (R0, R1, …): tutar, kapsam notu, tarih. | Salt ekleme; son sürüm geçerlidir. |
| Teklif Hattı | Pipeline | Açık tekliflerin görünümü (durum, yaş, toplam). | Önbelleksizdir (tazelik > hız). |
| Kazanma oranı | Win rate | Kazanılan / (kazanılan + kaybedilen) teklifler. | Adet ve tutar bazında ayrı gösterilir. |
| İş (sözleşme) | `Job` | Kazanılan tekliften ya da doğrudan açılan sözleşme; `İŞ-NNN`. | Kodda/URL'de ASCII: `IS-NNN`. |
| Dağıtım şablonu | Allocation template | İş tutarını aylara dağıtma kuralı: tek seferlik / N eşit taksit / aylık tekrarlı (bitişli/süresiz) / elle. | |
| Gelir Planı Satırı | `RevenueLine` | İşin bir döneme (YYYY-AA) düşen planlanan tutarı. | Durum: BEKLİYOR / TAHSİL EDİLDİ. |
| Tahsilat | `Collection` | Bir satırın tahsil edildi işaretlenmesi (tarih + not). | Fatura değildir. |
| Geciken tahsilat | Overdue collection | BEKLİYOR ve dönemi geçmiş satır. | Saklanan durum değil, hesaplanır (BR-4). |
| Gider | `Expense` | Tarih, kurum tanımlı kategori, tutar, açıklama, isteğe bağlı aylık tekrar kuralı. | Tekrarlı gider gelecek aylara projeksiyon üretir. |
| Hedef | `Target` | Dönem (ay) × metrik; v1 metriği: tahsil edilen gelir. | Çeyrek/yıl = ayların toplamı (roll-up). |
| Gerçekleşme | Actual | Tahsil edilen satırların toplamı (nakit esası). | Elle girilmez (BR-5). |
| Karne | `Scorecard` | Hesaplanan görünüm: hedef vs gerçekleşme, açık hat, gelir−gider, geciken tahsilat, projeksiyon. | Varlık değildir, tablo tutulmaz. |
| Projeksiyon | Projection | Planlı satırlar + tekrarlı giderlerin ileriye dönük görünümü. | Senaryo/what-if v3'tür. |
| Public teklif bağlantısı | Public quote link | Müşterinin girişsiz, tekil ve süreli bağlantıyla teklifi görüp onayladığı sayfa. | İnternete açık tek yüzey. |
| Olay kaydı | `EventLog` | Durum geçişi, revizyon, hedef değişikliği, onay; aktör + zaman. | Salt ekleme. |
| Önbellek geçersiz kılma | Cache invalidation | Yazan komutun ilgili tenant+dönem anahtarlarını düşürmesi. | |
| Hız sınırı | Rate limiting | Public uç, login ve iç API limitleri; aşımda 429. | |

## Business rules
- **BR-1:** Revizyon salt eklemedir; eski sürüm silinmez ve değiştirilmez. Teklifin geçerli tutarı son revizyonun tutarıdır.
- **BR-2:** Teklif durumları yalnızca şu geçişleri yapar: TASLAK → GÖNDERİLDİ ⇄ REVİZYONDA → KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ. KAYBEDİLDİ bir neden koduyla kapanır (fiyat / rakip / zamanlama / diğer). Kapanmış teklif yeniden açılmaz.
- **BR-3:** KAZANILDI teklif bir İş'e dönüşür; sözleşme tutarı = son revizyon tutarı. Teklifsiz (doğrudan) iş açılabilir.
- **BR-4:** GECİKTİ ayrı durum değildir: BEKLİYOR + dönemi (kurum saat diliminde) geçmiş = GECİKTİ, hesaplanır.
- **BR-5:** Gerçekleşme elle girilmez; TAHSİL EDİLDİ satırlarının tahsilat tarihine göre toplamıdır (v1 nakit esası).
- **BR-6:** Hedef değişikliği tarihçelidir (kim, ne zaman, eski değer). Çeyrek/yıl hedefi ay hedeflerinin toplamıdır; elle çeyrek hedefi girilirse fark uyarıyla gösterilir.
- **BR-7:** Tüm tutarlar KDV hariçtir; v1'de kurum başına tek para birimi vardır (kurum ayarı).
- **BR-8:** Public onay kaydı değiştirilemez; görüntüleme ve onay IP + zaman damgasıyla EventLog'a yazılır. EventLog salt eklemedir.
- **BR-9:** Bir işin gelir planı satırlarının toplamı her zaman sözleşme tutarına eşittir. N eşit taksitte kalan kuruşlar son taksite eklenir.
- **BR-10:** Kısmi tahsilat satırı ikiye böler: tahsil edilen kısım TAHSİL EDİLDİ, kalan kısım aynı dönemde BEKLİYOR yeni satır; toplam değişmez (BR-9).
- **BR-11:** Süresiz aylık sözleşmeler ve yıllara sari işler projeksiyona en fazla 12 ay (ya da daha erken bitiyorsa sözleşme sonuna kadar) girer.
- **BR-12:** Geçmiş ay kilitlenmez (v1); her geçmiş dönem düzeltmesi EventLog'a yazılır.
- **BR-13:** Karne tabloları (aylık toplamlar) sorgu/görünümdür; ayrı tablo tutulmaz.
- **BR-14:** Public onay işin açılışını tetikler ve onay anındaki revizyon/tutar özetini yeniden gösterir. Onay ekranı "sipariş teyidi; e-imza değildir" notunu taşır.

## Key domain invariants
- Hiçbir kurum başka bir kurumun hiçbir verisini göremez, değiştiremez, varlığını öğrenemez.
- Gerçekleşme her zaman zincirden hesaplanır; elle girilen bir gerçekleşme alanı yoktur.
- Revizyonlar, EventLog ve public onay kayıtları değişmez (salt ekleme).
- Bir işin gelir planı toplamı = sözleşme tutarı (kuruşu kuruşuna).
- Para hiçbir zaman kayan noktalı sayı ile hesaplanmaz.

## Sensitive areas
Bir spec bunlardan birine dokunuyorsa Constraints'te `Sensitive area: <name>` der.
1. **Kiracı izolasyonu ve yetkilendirme (RBAC)** — tenant filtresi, rol matrisi, "kendi teklifleri" kuralı, 404 politikası.
2. **Kimlik doğrulama ve oturum** — parola, JWT/yenileme, Google/Microsoft girişi, brute force kilidi.
3. **Public teklif bağlantısı ve onay** — token üretimi/doğrulaması, süre, rate limit, onay → iş açılışı.
4. **Para hesapları** — Money tipi, dağıtım şablonları ve yuvarlama, kısmi tahsilat bölmesi, gerçekleşme/hedef roll-up, karne toplamları.

## Bilinçli olarak sonraya bırakılanlar
Tahakkuk esası, ay kilidi, ek hedef metrikleri, KDV dahil gösterim, çoklu para birimi, muhasebe
entegrasyonu, teklif PDF'i, SSO, dış API — v2/v3 (brief §11). Açık iş/hukuk soruları: `specs/backlog.md`.
