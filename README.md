# Project Management System

ASP.NET Core (.NET 10) tabanlı proje/görev yönetim sistemi. JWT ile kullanıcı kimlik doğrulama, admin paneli için cookie-based auth, PostgreSQL veritabanı ve otomatik e-posta bildirimleri içerir.

## Özellikler

- **Kullanıcı & Auth**: Kayıt/giriş, JWT tabanlı API kimlik doğrulama (BCrypt ile şifre hash'leme)
- **Admin Paneli**: Ayrı cookie-auth ile korunan yönetim arayüzü (MVC Controller + Views)
- **Proje Yönetimi**: Proje oluşturma, üye ekleme (`ProjectMemberModel`)
- **Görev Yönetimi**: Görev oluşturma/atama, görev geçmişi (`TaskHistoriesModel`), zaman takibi (`TaskTimeLogModel`)
- **Yorumlar**: Görev/proje üzerinde yorum sistemi
- **Dosya Ekleri**: Görev/proje üzerine dosya yükleme (`AttachmentModel`); dosyalar `wwwroot` dışında diskte, metadata veritabanında tutulur
- **Aktivite Akışı**: Sistem üzerindeki değişikliklerin loglanması
- **E-posta Bildirimleri**: SMTP üzerinden bildirim gönderimi + son teslim tarihi hatırlatma servisi (arka plan `HostedService`)
- **API Dokümantasyonu**: OpenAPI + Swagger UI (`/swagger`), Bearer token ile test edilebilir
- **Test Projesi**: xUnit ile entegrasyon testleri (`project management system.Tests`)
- **CI/CD**: GitHub Actions ile build, test ve Docker image doğrulama

## Teknoloji Yığını

- ASP.NET Core / .NET 10 (Minimal API + MVC)
- Entity Framework Core + Npgsql (PostgreSQL)
- JWT Bearer Authentication + Cookie Authentication (admin)
- BCrypt.Net-Next (şifre hash'leme)
- Swashbuckle / OpenAPI
- Docker & Docker Compose (API + PostgreSQL + Mailpit)
- xUnit (test)

## Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://www.docker.com/) & Docker Compose (önerilen kurulum yolu)
- PostgreSQL 17+ (Docker kullanmıyorsanız)

## Kurulum

### Yöntem 1: Docker Compose (önerilen)

Tek komutla PostgreSQL, Mailpit (test SMTP sunucusu) ve API'yi ayağa kaldırır.

```bash
git clone <repo-url>
cd project-management-system
```

`JWT_KEY` ortam değişkenini ayarlayın (zorunlu, min. 32 karakter):

```bash
export JWT_KEY="$(openssl rand -base64 32)"
docker compose up --build
```

- API: http://localhost:8080
- Swagger: http://localhost:8080/swagger
- Mailpit (giden e-postaları görüntüleme): http://localhost:8025

### Yöntem 2: Lokal geliştirme (.NET CLI)

1. PostgreSQL'i çalıştırın (Docker ile hızlıca ayağa kaldırmak için):
   ```bash
   docker run -d --name pms-db -e POSTGRES_DB=project_management -e POSTGRES_PASSWORD=postgres -p 5432:5432 postgres:17-alpine
   ```

2. `.env.example` dosyasını `.env` olarak kopyalayıp değerleri doldurun (veya `appsettings.Development.json` / user-secrets kullanın):
   ```bash
   cp .env.example .env
   ```

3. Bağımlılıkları yükleyip veritabanı migration'larını uygulayın:
   ```bash
   cd "project management system"
   dotnet restore "project management system.slnx"
   dotnet ef database update --project "project management system/project management system.csproj"
   ```

4. Uygulamayı çalıştırın:
   ```bash
   dotnet run --project "project management system/project management system.csproj"
   ```

Uygulama ilk açılışta migration'ları otomatik uygular ve `DbSeeder` ile başlangıç verisini ekler.

### Testleri çalıştırma

```bash
dotnet test "project management system/project management system.slnx"
```

## Yapılandırma

Önemli ayarlar (`appsettings.json` veya ortam değişkeni ile, `__` iç içe key ayracıdır):

| Anahtar | Açıklama |
|---|---|
| `ConnectionStrings__DefaultConnection` | PostgreSQL bağlantı dizesi |
| `Jwt__Key` | JWT imzalama anahtarı (min 32 karakter) |
| `Jwt__Issuer` / `Jwt__Audience` | JWT issuer/audience değerleri |
| `Email__SmtpHost` / `Email__SmtpPort` | SMTP sunucu bilgisi (bildirimler için) |
| `Email__FromAddress` / `Email__FromName` | Giden e-posta bilgisi |
| `Email__Username` / `Email__Password` | SMTP kimlik bilgileri |
| `Departments__0`, `Departments__1`, ... | Kayıt formundaki departman listesi ve `/api/auth/register` doğrulaması |
| `FileStorage__RootPath` | Yüklenen dosyaların diskteki kök dizini (varsayılan `App_Data/uploads`) |
| `FileStorage__MaxSizeBytes` | Varsayılan maksimum dosya boyutu (10 MB) |
| `FileStorage__DepartmentMaxSizeBytes__<Departman>` | İlgili departman için farklı boyut sınırı; `-1` = sınırsız (ör. `Tasarım` → 200 MB, `Yönetim` → 50 MB) |
| `FileStorage__AllowedExtensions` | İzin verilen uzantı listesi (görseller, pdf, office, txt, csv, md, zip) |

Docker Compose kurulumunda `uploads` adlı named volume `/app/App_Data/uploads` dizinine bağlanır;
container yeniden oluşturulduğunda yüklenen dosyalar korunur.

## API Kullanımı

- Normal kullanıcı girişi: `POST /api/auth/login`
- Admin girişi: `POST /api/admin/auth/login`
- Dönen JWT token'ı Swagger UI'daki **Authorize** butonuna yapıştırarak korumalı endpoint'leri test edebilirsiniz.

### Dosya Ekleri

| Endpoint | Açıklama |
|---|---|
| `GET /api/tasks/{id}/attachments` | Görevin dosya eklerini listeler |
| `POST /api/tasks/{id}/attachments` | Göreve dosya yükler (`multipart/form-data`, alan adı: `file`) |
| `GET /api/projects/{id}/attachments` | Projenin dosya eklerini listeler |
| `POST /api/projects/{id}/attachments` | Projeye dosya yükler (`multipart/form-data`, alan adı: `file`) |
| `GET /api/attachments/{id}/download` | Dosyayı indirir (`Content-Disposition: attachment`) |
| `DELETE /api/attachments/{id}` | Dosyayı siler (yükleyen kullanıcı veya Admin) |
| `GET /api/attachments/limits` | Giriş yapan kullanıcının boyut sınırı ve izinli uzantıları |

**Boyut sınırı önceliği**: hesap bazlı özel sınır → departman sınırı → varsayılan (10 MB).

**Departman bazlı boyut sınırı**: `FileStorage:DepartmentMaxSizeBytes` altında tanımlı
departmanlar farklı bir sınıra sahiptir (varsayılan yapılandırma: `Tasarım` 200 MB,
`Yönetim` 50 MB, `Yazılım` 25 MB). `-1` değeri o departman için boyut kontrolünü tamamen
kaldırır. Kullanıcının `Department` alanı listede yoksa varsayılan sınır uygulanır.

**Hesap bazlı sınır**: Admin panelinde kullanıcı satırındaki **Limit** butonu ile tek bir hesap
için sınır belirlenebilir (devral / özel boyut / sınırsız) — `PATCH /api/users/{id}/upload-limit`.
Bu değer departman sınırının önüne geçer; hem yükseltmek hem düşürmek için kullanılabilir.

Sınır sunucuda `POST` sırasında doğrulanır; arayüz sınırı `/api/attachments/limits` üzerinden
okuyup yükleme öncesi ön kontrol yapar.

> **Uyarı**: Kayıt formunda departman kullanıcı tarafından seçildiği için, herkes kayıt olurken
> `Tasarım` seçip 200 MB yükleme hakkı elde edebilir. Bunu istemiyorsanız yükseltilmiş sınırı
> olan departmanları `Departments` listesinden çıkarın (o departmanlar yalnızca admin
> panelinden atanır). Yükleme hacmini ve `uploads` volume boyutunu izleyin.
> Büyük dosyalar için host seviyesindeki limitler kaldırılmıştır: yükleme endpoint'leri
> Kestrel'in 30 MB istek gövdesi sınırından muaftır (`DisableRequestSizeLimit`) ve
> `MultipartBodyLengthLimit` kaldırılmıştır (diğer endpoint'ler etkilenmez).

Yükleme için proje üyesi/sahibi olmak gerekir; `Viewer` rolü dosya yükleyemez.
Yüklenen dosyalar diskte rastgele bir isimle (`{guid}.{uzantı}`) saklanır, istemciden gelen
dosya adı hiçbir zaman dosya yoluna dahil edilmez.
