# ADR-0005: Saldırı ve savunma veri sözleşmeleri

- Tarih: 2026-10-19
- Durum: Accepted
- Karar sahipleri: Alkan, Enes, Atakan, Yiğit, Latif

## Bağlam

Sensör, ağ, kılıç, AI ve hasar kodunun aynı ham verilere doğrudan bağlanması ekipler
arasında sıkı bağımlılık oluşturur. `direction` kelimesi de hareket yönü, geliş
yönü ve savunma yönü için farklı anlamlarda kullanılabilir.

## Karar

AI, ham jiroskop değerleri yerine PC'deki `Attack Detector` tarafından üretilen
normalleştirilmiş `AttackEvent` alacaktır. `attackId`, hareket saldırı eşiğini
geçtiğinde oluşturulur; ilk çarpışmaya kadar beklenmez. Bu yaşam döngüsünün
ayrıntıları ADR-0008'de tanımlanmıştır.
Karar sistemi, FSM'e `DefenseCommand` gönderecektir.

Önerilen `AttackEvent` alanları:

```text
attackId          : artan veya benzersiz kimlik
phase             : Started | Active | Ended | Cancelled
swingAngle        : kılıcın hareket açısı, derece
incomingAngle     : saldırının hedefe geliş açısı, derece
incomingSector    : sekiz savunma bölgesinden biri
speed             : normalize edilmiş 0..1 hız
confidence        : yorumlamanın 0..1 güveni
sourceTimestamp   : sensör/telefon zamanı
receivedTimestamp : Unity alım zamanı
sequenceNumber    : ağ paket sırası
```

Önerilen `DefenseCommand` alanları:

```text
attackId          : yanıt verilen saldırı
sector            : korunacak sektör
reactionDelay     : savunmaya başlamadan önceki süre
activeDuration    : blok penceresi
confidence        : karar güveni
```

Alan adlarının nihai C# ve JSON türleri uygulama başlamadan önce ekipçe sabitlenecektir.

## Alternatifler

- AI'ın ham `gyroX/Y/Z` paketlerini doğrudan yorumlaması.
- Telefonun doğrudan animasyon adı göndermesi.
- Sözleşmesiz, bileşenler arası ortak değişken kullanımı.

## Sonuçlar

### Olumlu

- Sensör yorumlama ve düşman kararı ayrılır.
- Klavye, kayıt oynatma ve telefon aynı saldırı olayını üretebilir.
- Gecikme ve paket sırası ölçülebilir.

### Olumsuz ve riskler

- Sözleşme değişiklikleri bütün üretici ve tüketicilerle koordine edilmelidir.
- Telefon ve Unity saatleri arasındaki fark için açık bir zaman stratejisi gerekir.

## Doğrulama

Aynı kaydedilmiş `AttackEvent` dizisi telefon bağlantısı olmadan yeniden oynatıldığında
aynı sektör ve savunma kararlarını üretmelidir.
