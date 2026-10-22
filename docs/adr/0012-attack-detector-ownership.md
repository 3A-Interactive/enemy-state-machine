# ADR-0012: Attack Detector'ın sahipliği ve hareket örneği sınırı

- Tarih: 2026-10-22
- Durum: Accepted
- Karar sahibi: Atakan
- Bilgilendirilecek: Yiğit (eksen varsayımı, ivme formatı)
- Revizyon: 2026-10-23 — saplama kapsamdan çıkarıldı; girdiye anlık ivme eklendi.
- İlişki: ADR-0007 ve ADR-0008'deki “saldırı algılama ilgili ekip sahibince üretilir”
  maddesinin yerine geçer.

## Bağlam

ADR-0005, ADR-0007 ve ADR-0008, kılıç hareketinden `AttackEvent` üreten `Attack Detector`'ı
Unity kılıç ekibine (Yiğit/Latif) bırakmıştı. Bu sınırlar Atakan tarafından yazıldı;
Yiğit'in bu işten haberi yoktur. Yiğit kılıcın hareketini x, y, z değerleri olarak
verdiğini belirtmiştir. Sonuç olarak saldırının başlangıç/bitişini, kimliğini, evrelerini
ve açısını çıkaran parçayı şu an kimse yazmamaktadır; AI modülünün bütün girdisi bu
parçaya bağlıdır.

Yiğit, x, y, z değerlerinin kılıcın yönünü ifade ettiğini ve zaman damgası
sağlayamadıklarını bildirmiştir. 2026-10-23'te telefonun VR kumandası gibi konum
izleyemediğini; yalnızca açıyı ve anlık ivmeyi hesaplayabildiklerini, saplama veya fake gibi
hareket türlerini ayırt edemediklerini belirtmiştir.

## Karar

`Attack Detector` Atakan'ın modülüne alınır.

```text
Telefon → (Enes/Alkan) → Yiğit: kılıç hareket örnekleri (x, y, z)
        → Atakan: Attack Detector → AttackEvent → Strategy / Tracker → FSM
```

- Yiğit'in sınırı **ham hareket örnekleri akışıdır**. Yiğit saldırı kavramını bilmez.
- Attack Detector şunlardan sorumludur: başlangıç/bitiş eşikleri ve sakinleşme süresi
  (ADR-0008), `attackId` üretimi, `Started`/`Active`/`Ended`/`Cancelled` evreleri,
  `swingAngle`/`incomingAngle`, `speed` ve `confidence`.
- Fake, Yiğit'ten etiket olarak beklenmez: başlayan fakat düşmana temas etmeden biten
  saldırı olarak AI modülünde çıkarılır (ADR-0011).
- Detector saf C# olarak `EnemyDefense.Runtime` içinde yazılır; `UnityEngine`
  kullanmaz ve sentetik ile kayıtlı hareket verisiyle Edit Mode testlerinden sınanır.
- `AttackEvent` sözleşmesi (ADR-0005) değişmez; artık üreticisi de Atakan'dır.

### Yiğit ile sınır

Yiğit'in kodu Unity içinde çalışır ve Detector'ı ana thread'den, her karede çağırır:

```text
OnSwordMotion(direction: x, y, z, acceleration)
  direction     kılıcın yön vektörü; x yatay, y dikey, z derinlik
  acceleration  telefonun anlık ivmesi; tek değer mi vektör mü olduğu netleşecek
```

- **Zaman ve sıra Yiğit'ten alınmaz.** Yiğit tarafı zaman damgası sağlayamaz. Detector her
  çağrıyı kendi `IClock` saatiyle damgalar; sıra çağrı sırasıdır.
- **Savuruş yönden çıkarılır.** Kılıcın baktığı yön saldırı yönü değildir; ardışık iki
  yön arasındaki fark kılıç ucunun hareketini verir:
  `swingAngle = atan2(Δy, Δx)`, `incomingAngle = Normalize(swingAngle + 180°)`,
  hız = `|Δyön| / Δt`.
- **İvme saldırının başlangıcını ve şiddetini güçlendirir.** Ani ivme artışı, açı farkından
  daha erken bir başlangıç işareti verebilir; eşikler kayıtlarla ayarlanır.
- **Saplama kapsam dışıdır.** Konum izlenemediği için elin ileri itilmesi güvenilir biçimde
  ayırt edilemez. Her saldırı ekran düzleminde bir savuruş olarak yorumlanır.
- Detector yön vektörünü birim uzunluğa normalize eder.

Kabul edilen varsayımlar (2026-10-22; gerçek veriyle farklı çıkarsa değiştirilir):

- **Eksenler: +x sağ, +y yukarı, +z düşmana doğru** (Unity varsayılanı). Yön, oyuncunun
  nötr tutuşta yaptığı kalibrasyona görelidir (ADR-0008); bu referansta aşağı bakan kılıç
  (0, −1, 0) → 270° olur ve README'deki açı standardıyla uyuşur.

Eksen dönüşümü Detector içinde tek yerde tutulur; varsayım değişirse yalnızca orası
güncellenir.

Açık konu: Yiğit tarafının vuruşu kendi kodunda mı algıladığı, algılıyorsa hareketin
başında mı yoksa en hızlı anında mı algıladığı. Düşmanın darbeden önce tepki verebilmesi
için başlangıç anı gerekir.

## Alternatifler

- Attack Detector'ı Yiğit'e vermek. Yiğit'in tasarlamadığı ve bilmediği bir işi üstlenmesi
  gerekir; sözleşmenin iç mantığı Atakan'dadır.
- Telefonun `AttackEvent` üretmesi. ADR-0008'de reddedildi.
- Zaman damgası ve sıra numarasını Yiğit tarafından almak. Sağlanamadığı ve aynı thread'deki
  çağrılarda gerekmediği için seçilmedi.
- Saplamayı desteklemek. Telefon konum izleyemediği ve Yiğit tarafı saplamayı ayırt
  edemediği için 2026-10-23'te kapsamdan çıkarıldı; gerekli veri olursa yeni ADR ile
  yeniden değerlendirilebilir.

## Sonuçlar

### Olumlu

- Hareketten savunma kararına kadar bütün yorumlama tek modülde ve tek sorumlu kişidedir.
- Yiğit'in işi küçülür: yalnızca hareket örneklerini sağlar.
- Gürültü filtreleri ve fake çıkarımı savunma kararıyla tutarlı tasarlanır.

### Olumsuz ve riskler

- Atakan'ın kapsamı büyür; sinyal işleme (eşik, histerezis, yumuşatma) öğrenilmelidir.
- Eşikler ve süreler gerçek telefon kayıtları olmadan ayarlanamaz.
- Hız hesabı kare hızına bağlıdır; düşük veya dalgalı FPS'te yumuşatma gerekebilir.
- Eksen işaretleri yanlış varsayılırsa sol/sağ ve üst/alt ters çıkar; ilk kayıtla doğrulanmalıdır.

## Doğrulama

- Sentetik tek savuruş tam olarak bir `attackId` üretmelidir.
- Yukarı bakan kılıcın ucu sağa hareket ettiğinde `incomingAngle` 180° (soldan) olmalıdır.
- Savuruş sırasındaki kısa hız düşüşü saldırıyı ikiye bölmemelidir.
- Eşiğin altındaki titreşim saldırı üretmemelidir.
- Enes'in uygulamasıyla kaydedilen savuruşlar, kayıttaki hareket sayısı kadar saldırı
  üretmelidir.
