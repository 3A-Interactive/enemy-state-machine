# ADR-0013: Saplama saldırısı

- Tarih: 2026-10-22
- Durum: Accepted
- Karar sahibi: Atakan
- Bilgilendirilecek: Yiğit ve Latif (saplamaya kaçınma animasyonuyla cevap verilmesi)
- İlişki: ADR-0005 sözleşmesine alan ekler; algılama sınırı ADR-0012'dedir.

## Bağlam

Oyuncu telefonu ileri iterek saplama yapabilecektir. Yiğit tarafı saplamayı ivmeden
algılayıp Attack Detector'a sinyal verir (ADR-0012). Mevcut sözleşme yalnızca ekran
düzleminde bir yönden gelen savuruşları anlatır: `incomingAngle` ve sekiz geliş sektörü
saplamayı ifade edemez.

## Karar

### Sözleşme

- `AttackEvent`'e `attackType : Swing | Stab` alanı eklenir.
- `Stab` olaylarında açı alanları savunma kararında kullanılmaz. Detector bu alanlara
  kılıcın ekran düzlemindeki bakış açısını yazar; yalnızca debug içindir.
- `DefenseCommand` da `attackType` taşır; `incomingSector` isteğe bağlı olur: `Swing` için
  zorunlu, `Stab` için boş. Komut bu kuralı oluşturma anında denetler.

### Yaşam döngüsü

- `Started`: Yiğit'in saplama sinyali geldiğinde.
- `Ended`: ADR-0012'deki ayarlanabilir saplama süresi dolduğunda.
- `Cancelled`: tur biterse veya bağlantı koparsa.
- `Active` güncellemesi zorunlu değildir.

### Savunma

- MVP'de saplamaya **`Dodge`** ile cevap verilir; mevcut kaçınma animasyonu kullanılır,
  yeni animasyon gerekmez.
- Bu eşleme ADR-0003'teki tablo gibi stratejinin yapılandırılabilir verisidir. Ortadan
  koruma animasyonu yapılırsa yeni bir eylemle değiştirilebilir.
- FSM değişmez; saplama sıradan bir `Dodge` komutu olarak işlenir.

### Adaptasyon (ADR-0011)

- Sıklık sayacı sekiz sektör artı saplama olmak üzere dokuz kategori tutar.
- Sıra sayacı dört savunma eylemiyle kalır; saplama ve alttan savuruş ikisi de `Dodge`
  olduğu için hazırlık açısından aynı kategoridedir.
- Saplamanın hedef yüksekliği (o andaki yönün y değeri) MVP'de kullanılmaz; ileride baş
  ve gövde için farklı savunma gerekirse eklenir.

## Alternatifler

- Yeni bir ortadan koruma (`GuardCenter`) eylemi. Yeni animasyon gerektirdiği için MVP'de
  seçilmedi.
- Saplamayı dokuzuncu bir `AttackDirectionSector` değeri yapmak. Sektörlerin “değer × 45°
  merkez açı” anlamını bozduğu için seçilmedi.
- Saplamayı yok saymak. Oyuncunun bir saldırısına düşmanın hiç tepki vermemesi kabul
  edilemez.

## Sonuçlar

### Olumlu

- Saplama mevcut FSM ve animasyonlarla desteklenir.
- Saldırı türü açıkça ayrıldığı için açı alanları yanlış yorumlanmaz.
- Savunma eşlemesi değişirse yalnızca strateji verisi güncellenir.

### Olumsuz ve riskler

- Her saplamaya aynı cevap verildiği için saplama, oyuncu açısından tahmin edilebilir olabilir.
- Saplama süresi gerçek kayıtla ayarlanmalıdır.

## Doğrulama

- Saplama sinyali tek bir `Stab` saldırısı üretmeli ve strateji `Dodge` komutu vermelidir.
- `Swing` için `incomingSector` boş olan komut, `Stab` için dolu olan komut reddedilmelidir.
- Saplama, sıklık sayacında sektörlerden ayrı kategoride sayılmalıdır.
