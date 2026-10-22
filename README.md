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
- Saldırının geldiği açıyı sekiz geliş sektöründen birine, ardından üç koruma
  yönü veya kaçınma eylemine çevirmek.
- Tek bir FSM ile tepki, koruma, kaçınma, toparlanma ve KO zamanlamasını yönetmek.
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

    subgraph UnityCore["Unity Kılıç & Tur Otoritesi (Yiğit / Latif)"]
        M[Unity Sword Motion Adapter]
        K[Ekrandaki kılıç hareketi]
        R[Unity Round Manager]
    end

    subgraph AI["Düşman Savunma AI Modülü (Atakan)"]
        D[Attack Detector]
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
    P --> M --> K -->|Kılıç yönü x, y, z + saplama sinyali| D
    D -->|AttackEvent| Tracker
    D -->|AttackEvent| Strategy
    TestSrc -.->|Sahte AttackEvent| Strategy
    TestSrc -.->|Sahte AttackEvent| Tracker

    %% Çıkış ve dövüş çözümleme
    FSM -->|State ve block window| C
    FSM -->|State ve savunma eylemi| Y
    C -->|CombatResult: Blocked / Hit / Missed| FSM
    C -.->|Tamamlanan saldırı| Tracker
```

Sorumluluk ayrımı:

| Parça | Sorumluluk |
|---|---|
| AI sözleşmeleri, açı standardı, saldırı algılama (`AttackDetector`), karar stratejisi, FSM ve örüntü takibi | Atakan |
| Unity Edit Mode AI testleri, test doubles ve kayıt oynatma girdileri | Atakan |
| Telefon arayüzü ve telefon-PC bağlantısı | Enes |
| Sensör okuma, kalibrasyon ve hareket paketleri | Alkan |
| Unity kılıcı ve hareket örnekleri, animasyon ve `CombatResolver` entegrasyonu | Yiğit ve Latif; AI sınırı Atakan ile birlikte doğrulanır |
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
geldiği tarafı anlatır. Düzlemsel savuruşta
`incomingAngle = Normalize(swingAngle + 180°)` olur. Örneğin kılıç soldan sağa
ilerliyorsa `swingAngle=0°`, fakat darbe soldan geldiği için
`incomingAngle=180°` olur. PC `AttackDetector` bu iki açıyı üretir; düşman kararı
yalnızca `incomingAngle` kullanır.

Düşman modülü sürekli `incomingAngle` değerini sekiz `AttackDirectionSector`
değerinden birine sınıflandırır. Bu geliş sektörü daha sonra `GuardLeft`,
`GuardRight`, `GuardUp` veya `Dodge` eylemine eşlenir. Böylece 360° saldırı bilgisi
korunurken sekiz ayrı savunma animasyonu zorunlu olmaz.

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
çekirdek savunma FSM'i yedi state'ten oluşur.

```mermaid
stateDiagram-v2
    direction TB

    [*] --> Inactive
    Inactive --> RoundActive: RoundStarted
    RoundActive --> Inactive: RoundEnded / Disconnect

    state RoundActive {
        [*] --> Observing

        Observing --> Reacting: DefenseCommand
        Reacting --> Guarding: reactionDelayMs + guardRaiseDurationMs elapsed
        Reacting --> Dodging: reactionDelayMs elapsed / action = Dodge
        Reacting --> Recovering: Attack Ended / Cancelled / Missed / Hit

        Guarding --> Recovering: Blocked / Hit / Missed / Attack Ended / Cancelled / activeDurationMs elapsed
        Dodging --> Recovering: dodgeDurationMs elapsed / Hit
        Recovering --> Observing: recoveryDurationMs elapsed

        Observing --> KnockedOut: EnemyKnockedOut
        Reacting --> KnockedOut: EnemyKnockedOut
        Guarding --> KnockedOut: EnemyKnockedOut
        Dodging --> KnockedOut: EnemyKnockedOut
        Recovering --> KnockedOut: EnemyKnockedOut
        KnockedOut --> Observing: respawnDurationMs elapsed
    }
```

Strategy **hangi koruma/kaçınma eyleminin ve tepki süresinin seçileceğine**, FSM ise seçilen
savunmanın **ne zaman başlayıp biteceğine** karar verir. Blok veya hasar sonucunu
FSM tahmin etmez; `CombatResolver` sonucunu bekler.

## Unity sürüm politikası

Bu depo, AI modülünü test etmek için **Unity 6000.6.6f1** ile açılan küçük bir host
projesi içerir ([ADR-0010](docs/adr/0010-unity-host-project-and-package.md)). “Unity
6.5” gibi kısa ifadeler yeterli değildir; tam sürüm
`ProjectSettings/ProjectVersion.txt` içindedir. Yiğit'in oyun projesi farklı bir tam
sürüm kullanırsa bu depo o sürüme ekip kararıyla geçirilir.

AI çekirdeği ayrı bir harici `.NET` projesinde değil, yerel UPM paketi olarak
`Packages/com.gyroslash.enemydefense` altında tutulur:

```text
Runtime/       EnemyDefense.Runtime     saf C#, UnityEngine referansı kapalı
Tests/Editor/  EnemyDefense.Tests.Editor Edit Mode testleri ve test doubles
```

Testleri Unity Editor'da **Window → General → Test Runner → EditMode** üzerinden veya
komut satırından çalıştırın:

```bash
/Applications/Unity/Unity-6000.6.6f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -nographics -projectPath . \
  -runTests -testPlatform EditMode -testResults TestResults/editmode.xml
```

Animator, collider ve zaman entegrasyonu daha sonra Play Mode testlerinde çalıştırılır.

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
