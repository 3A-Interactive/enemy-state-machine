# Gyroslash — Enemy Defense AI

Bu depo **Gyroslash oyununun tamamı değildir**. Yalnızca Atakan'ın geliştirdiği
düşman savunma AI modülünü, bu modülün veri sözleşmelerini, testlerini ve mimari
kararlarını içerir.

Mobil uygulama, socket bağlantısı, sensör okuma, Unity arenası, oyuncu kılıcı,
animasyon klipleri, çarpışma/hasar ve skor sistemi bu deponun uygulama kapsamı
dışındadır. Bu sistemlerin düşman AI ile konuştuğu sınırlar burada belgelenir ve
gerçek sistemler hazır olana kadar test doubles ile taklit edilir.

## AI modülünün amacı

- Oyuncunun 360 derecelik kılıç saldırısını `AttackEvent` olarak almak.
- Saldırının geldiği açıyı sekiz savunma sektöründen birine çevirmek.
- Tek bir FSM ile tepki, blok, darbe alma ve toparlanma zamanlamasını yönetmek.
- Aynı turdaki oyuncu örüntülerini izleyerek sınırlı ve açıklanabilir biçimde
  adapte olmak.
- `DefenseCommand` ve blok penceresini Unity tarafına bildirmek.

MVP'de düşman yalnızca savunur; oyuncuya saldırmaz. PPO, MLP ve LSTM kullanılmaz.

## Sistem sınırı ve veri akışı

Telefon düşmana `AttackEvent`, animasyon adı, blok sonucu veya hasar sonucu
göndermez. Telefon yalnızca zaman damgalı kılıç hareket verisini gönderir. Unity
tarafı bu veriyi kılıca uygular ve saldırı yaşam döngüsünü çıkarır.

```mermaid
flowchart TB
    subgraph Mobil["Mobil Katman (Enes / Alkan)"]
        P[Telefon hareket verisi]
        B[Telefondaki Başlat / Bitir]
    end

    subgraph UnityCore["Unity Algılama & Tur Otoritesi (Yiğit / Latif)"]
        M[Unity Sword Motion Adapter]
        K[Ekrandaki kılıç hareketi]
        D[Attack Detector]
        R[Unity Round Manager]
    end

    subgraph AI["Düşman Savunma AI Modülü (Atakan)"]
        Tracker[Player Pattern Tracker]
        Strategy[Defense Decision Strategy]
        FSM[Enemy Defense FSM]
        TestSrc["AI Tests / Test Doubles / Replay Input"]

        Tracker -->|Örüntü Profili| Strategy
        Strategy -->|DefenseCommand| FSM
    end

    subgraph UnityCombat["Unity Çözümleme & Görsel (Yiğit / Latif)"]
        C[Combat Resolver]
        Y[Harici Animator Adapter]
    end

    %% Tur yaşam döngüsü
    B -->|StartRequested / StopRequested| R
    R -->|RoundStarted / RoundEnded| FSM
    R -->|Tur Sıfırlama| Tracker

    %% Saldırı hattı
    P --> M --> K --> D
    D -->|AttackEvent| Tracker
    D -->|AttackEvent| Strategy
    TestSrc -.->|Sahte AttackEvent| Strategy
    TestSrc -.->|Sahte AttackEvent| Tracker

    %% Çıkış ve dövüş çözümleme
    FSM -->|State ve block window| C
    FSM -->|State ve sektör| Y
    C -->|CombatResult: Blocked / Hit / Missed| FSM
    C -.->|Tamamlanan saldırı| Tracker
```

Sorumluluk ayrımı:

| Parça | Sorumluluk |
|---|---|
| AI sözleşmeleri, açı standardı, karar stratejisi, FSM ve örüntü takibi | Atakan |
| Unity Edit Mode AI testleri, test doubles ve kayıt oynatma girdileri | Atakan |
| Telefon arayüzü ve telefon-PC bağlantısı | Enes |
| Sensör okuma, kalibrasyon ve hareket paketleri | Alkan |
| Unity kılıcı, gerçek `AttackDetector`, animasyon ve `CombatResolver` entegrasyonu | Yiğit ve Latif; AI sınırı Atakan ile birlikte doğrulanır |
| Turun gerçek zamanlayıcısı, skor ve oyun akışı | Yiğit ve Latif |

Atakan diğer sistemlerin gerçek uygulamasını beklemeden sahte hareket, saldırı,
dövüş sonucu ve tur olaylarıyla modülünü geliştirebilir.

## Açı ve telefon tutuş standardı

Tüm açılar **oyuncunun/kameranın bakışına göre** normalize edilir:

| Açı | Yön |
|---:|---|
| `0°` | sağ / doğu |
| `45°` | üst-sağ / kuzeydoğu |
| `90°` | üst / kuzey |
| `135°` | üst-sol / kuzeybatı |
| `180°` | sol / batı |
| `225°` | alt-sol / güneybatı |
| `270°` | alt / güney |
| `315°` | alt-sağ / güneydoğu |

Pozitif açı saat yönünün tersine artar ve bütün değerler `[0, 360)` aralığına
getirilir. Unity UI veya cihaz eksenleri farklıysa düzeltme giriş adaptöründe
yapılır; FSM ham ekran/jiroskop eksenlerini bilmez.

Nötr kılıç tutuşunda oyuncu kolunu doğal biçimde salar; telefon kalp merkezinin
altında, sanal kılıç aşağıyı gösterecek şekilde `270°` konumundadır. Telefonun ekran
yüzü oyuncunun sağına bakmaya devam eder. Oyuncu bu pozda **Kalibre Et** seçeneğini
kullanır. Sensör için bu poz göreli sıfırdır; Unity adaptörü bu sıfırı görsel kılıcın
`270°` başlangıç açısına eşler. Böylece farklı telefonların sensör eksenleri ve küçük
tutuş farkları savunma koduna sızmaz. Uygulama ekran yönünü oyun sırasında
kilitlemelidir.

`swingAngle`, kılıcın hareket ettiği yönü; `incomingAngle`, saldırının düşmana
geldiği tarafı anlatır. Örneğin kılıç ekranın sağından sola ilerliyorsa hareket
yönü ile savunulacak geliş tarafı aynı açı değildir. Düşman kararı
`incomingAngle` kullanır.

## Saldırı yaşam döngüsü ve `attackId`

`attackId` düşmana temas edildiğinde değil, kılıç hareketi saldırı başlangıç
eşiğini geçtiğinde PC'deki `AttackDetector` tarafından üretilir. Düşmanın darbeden
önce tepki verebilmesi için olay sırası şöyledir:

1. Kılıç hızı başlangıç eşiğini belirli bir kısa süre aşar.
2. Yeni `attackId` üretilir ve `Started` yayımlanır.
3. Aynı savuruş boyunca `Active` güncellemeleri aynı kimliği taşır.
4. Kılıç hızı bitiş eşiğinin altında kısa bir sakinleşme süresi kalınca `Ended`
   yayımlanır.
5. Tur biter veya bağlantı kesilirse açık saldırı `Cancelled` olur.

Çarpışma yeni kimlik üretmez. `CombatResolver`, teması o anda açık olan
`attackId` ile ilişkilendirip `Blocked`, `Hit` veya `Missed` sonucunu verir. Aynı
savuruşun birden fazla collider teması ikinci kez hasar veya ikinci savunma
başlatmamalıdır.

Başlangıç ve bitiş için ayrı eşikler ve kısa bir sakinleşme süresi kullanılmalıdır.
Tek eşik sensör gürültüsünde aynı hareketi art arda saldırı olarak bölebilir.

## Tur yaşam döngüsü

Telefondaki **Başlat** ve **Bitir** düğmeleri doğrudan AI state'i değiştirmez;
Unity'ye `StartRequested` ve `StopRequested` yollar. Yetkili `Round Manager`:

- isteği doğrular,
- 60 saniyelik süreyi PC'de tutar,
- `RoundStarted` veya `RoundEnded` yayımlar,
- skor ve yeniden başlatma kurallarını yönetir.

AI yalnızca bu kesinleşmiş tur olaylarını tüketir. Böylece geciken, yinelenen veya
bağlantı sonrası tekrar gelen mobil mesajlar iki tur başlatamaz. Süre dolması da
telefon bağlantısından bağımsız çalışır.

## Düşman savunma state machine'i

Aşağıdaki Mermaid kodu GitHub/GitLab önizlemesinde doğrudan state machine resmi
olarak oluşturulur. `RoundActive` dışındaki `Inactive`, oyun yaşam döngüsü kapısıdır;
çekirdek savunma FSM'i beş state'ten oluşur.

```mermaid
stateDiagram-v2
    direction TB

    [*] --> Inactive
    Inactive --> RoundActive: RoundStarted
    RoundActive --> Inactive: RoundEnded / Disconnect

    state RoundActive {
        [*] --> Observing

        Observing --> Reacting: DefenseCommand
        Reacting --> Blocking: reactionDelay elapsed
        Reacting --> Hit: CombatResult.Hit
        Reacting --> Recovering: Attack Cancelled / Missed

        Blocking --> Recovering: Blocked / Missed / Attack Ended / block window elapsed
        Blocking --> Hit: CombatResult.Hit

        Hit --> Recovering: hitReaction elapsed
        Recovering --> Observing: recovery elapsed
    }
```

Strategy **hangi sektörün ve tepki süresinin seçileceğine**, FSM ise seçilen
savunmanın **ne zaman başlayıp biteceğine** karar verir. Blok veya hasar sonucunu
FSM tahmin etmez; `CombatResolver` sonucunu bekler.

## Unity sürüm politikası

Bu depoda henüz Unity projesi bulunmadığı için sürüm sabitlenmemiştir. “Unity 6.5”
tek başına yeterli değildir. Yiğit proje oluşturduktan sonra
`ProjectSettings/ProjectVersion.txt` içindeki tam sürüm (örneğin
`6000.5.11f1`) bütün ekip tarafından kullanılmalıdır. Projeyi farklı bir ana veya
yama sürümünde açıp yükseltme işlemi yalnızca ekip kararıyla yapılır.

AI çekirdeği ayrı bir harici `.NET` projesinde değil, Unity projesindeki saf C#
assembly'sinde tutulur. FSM ve karar testleri Atakan'ın sahip olduğu Unity Edit Mode
test assembly'sinde; Animator, collider ve zaman entegrasyonu daha sonra Play Mode
testlerinde çalıştırılır.

## MVP kuralları

- Oyuncu yalnızca telefondaki hareketlerle saldırır.
- Saldırı açısı süreklidir; savunma sekiz sektöre ayrılır.
- Düşman yalnızca savunur.
- Tek savunma FSM'i kullanılır.
- Adaptasyon yalnızca mevcut turdaki örüntülere dayanır ve tur sonunda sıfırlanır.
- Bir tur 60 saniyedir; amaç maksimum hasar/skordur.
- Mobil yalnızca hareket ve kullanıcı isteği gönderir; blok/hasar kararı PC'dedir.

## Belgeler

- [Atakan — düşman savunma FSM'i faz rehberi](docs/PHASE_GUIDE.md)
- [Düşman savunma modülü mimarisi](docs/architecture/OVERVIEW.md)
- [AI destekli geliştirme ve öğrenme rehberi](docs/AI_ASSISTED_DEVELOPMENT.md)
- [ADR dizini ve karar günlüğü](docs/adr/README.md)
- [Değişiklik günlüğü](CHANGELOG.md)

## Çalışma kuralı

Yeni ve önemli bir mimari karar uygulanmadan önce `docs/adr` altında kaydedilir.
Kullanıcı davranışını veya ekip entegrasyonunu etkileyen değişiklikler
`CHANGELOG.md` dosyasının `Unreleased` bölümüne eklenir.
