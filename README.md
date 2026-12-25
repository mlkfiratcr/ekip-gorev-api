# Ekip Görev API'si

Küçük bir yazılım ekibinin görevlerini takip ettiği REST API. Görevler ToDo, InProgress ve Done sırasıyla ilerler. API durum, yetki ve kişi başına 3 aktif görev kurallarını uygular ve kişi bazında iş yükü raporu verir.

Teknolojiler: C# / .NET 10 Web API, EF Core, SQLite, xUnit. Verdiğim kararlar ve nedenleri: [KARARLAR.md](KARARLAR.md)

Not: .NET'i ilk kez bu projede kullandım.

## Kurulum

Gerekenler: [Git](https://git-scm.com) ve [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Ayrı bir veritabanı kurulumu gerekmez.

```
git clone <depo-adresi> ekip-gorev-api
cd ekip-gorev-api
dotnet restore
```

Aşağıdaki bütün komutlar deponun ana klasöründe çalıştırılır.

## Çalıştırma

```
dotnet run --project src/EkipGorev.Api
```

API `http://localhost:5080` adresinde açılır. İlk çalıştırmada `src/EkipGorev.Api/ekip-gorev.db` dosyası, tablolar ve dört kullanıcı oluşturulur.

## Farklı kullanıcılarla istek atma

Her istekte `X-User-Id` başlığı zorunludur. Başlık yoksa veya kullanıcı bulunamazsa API 401 döner.

| Id | Kullanıcı | Rol |
|---|---|---|
| 1 | Ayşe | Yönetici (`Manager`) |
| 2 | Mehmet | Üye (`Member`) |
| 3 | Zeynep | Üye |
| 4 | Can | Üye |

```
curl -H "X-User-Id: 2" http://localhost:5080/api/tasks
```

Hazır istekler [ekip-gorev.http](ekip-gorev.http) dosyasındadır. Visual Studio, Rider veya VS Code (REST Client eklentisi) ile tek tek gönderilebilir. Başka bir kullanıcıyla denemek için başlıktaki sayı değiştirilir.

## Adresler

| Metot | Adres | İşlem |
|---|---|---|
| GET | `/api/users` | Kullanıcılar |
| GET | `/api/tasks?status=&assigneeId=&page=1&pageSize=20` | Sayfalı görev listesi (`pageSize` en fazla 100) |
| GET | `/api/tasks/{id}` | Görev ve alt görevleri |
| POST | `/api/tasks` | Görev oluşturma |
| PUT | `/api/tasks/{id}` | Görev güncelleme (durum hariç bütün alanlar gönderilir) |
| DELETE | `/api/tasks/{id}` | Görev silme |
| PUT | `/api/tasks/{id}/status` | Durum değiştirme |
| GET | `/api/tasks/{id}/history` | Durum geçmişi |
| POST | `/api/tasks/{id}/subtasks` | Alt görev ekleme |
| PUT | `/api/tasks/{id}/subtasks/{subTaskId}/complete` | Alt görevi tamamlama |
| GET | `/api/reports/workload` | İş yükü raporu |

Durumlar: `ToDo`, `InProgress`, `Done`. Öncelikler: `Low`, `Medium`, `High`. Tarih biçimi: `2027-01-15`.

## Hata cevapları

Hatalar `application/problem+json` biçimindedir. Reddedilme nedeni `detail` alanındadır. Alan doğrulama hatalarında ayrıca `errors` bulunur.

```json
{
  "title": "Conflict",
  "status": 409,
  "detail": "Mehmet adlı kullanıcının 3 aktif görevi var. Sınır 3."
}
```

| Kod | Anlamı |
|---|---|
| 400 | Eksik veya geçersiz alan, var olmayan atanan kişi |
| 401 | Kullanıcı belirtilmemiş veya bulunamadı |
| 403 | Durumu değiştirme yetkisi yok |
| 404 | Görev veya alt görev yok |
| 409 | İş kuralına aykırı işlem |

## Testler

```
dotnet test
```

## Örnek veri

```
dotnet run --project src/EkipGorev.Api -- seed 10000
```

Mevcut veritabanına 10.000 görev ekler ve kapanır. Ardından API normal şekilde çalıştırılıp rapor denenebilir. Örnek veri 3 aktif görev sınırına uymaz. Bu yüzden kuralları denemeden önce API durdurulup `src/EkipGorev.Api` klasöründeki `ekip-gorev.db`, `ekip-gorev.db-shm` ve `ekip-gorev.db-wal` dosyaları silinerek temiz veritabanına dönülmelidir.
