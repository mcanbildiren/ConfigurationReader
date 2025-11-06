# Configuration Reader

Merkezi bir yapılandırma yönetim sistemi. Uygulamalarınızın yapılandırma değerlerini SQL Server'da saklayın, Redis ile önbelleğe alın ve RabbitMQ ile gerçek zamanlı güncellemeler alın.

## Özellikler

- **Merkezi Yapılandırma Yönetimi**: Tüm uygulamalarınızın yapılandırma değerlerini tek bir yerden yönetin
- **Yüksek Performans**: Redis önbelleği ile hızlı okuma işlemleri
- **Gerçek Zamanlı Güncellemeler**: RabbitMQ ile yapılandırma değişiklikleri anında tüm uygulamalara bildirilir
- **Tip Güvenliği**: String, int, double ve boolean tiplerini destekler
- **Uygulama Bazlı İzolasyon**: Her uygulama kendi yapılandırma değerlerine erişir
- **Web Yönetim Arayüzü**: Kolay kullanımlı web portalı ile yapılandırmaları yönetin
- **Docker Desteği**: Tek komutla tüm altyapıyı başlatın

## Mimari

```
┌─────────────┐         ┌──────────────┐         ┌─────────────┐
│   Web UI    │────────▶│  SQL Server  │◀────────│   Core      │
│  (Portal)   │         │  (Storage)   │         │  Library    │
└──────┬──────┘         └──────┬───────┘         └──────┬──────┘
       │                       │                        │
       │ RabbitMQ              │                        │ Redis
       │ (Events)              │                        │(Cache)
       │                       │                        │
       ▼                       ▼                        ▼
┌─────────────┐         ┌──────────────┐         ┌─────────────┐
│  RabbitMQ   │         │    Redis     │         │ Application │
│  (Message   │         │   (Cache)    │         │  (Consumer) │
│   Broker)   │         └──────────────┘         └─────────────┘
└─────────────┘
```

## Gereksinimler

- .NET 5.0 SDK
- Docker ve Docker Compose (önerilen)
- SQL Server 2019+ (veya Docker ile)
- Redis (veya Docker ile)
- RabbitMQ (veya Docker ile)

## Kurulum

### Docker ile Hızlı Başlangıç

1. Projeyi klonlayın:
```bash
git clone <repository-url>
cd ConfigurationReader
```

2. Docker Compose ile tüm servisleri başlatın:
```bash
cd docker
docker-compose up -d
```

Bu komut şunları başlatır:
- SQL Server (port 1433)
- Redis (port 6379)
- RabbitMQ (port 5672 ve Management UI port 15672)
- Web Portal (port 5001)
- Örnek Konsol Uygulaması

3. Web Portal'a erişin:
```
http://localhost:5001
```

### Manuel Kurulum

1. **Veritabanını Oluşturun**:
   - SQL Server'da `database/schema.sql` dosyasını çalıştırın

2. **Redis ve RabbitMQ'yu Başlatın**:
   - Redis'i port 6379'da başlatın
   - RabbitMQ'yu port 5672'de başlatın

3. **Web Portal'ı Çalıştırın**:
```bash
cd src/ConfigurationReader.Web
dotnet restore
dotnet run
```

4. **Örnek Konsol Uygulamasını Çalıştırın**:
```bash
cd samples/SampleConsoleApp
dotnet restore
dotnet run
```

## Kullanım

### Core Library'yi Projenize Ekleyin

1. `ConfigurationReader.Core` projesini referans olarak ekleyin veya NuGet paketi olarak yükleyin

2. `ConfigurationReader` sınıfını başlatın:

```csharp
using ConfigurationReader.Core;

var connectionString = "Server=localhost,1433;Database=ConfigurationDB;User Id=sa;Password=YourStrong@Passw0rd;";
var redisConnectionString = "localhost:6379";
var applicationName = "SERVICE-A";

using var configReader = new ConfigurationReader(
    applicationName: applicationName,
    connectionString: connectionString,
    redisConnectionString: redisConnectionString,
    rabbitMqHost: "localhost",
    rabbitMqUsername: "admin",
    rabbitMqPassword: "admin123"
);
```

3. Yapılandırma değerlerini okuyun:

```csharp
// String değer
var siteName = configReader.GetValue<string>("SiteName");

// Integer değer
var maxConnections = configReader.GetValue<int>("MaxConnections");

// Double değer
var timeout = configReader.GetValue<double>("Timeout");

// Boolean değer
var isEnabled = configReader.GetValue<bool>("IsFeatureEnabled");
```

### Web Portal ile Yapılandırma Yönetimi

1. Web Portal'a giriş yapın: `http://localhost:5001`
2. Yeni yapılandırma ekleyin veya mevcut olanları düzenleyin
3. Değişiklikler otomatik olarak RabbitMQ üzerinden tüm uygulamalara bildirilir
4. Redis önbelleği anında güncellenir

## Proje Yapısı

```
ConfigurationReader/
├── src/
│   ├── ConfigurationReader.Core/      # Ana kütüphane
│   │   ├── Cache/                     # Redis cache implementasyonu
│   │   ├── Storage/                   # SQL Server storage implementasyonu
│   │   ├── Services/                  # RabbitMQ consumer ve refresh servisleri
│   │   ├── Interfaces/                # Interface tanımları
│   │   └── Models/                    # Veri modelleri
│   └── ConfigurationReader.Web/       # Web yönetim portalı
│       ├── Controllers/               # MVC controller'ları
│       ├── Views/                     # Razor view'ları
│       └── Services/                  # RabbitMQ publisher servisi
├── samples/
│   └── SampleConsoleApp/              # Örnek konsol uygulaması
├── database/
│   └── schema.sql                     # Veritabanı şeması
└── docker/
    ├── docker-compose.yml             # Docker Compose yapılandırması
    ├── Dockerfile.web                 # Web portal Dockerfile
    └── Dockerfile.console             # Konsol uygulaması Dockerfile
```

## Yapılandırma

### Ortam Değişkenleri

**Web Portal:**
- `ConnectionStrings__DefaultConnection`: SQL Server bağlantı dizesi
- `Redis__ConnectionString`: Redis bağlantı dizesi
- `RabbitMQ__Host`: RabbitMQ host adresi
- `RabbitMQ__Username`: RabbitMQ kullanıcı adı
- `RabbitMQ__Password`: RabbitMQ şifresi

**Konsol Uygulaması:**
- `SQL_HOST`: SQL Server host adresi
- `REDIS_HOST`: Redis host adresi
- `RABBITMQ_HOST`: RabbitMQ host adresi
- `RABBITMQ_USERNAME`: RabbitMQ kullanıcı adı
- `RABBITMQ_PASSWORD`: RabbitMQ şifresi

### Desteklenen Veri Tipleri

- `string`: Metin değerleri
- `int`: Tam sayı değerleri
- `double`: Ondalıklı sayı değerleri
- `boolean`: true/false değerleri

## Nasıl Çalışır?

1. **İlk Başlatma**: `ConfigurationReader` başlatıldığında, SQL Server'dan tüm aktif yapılandırmalar okunur ve Redis'e yüklenir.

2. **Okuma İşlemleri**: `GetValue<T>()` metodu çağrıldığında, değer önce Redis önbelleğinden okunur. Bu sayede veritabanına her seferinde sorgu atılmaz.

3. **Güncelleme İşlemleri**: Web Portal üzerinden bir yapılandırma değiştirildiğinde:
   - Değişiklik SQL Server'a kaydedilir
   - RabbitMQ üzerinden bir event yayınlanır
   - Tüm dinleyen uygulamalar bu event'i alır
   - Redis önbelleği veritabanından en son değerlerle güncellenir

4. **Gerçek Zamanlı Senkronizasyon**: RabbitMQ sayesinde yapılandırma değişiklikleri anında tüm uygulamalara yansır.

## Örnek Senaryo

1. Web Portal'da `SERVICE-A` uygulaması için `SiteName` değerini `test.com.tr` olarak ayarlayın
2. Konsol uygulaması çalışırken `SiteName` değerini okuyun: `configReader.GetValue<string>("SiteName")`
3. Web Portal'da `SiteName` değerini `production.com.tr` olarak değiştirin
4. Konsol uygulamasında otomatik olarak yeni değer görünecektir (RabbitMQ event'i sayesinde)

## Teknolojiler

- **.NET 5.0**: Ana framework
- **SQL Server**: Veritabanı depolama
- **Redis**: Önbellek katmanı
- **RabbitMQ**: Mesajlaşma ve event-driven güncellemeler
- **Dapper**: Veritabanı erişimi için mikro ORM
- **Entity Framework Core**: Web portal için ORM
- **ASP.NET Core MVC**: Web yönetim arayüzü
- **Docker**: Konteynerleştirme

## Sorun Giderme

### Redis Bağlantı Hatası
- Redis'in çalıştığından emin olun: `docker ps` veya `redis-cli ping`
- Bağlantı dizesini kontrol edin: `localhost:6379` formatında olmalı

### RabbitMQ Bağlantı Hatası
- RabbitMQ'nun çalıştığından emin olun: `docker ps`
- Management UI'a erişin: `http://localhost:15672` (admin/admin123)
- Kullanıcı adı ve şifreyi kontrol edin

### SQL Server Bağlantı Hatası
- SQL Server'ın çalıştığından emin olun
- Bağlantı dizesini kontrol edin
- Veritabanının oluşturulduğundan emin olun (`schema.sql` çalıştırıldı mı?)

### Yapılandırma Bulunamadı Hatası
- Web Portal'dan ilgili uygulama için yapılandırma değerlerinin eklendiğinden emin olun
- `IsActive` değerinin `true` olduğundan emin olun
- `ApplicationName` değerinin doğru olduğundan emin olun