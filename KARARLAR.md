# Kararlar

## 1. İş kuralları tek yerde: TaskService

**Karar:** Beş kuralın hepsi `Services/TaskService.cs` içinde. İlk dört kural ayrı birer `Ensure...` metodu. Beşincisi, yani geçmiş kaydı, `ChangeStatusAsync` içinde durumla birlikte kaydediliyor. Controller'lar yalnızca isteği alıp servise iletiyor.

**Neden:** 3 aktif görev kuralı hem görev başlatılırken hem de atanan kişi değişirken gerekiyor. Aynı metodu iki yerden çağırınca kural tek kez yazılmış oluyor. `ChangeStatusAsync` okunduğunda bir durum değişikliğinin hangi kontrollerden geçtiği sırayla görülüyor.

**Alternatif:** Kuralları `TaskItem` sınıfının içine koymak. 3 görev sınırı diğer görevleri de saymayı gerektirdiği için o kural yine dışarıda kalırdı ve kurallar iki yere bölünürdü.

**Bedeli:** `TaskItem.Status` dışarıdan değiştirilebiliyor. Servisi atlayan bir kod kuralları da atlar. Proje büyürse servis de uzar.

## 2. SQLite ve EF Core

**Karar:** Veritabanı SQLite. Tablolar ilk açılışta `EnsureCreated` ile oluşuyor.

**Neden:** Projenin temiz bir bilgisayarda yalnızca README adımlarıyla çalışması gerekiyor. SQLite'ta sunucu, şifre veya bağlantı ayarı yok. Dört kişilik bir ekibin yazma yükü için de yeterli.

**Alternatif:** PostgreSQL ve Docker, tablo değişiklikleri için de EF migration'ları.

**Bedeli:** SQLite aynı anda tek yazma işlemi yapar. `EnsureCreated` var olan veritabanını güncellemez, tablo yapısı değişirse dosyayı silmek gerekir. Gerçek kullanımda migration'a geçerdim.

## 3. Kullanıcı X-User-Id başlığıyla geliyor

**Karar:** Her istekte `X-User-Id` başlığı var. `CurrentUserMiddleware` kullanıcıyı veritabanından buluyor, bulamazsa 401 dönüyor.

**Neden:** Giriş ekranı veya JWT istenmiyor. Başlık, istek gövdesinden ve adresten bağımsız olduğu için GET ve DELETE dahil bütün isteklerde aynı şekilde çalışıyor. Kontrol tek yerde olduğundan yeni bir adres eklendiğinde unutulamıyor.

**Alternatif:** Kullanıcı Id'sini adres parametresi veya gövde alanı olarak almak.

**Bedeli:** Güvenli değil, isteyen başka birinin Id'sini yazabilir. Gerçek kullanımda bu middleware'in yerine kimlik doğrulama gelmeli. Ayrıca her istek fazladan bir kullanıcı sorgusu yapıyor.

## 4. Başlama ve bitiş zamanı görevin üzerinde de tutuluyor

**Karar:** Durum değişiklikleri `StatusChanges` tablosuna yazılıyor. Buna ek olarak `Tasks` tablosunda `StartedAt` ve `CompletedAt` sütunları var.

**Neden:** Rapor ortalama tamamlama süresini istiyor. Bu iki sütun olmadan her görev için geçmiş tablosundan iki satır bulup birleştirmek gerekirdi. Şimdi rapor yalnızca `Tasks` tablosuna ve tek bir indekse bakıyor. Durumlar geri alınamadığı için her görevin tek bir başlama ve tek bir bitiş zamanı var.

**Alternatif:** Süreyi yalnızca `StatusChanges` tablosundan hesaplamak.

**Bedeli:** Aynı zaman iki yerde duruyor. İkisi aynı transaction içinde yazıldığı için tutarlı kalıyor, ama ileride durumların geri alınmasına izin verilirse bu sütunların anlamı yeniden düşünülmeli.

## 5. Durum ayrı bir adresten değişiyor

**Karar:** Durum yalnızca `PUT /api/tasks/{id}/status` ile değişiyor. Normal güncelleme isteğine `status` yazılırsa API 400 dönüyor.

**Neden:** Görevi herkes güncelleyebiliyor, durumunu ise yalnızca atanan kişi veya yönetici değiştirebiliyor. İki işlemin yetkisi farklı olduğu için adresleri de ayırdım.

**Alternatif:** Tek güncelleme adresi kullanıp içeride durumun değişip değişmediğine bakmak.

**Bedeli:** Hem başlığı hem durumu değiştirmek isteyen istemci iki istek atıyor.

## İş yükü raporu

Sorgu `Services/WorkloadReportService.cs` içinde. `Users` tablosu `Tasks` ile `LEFT JOIN` yapılıyor, böylece görevi olmayan kullanıcılar da listede kalıyor. Üç değer, tek geçişte koşullu `COUNT` ve `AVG` ile hesaplanıyor. Süre farkı için SQLite'ın `julianday` fonksiyonu gerektiğinden bu sorguyu LINQ yerine SQL olarak yazdım.

**İndeks:** `(AssigneeId, Status, DueDate, StartedAt, CompletedAt)`. Raporun `Tasks` tablosundan okuduğu bütün sütunlar burada olduğu için SQLite tabloya hiç gitmiyor. `EXPLAIN QUERY PLAN` çıktısı da bunu gösteriyor: `SEARCH t USING COVERING INDEX`. Aynı indeksin ilk iki sütunu 3 aktif görev kontrolünde de kullanılıyor. `Status` üzerindeki ikinci indeks rapor için değil, duruma göre listeleme için.

**Ölçüm:** 10.000 görev, 2 çekirdekli Linux makine. Sorgu süreleri 50 çalıştırmanın ortancası.

| Ölçüm | Süre |
|---|---|
| Yalnızca sorgu, bu indeksle | 2,4 ms |
| Yalnızca sorgu, sadece `AssigneeId` indeksiyle | 4,2 ms |
| Yalnızca sorgu, `Tasks` tablosunda indeks yokken | 15,6 ms |
| API üzerinden bütün istek (uygulama ısındıktan sonra) | yaklaşık 6 ms |
| API üzerinden ilk istek (uygulama yeni açılmışken) | yaklaşık 580 ms |

Bedeli: geniş indeks her yazma işleminde güncelleniyor ve yer kaplıyor. Bu projede okuma hızına değer.

## Düşünme sorusu: aynı anda başlatılan iki görev

**1. Benim kodumda ne olur?** Biri başarılı olur, diğeri 409 alır. Mehmet'in 3 aktif görevi olur, kural bozulmaz. `ChangeStatusAsync` görevleri saymadan önce bir transaction başlatıyor. SQLite'ta EF Core'un başlattığı bu transaction (`BEGIN IMMEDIATE`) yazma kilidini en başta alıyor. İkinci istek, birincisi kaydedip bitirene kadar bekliyor. Sayımı ondan sonra yaptığı için 3 aktif görev görüyor ve reddediliyor.

Transaction olmasaydı iki istek de 2 aktif görev sayar, ikisi de devam eder ve Mehmet'in 4 aktif görevi olurdu. Transaction satırlarını geçici olarak kaldırdığımda `Kural3_Ayni_anda_gelen_istekler_siniri_asamaz` testi altı denemenin beşinde başarısız oldu.

**2. Sınırın aşılmasını nasıl önlersin?** Sayma ve kaydetme işlemlerinin arasına başka bir isteğin girmesini engelleyerek. SQLite'ta yukarıdaki çözüm yeterli. PostgreSQL veya SQL Server'da varsayılan transaction bunu tek başına sağlamaz. Orada saymadan önce atanan kullanıcının satırını kilitlerdim (`SELECT ... FOR UPDATE` gibi). Böylece yalnızca aynı kişiye ait işlemler birbirini bekler.

## Ek özellik: eşzamanlılık koruması

Yukarıdaki çözümü yazılı bırakmayıp kodladım ve test ekledim. Sınır, tam da iki kişinin aynı anda çalıştığı durumda bozulabilecek bir kural. Yeni bir kütüphane gerektirmedi. Aynı koruma atanan kişi değiştirilirken ve alt görev eklenirken de var.

## Ek özellik: her yüklemede otomatik test

`.github/workflows/test.yml`, her push işleminde projeyi GitHub'ın boş bir makinesinde indirip derliyor ve testleri çalıştırıyor. Projenin temiz bir bilgisayarda README'deki komutlarla kurulabildiğini ve iş kurallarının bozulmadığını her değişiklikte görmek için ekledim.

## Belgede belirtilmeyen durumlar

- **Tamamlanmış göreve alt görev eklenemez.** Aksi halde Done bir görevin açık alt görevi olurdu.
- **Alt görev tamamlandı işareti geri alınamaz.** Belgede yalnızca ekleme ve tamamlama isteniyor.
- **Atanan kişiyi herkes değiştirebilir.** Belge güncellemeyi bütün kullanıcılara açıyor. Bunun sonucu olarak bir üye, görevi önce kendine atayıp sonra ilerletebilir. Kural metnine uyduğu için engellemedim.
- **Son günü bugün olan görev gecikmiş sayılmaz.** Gün hesabı UTC'ye göre yapılıyor, bu yüzden Türkiye'de gece 00:00 ile 03:00 arasında bir önceki gün geçerli.
- **Raporda görev, şu an atanmış olduğu kişiye yazılır.** Tamamlanan görev yoksa ortalama `null` döner. Süre saat cinsindendir.
- **Silinen görevin alt görevleri ve durum geçmişi de silinir.**

## Bilerek yapmadıklarım

- **Repository katmanı ve ayrı projeler:** EF Core'un `DbContext` sınıfı bu işi zaten görüyor. Bu boyutta ek katman yalnızca dosya sayısını artırırdı.
- **Swagger:** Belge Swagger veya `.http` dosyasından birini istiyor. İş kurallarını sırayla gösterebildiği için `.http` dosyasını seçtim.
