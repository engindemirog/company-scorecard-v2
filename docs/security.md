# Security

> Her plan ve incelemenin uyacağı temel kurallar (bootstrap, 2026-12-20; brief §9 OWASP eşlemesi).

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Yerelde .NET user-secrets veya `.env`; üretimde ortam değişkeni / sır yöneticisi. JWT imza anahtarı ortama özeldir.
- Testler sabit, sahte sırlar kullanır; gerçek bir sırra ihtiyaç duyan test yazılmaz.

## Input & output
- Tüm sınırlarda (komut/sorgu, public uç, içe aktarım) FluentValidation; geçersiz girdi ProblemDetails 400.
- Yalnızca parametreli sorgular (EF Core). Ham SQL inceleme bulgusudur ve `tenant_id` koşulu içermek zorundadır.
- **Excel içe aktarım:** yalnızca `.xlsx`, ≤5 MB; formüller değerlendirilmez, yalnızca hücre değerleri okunur;
  metin `= + - @` (ve tab/CR) ile başlıyorsa dışa aktarımda başına `'` eklenir (formül enjeksiyonu).
- Hata yanıtları kapalıdır: stack trace, SQL, iç tip adı yok — yalnızca ProblemDetails + `traceId`.
- Güvenlik başlıkları: HSTS, CSP (inline script yok), `X-Content-Type-Options: nosniff`, `frame-ancestors 'none'`,
  `Referrer-Policy: no-referrer` (public uçta token sızmasın). Her yerde TLS.
- Ortam konfigürasyonları ayrı (`appsettings.{Environment}.json`); üretimde ayrıntılı hata sayfası kapalı.
- Loglarda parola, token, yenileme token'ı, public bağlantı token'ı, e-posta gövdesi bulunmaz.

## AuthN / AuthZ
- **AuthN:** e-posta + parola (ASP.NET Core Identity, PBKDF2 yüksek iterasyon) ve Google/Microsoft OIDC.
  Erişim JWT'si 15 dk; yenileme token'ı 14 gün, rotasyonlu, httpOnly + Secure + SameSite cookie'de; yeniden
  kullanılan yenileme token'ı tüm oturum ailesini iptal eder.
- **Brute force:** login'de IP + hesap bazlı rate limit; 5 başarısız denemede 15 dk hesap kilidi.
- **AuthZ — varsayılan reddetme:** her komut/sorgu bir yetki niteliği taşır; yetki pipeline'da uygulanır,
  controller'da değil. RBAC matrisi koddaki tek kaynaktır ve testin girdisidir:

| Rol | Teklif | İş / Gelir | Gider | Hedef | Karne |
|---|---|---|---|---|---|
| Owner | tümü | tümü | tümü | yaz | tümü |
| Sales | kendi teklifleri | okuma | — | — | okuma |
| Finance | okuma | tahsilat işler | tümü | — | okuma |
| Viewer | — | — | — | — | okuma |

- **Kiracı izolasyonu:** tenant yalnızca JWT claim'inden (iç API) veya public token çözümlemesinden gelir;
  EF global filtresi tenant bağlamı olmadan sorguya izin vermez. Başka kiracının kaydı her uçta 404.
- **Public teklif bağlantısı:** ≥128 bit (32 bayt CSPRNG) tekil token, varsayılan 21 gün, tek teklife bağlı;
  DB'de yalnızca **SHA-256 hash'i** tutulur. Görüntüleme/onay IP + zaman damgasıyla EventLog'a; onay kaydı
  değiştirilemez. Rate limit: public uçta IP ve token bazlı sıkı limit (aşımda 429), iç API'de kullanıcı bazlı
  adil kullanım. Eşikler konfigürasyondadır; pilotla kalibre edilir.
- **Güvenlik olayları** (A09): başarısız girişler, yetki ihlali denemeleri, public uç anomalileri → EventLog + OTel metrikleri.

## Dependencies
- Yeni paket yalnızca plan onayında, gerekçesiyle eklenir (plan'ın dosya/bağımlılık listesinde görünür).
- Lisans: MIT, Apache-2.0, BSD. **Ticari ya da dual-license paket yasak** (ör. MediatR, FluentAssertions v8+, AutoMapper v15+).
- Son 12 ayda bakım görmüş olmalı; tek kişilik, terk edilmiş paket yerine küçük kendi kodumuz tercih edilir.
- CHECK açık taraması: `dotnet list package --vulnerable --include-transitive` ve `pnpm audit --prod`; High/Critical → kırmızı.
- Sürümler sabit: `Directory.Packages.props`, `pnpm-lock.yaml`, Docker imajlarında sürüm etiketi.

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
