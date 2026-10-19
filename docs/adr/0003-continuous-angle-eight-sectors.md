# ADR-0003: Sürekli saldırı açısı ve sekiz savunma bölgesi

- Tarih: 2026-10-19
- Durum: Accepted
- Karar sahipleri: Alkan, Atakan, Yiğit, Latif

## Bağlam

Telefon ve ekrandaki kılıç 360 derece hareket edebilir. Girdiyi yalnızca dört ana
yöne indirgemek çapraz hareketleri kaybeder. Düşman için sürekli 360 derece procedural
savunma ise animasyon, IK ve temas kapsamını MVP'nin ötesine taşır.

## Karar

Saldırı olayı gerçek `swingAngle` ve `incomingAngle` değerlerini derece cinsinden
koruyacaktır. Düşman savunması bu açıyı sekiz sektörden birine dönüştürecektir:
üst, üst-sağ, sağ, alt-sağ, alt, alt-sol, sol ve üst-sol.

Kılıcın hareket yönü ile saldırının geldiği taraf ayrı alanlar olarak tutulacaktır.

## Alternatifler

- Dört yönlü giriş ve savunma.
- Sürekli 360 derece procedural savunma.
- Yalnızca animasyon adını telefondan göndermek.

## Sonuçlar

### Olumlu

- Oyuncunun çapraz ve alt saldırıları korunur.
- Sekiz savunma animasyonu yönetilebilir bir içerik kapsamı sunar.
- Gerçek açı ileride daha hassas savunmaya geçiş için kaybolmaz.

### Olumsuz ve riskler

- Sektör sınırlarında titremeyi önlemek için histerezis veya yumuşatma gerekir.
- Sekiz yön için animasyon/poz üretim maliyeti dört yönden yüksektir.

## Doğrulama

Sektör merkezleri ve sınırlarının iki yanındaki açılar test edilmeli; küçük sensör
gürültüsü tek saldırı içinde sektörün sürekli değişmesine neden olmamalıdır.
