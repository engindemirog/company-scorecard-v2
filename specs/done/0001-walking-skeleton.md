# Spec 0001 — Walking skeleton: tenant'lı giriş ve boş karne

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent
Şirket sahibi ve ekibi, kendi kurumlarına ait bir hesapla sisteme giriş yapıp karne ekranını açabilmeli;
henüz veri olmadığı için karne boş durumunu gösterir. Başarı: uçtan uca ilk dilim çalışır (giriş → kurum
bağlamı → karne kabuğu), iki farklı kurumun kullanıcıları birbirinin hiçbir verisini göremez ve
`scripts/check` gerçek adımlarla, iki profilde yeşil ve arkasında süreç bırakmadan çalışır. Bilinçli olarak
yapılmayanlar: teklif/iş/gelir/gider/hedef verisi ve karne hesapları, Google/Microsoft girişi, kayıt ve
davet, brute force kilidi ve giriş hız sınırı (ayrı "kimlik sertleştirme" spec'i — ilk canlıya çıkıştan önce).

## Requirements
- **R-1 Giriş.** Kullanıcı e-posta ve parolasıyla giriş yapar. Başarılı girişte kendi kurumunun karnesine
  ulaşır; ekranda kurum adı, kullanıcı adı ve rolü görünür.
- **R-2 Hatalı giriş.** Kayıtlı olmayan e-posta ile yanlış parola aynı genel mesajı verir ("E-posta veya
  parola hatalı."); yanıt, hangi bilginin yanlış olduğunu ya da hesabın var olup olmadığını belli etmez. Yanıt süresi de ayırt edici değildir: kayıtlı olmayan e-postada da parola doğrulaması yapılır.
- **R-3 E-posta biçimi.** E-posta büyük/küçük harf duyarsız karşılaştırılır; baştaki ve sondaki boşluklar atılır.
- **R-4 Oturum.** Giriş bir oturum başlatır. Kısa ömürlü erişim (15 dk) kullanıcıya fark ettirmeden
  yenilenir; yenileme hakkı 14 gün geçerlidir ve her yenilemede yenisiyle değişir. Kullanılmış bir yenileme
  hakkı yeniden kullanılırsa o oturumun tüm hakları geçersiz olur. Oturum yenilenemezse kullanıcı "Oturumunuzun
  süresi doldu" mesajıyla giriş ekranına döner ve girişten sonra kaldığı sayfaya geri gelir.
- **R-5 Çıkış.** Kullanıcı çıkış yapınca oturumu sonlanır; eski oturum bilgisiyle karne yeniden açılamaz.
- **R-6 Erişim koruması.** Giriş yapmamış kullanıcı karneye ulaşamaz; giriş ekranına yönlendirilir.
- **R-7 Boş karne.** Karne, brief §5 Ekran 1'in kabuğunu gösterir: sol menü, üst çubukta sayfa adı ve
  kullanıcı, başlık ve "Tüm tutarlar KDV hariç" satırı, dört kahraman kart (Q4 hedefi → gerçekleşen, açık
  teklif hattı, bu ay gelir − gider, geciken tahsilat). Veri olmadığı için kartlar "—" gösterir; altında
  "Henüz veri yok — ilk teklifinizi ekleyerek başlayın" mesajı vardır. Grafik ve listeler yoktur.
  Çeyrek etiketi, kurumun mali yıl başlangıcına göre hesaplanan güncel çeyrektir (seed kurumlarında başlangıç Ocak).
- **R-8 Menü.** Karne dışındaki menü öğeleri (Teklif Hattı, İşler ve Gelir, Giderler, Hedefler, Ayarlar)
  görünür ama devre dışıdır ve "Yakında" etiketi taşır.
- **R-9 Kiracı izolasyonu.** Bir kurumun kullanıcısı yalnızca kendi kurumunun bilgisini görür. Başka bir
  kuruma ait bir kaynağı doğrudan istediğinde "bulunamadı" yanıtı alır; yanıt o kaynağın var olduğunu sızdırmaz.
- **R-10 Örnek veri.** Geliştirme ortamında bir seed, iki örnek kurum ve her birinde bir Sahip kullanıcı
  oluşturur; tekrar çalıştırıldığında kayıtları çoğaltmaz. Seed kullanıcılarının parolası bir ortam değişkeninden gelir; değişken yoksa seed hata verir ve repoda parola bulunmaz.
- **R-11 Doğrulama sözleşmesi.** `scripts/check.conf`'taki planlanmış adımlar etkinleştirilir (gerektiği
  yerde uyarlanarak); `./scripts/check` hızlı ve tam profilde gerçek adımlarla yeşildir, residue testi iki
  profilde temizdir ve hızlı + tam profil birlikte her testi çalıştırır.

## User experience
- **Flow:** Kullanıcı uygulama adresini açar → giriş yapmamışsa giriş ekranı → e-posta + parola → "Giriş
  yap" → kendi kurumunun karnesi (boş durum). Sağ üstte "Çıkış yap" → giriş ekranı. Oturum yenilenemezse →
  giriş ekranı, "Oturumunuzun süresi doldu" bildirimiyle → giriş → kaldığı sayfa.
- **States:**
  - Giriş: boş form · gönderiliyor (düğme devre dışı, çift gönderim yok) · hatalı bilgiler (genel mesaj, e-posta alanı dolu kalır) · alan doğrulama hatası (boş/geçersiz e-posta, boş parola) · oturum süresi doldu bildirimi.
  - Karne: yükleniyor (iskelet bloklar) · boş (veri yok) · yüklenemedi (genel mesaj, "Yeniden dene", destek kodu; teknik ayrıntı yok).
  - Yetki yok: bu dilimde her rol karneyi görür; giriş yapmamış kullanıcı için durum = giriş ekranına yönlendirme.
- **Design reference:** Claude artifact mockup — https://claude.ai/artifact/N62mniw4aBaQoJYMH1PGcn ,
  sabit sürüm `1797758462-bbed` (2026-12-20). Artboard'lar: Giriş — boş form · Giriş — hatalı bilgiler ·
  Giriş — oturum süresi doldu · Karne — boş durum (masaüstü) · Karne — yükleniyor · Karne — yüklenemedi ·
  Karne — boş durum (telefon). Görsel dil brief §5 ekran görüntülerinden alınmıştır. Mockup'ın sonraki
  değişikliği spec değişikliğidir (R-08).
- **Accessibility:** Giriş ve karne yalnız klavyeyle kullanılabilir (mantıklı sekme sırası, görünür odak
  halkası); her alanın görünür etiketi var; hata mesajları ekran okuyucuya duyurulur; metin kontrastı
  WCAG 2.x AA (4.5:1); dokunma hedefleri ≥44 px; karne 390 px genişlikte okunur (menü daralır, kartlar alt alta).

## Constraints & out of scope
- Sensitive area: Kimlik doğrulama ve oturum; Kiracı izolasyonu ve yetkilendirme (RBAC)
- Split: proposed 0001a altyapı + giriş, 0001b boş karne; kept as one — Engin Demirog, 2026-12-20, walking skeleton'ın amacı uçtan uca tek dilim.
- Out of scope: Google/Microsoft girişi, kayıt/davet, şifremi unuttum, brute force kilidi ve giriş hız
  sınırı (ilk canlıya çıkıştan önce ayrı spec), rol bazlı ekran farkları (bu dilimde tüm roller karneyi görür),
  karne hesapları, grafikler, listeler, Redis önbelleği, e-posta.
- Performans: karne kabuğu yerel ortamda <2 sn açılır (brief §7); ölçüm hedefi, k6 duman senaryosu yalnızca çalışırlığı doğrular.
- Güvenlik kuralları `docs/security.md`'deki gibidir (parola hash'i, httpOnly yenileme çerezi, güvenlik başlıkları, kapalı hata ayrıntıları).

## Acceptance criteria
- [x] AC-1 — Seed'deki Kurum A Sahibi doğru e-posta ve parolayla giriş yapınca karne açılır; Kurum A'nın adı, kullanıcının adı ve "Sahip" rolü görünür.
- [x] AC-2 — Yanlış parola ve kayıtlı olmayan e-posta, birebir aynı "E-posta veya parola hatalı." mesajını ve aynı yanıtı üretir; oturum açılmaz; e-posta alanı dolu kalır.
- [x] AC-3 — Boş e-posta, geçersiz e-posta biçimi veya boş parola ile form gönderilmez; ilgili alanın altında hata metni görünür ve ekran okuyucuya duyurulur.
- [x] AC-4 — Giriş yapmamış kullanıcı karne adresini açınca giriş ekranına yönlendirilir; giriş sonrası karneye döner.
- [x] AC-5 — Erişim süresi dolmuş ama yenileme hakkı geçerli kullanıcı, karneyi kesintisiz kullanmaya devam eder; yenileme hakkı her yenilemede değişir.
- [x] AC-6 — Kullanılmış bir yenileme hakkı tekrar kullanılırsa istek reddedilir ve aynı oturumun güncel hakkı da geçersiz olur; kullanıcı "Oturumunuzun süresi doldu" ile giriş ekranına döner.
- [x] AC-7 — "Çıkış yap" sonrası eski oturum bilgileriyle karne verisi alınamaz.
- [x] AC-8 — Veri yokken karne dört kahraman kartı "—" ile ve "Henüz veri yok" mesajıyla gösterir; Karne dışındaki beş menü öğesi devre dışı ve "Yakında" etiketlidir.
- [x] AC-9 — Karne yüklenirken iskelet durumu, yüklenemezse "Karne yüklenemedi" mesajı, "Yeniden dene" düğmesi ve destek kodu görünür; yanıtta ve ekranda teknik ayrıntı (yığın izi, iç tip adı, SQL) yoktur.
- [x] AC-10 — Kurum A kullanıcısı karnede yalnızca Kurum A adını görür; Kurum B'ye ait bir kaynağı doğrudan istediğinde "bulunamadı" alır ve yanıt, kaynağın hiç olmadığı durumdakiyle aynıdır.
- [x] AC-11 — 390 px genişlikte karne yatay kaydırma olmadan okunur: menü daralır, kartlar alt alta dizilir.
- [x] AC-12 — Giriş ve karne yalnız klavyeyle tamamlanabilir, odak halkası görünür, tüm alanların etiketi vardır ve otomatik erişilebilirlik denetiminde kontrast/etiket ihlali yoktur.
- [x] AC-13 — Seed iki kez çalıştırıldığında iki kurum ve iki Sahip kullanıcıdan fazlası oluşmaz.
- [x] AC-14 — `./scripts/check --fast` ve `./scripts/check` gerçek adımlarla yeşildir; `./scripts/residue` ve `./scripts/residue --fast` temizdir; hızlı ve tam test adımlarının birleşimi tüm testleri çalıştırır (seçiciyle ayrılmış).
- [x] AC-15 — Kayıtlı olmayan e-postayla giriş denemesinde de parola doğrulaması çalışır; `Selim@Boreas.com.tr ` (büyük harf, sonda boşluk) kayıtlı `selim@boreas.com.tr` hesabıyla giriş yapar.
- [x] AC-16 — Mali yıl başlangıcı Ocak olan kurumda sabit tarih 2026-12-20 iken karne çeyrek etiketi "Q4"; mali yıl başlangıcı Nisan olan kurumda aynı tarihte "Q3" gösterir.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 (onaydan sonra spec değişmedi; plan 3 amendment + 1 yeniden onay) |
| Fix rounds | 4 (review 1→fix-1, review 2→fix-2, review 3→fix-3, VERIFY 1→fix-4) |
| Review findings: real / noise / deferred | 19 / 4 / 4 — review 5 tur + VERIFY 1 tur, toplam 27 (deferred → B-7, B-8, B-9, B-10) |
| Regressions introduced | 0 ürün; 1 test — fix-2'deki `RequestIdTests` flaky çıktı, fix-4'te R-03 ile deterministik yapıldı |
| Bugs escaped to production | 0 (henüz canlıya çıkış yok) |
