# Project Management System

ASP.NET Core (.NET 10) tabanlı proje/görev yönetim sistemi. JWT ile kullanıcı kimlik doğrulama, admin paneli için cookie-based auth, PostgreSQL veritabanı ve otomatik e-posta bildirimleri içerir.

## Özellikler

- **Kullanıcı & Auth**: Kayıt/giriş, JWT tabanlı API kimlik doğrulama (BCrypt ile şifre hash'leme)
- **Admin Paneli**: Ayrı cookie-auth ile korunan yönetim arayüzü (MVC Controller + Views)
- **Proje Yönetimi**: Proje oluşturma, üye ekleme (`ProjectMemberModel`)
- **Görev Yönetimi**: Görev oluşturma/atama, görev geçmişi (`TaskHistoriesModel`), zaman takibi (`TaskTimeLogModel`)
- **Yorumlar**: Görev/proje üzerinde yorum sistemi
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

## API Kullanımı

- Normal kullanıcı girişi: `POST /api/auth/login`
- Admin girişi: `POST /api/admin/auth/login`
- Dönen JWT token'ı Swagger UI'daki **Authorize** butonuna yapıştırarak korumalı endpoint'leri test edebilirsiniz.
