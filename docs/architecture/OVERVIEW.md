# Düşman Savunma Modülü — Mimari Genel Bakış

Bu belge Atakan'ın geliştireceği modülün iç yapısını ve dış sistemlerle sınırını
tanımlar. Telefon, sensör, kılıç, animasyon, hasar ve tur sistemlerinin iç
uygulaması bu modülün kapsamında değildir.

## Modül sınırı

```mermaid
flowchart TB
    subgraph Mobil["Mobil Katman (Enes / Alkan)"]
        P[Telefon hareket verisi]
        B[Telefondaki Başlat / Bitir]
    end

    subgraph UnityCore["Unity Algılama & Tur Otoritesi (Yiğit / Latif)"]
        M[Sword Motion Adapter]
        K[Ekrandaki kılıç hareketi]
        D[Attack Detector]
        R[Round Manager]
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
        Y[Animator Adapter]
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

    %% Savunma ve görsel çıktı
    FSM -->|State ve block window| C
    FSM -->|State ve sektör| Y
    C -->|CombatResult: Blocked / Hit / Missed| FSM
    C -.->|Tamamlanan saldırı sonucu| Tracker
```

Modülün iç akışı:

```text
AttackEvent → PlayerPatternTracker → DefenseDecisionStrategy
                                         ↓
                                  EnemyDefenseFSM
```

## Atakan'ın bileşenleri

### Player Pattern Tracker

Mevcut turdaki tamamlanmış ve benzersiz saldırılardan sekiz sektörlü eğilim ve
profil güveni üretir. Ham sensör paketlerini yorumlamaz.

### Defense Decision Strategy

`AttackEvent` ile oyuncu örüntüsünü birleştirerek `DefenseCommand` üretir. Temel
strateji anlık saldırıyı; adaptif strateji geçmişi ikincil sinyal olarak kullanır.
Animasyon oynatmaz ve blok sonucunu belirlemez.

### Enemy Defense FSM

`Observing`, `Reacting`, `Blocking`, `Hit` ve `Recovering` durumlarıyla savunmanın
yaşam döngüsünü yönetir. Animator Controller ayrıntılarını bilmez.

## Harici bağımlılıklar

| Harici sistem | Sağlaması gereken | Beklenen ekip |
|---|---|---|
| Attack Detector | Kılıç hareketinden `AttackEvent` | Unity kılıç ekibi; sözleşme Atakan ile doğrulanır |
| Round Manager | Tur olayları | Yiğit ve Latif |
| Combat Resolver | `Blocked`, `Hit`, `Missed` | Yiğit ve Latif |
| Animator Adapter | State/sektöre uygun görsel | Yiğit ve Latif |
| Connection State | Bağlantı durumu | Enes |

Atakan bu sistemler yerine test doubles kullanır. Gerçek uygulamalar hazır olduğunda
savunma modülünün iç karar kodu değiştirilmeden bağlanmalıdır.

Telefon `AttackEvent` veya çarpışma sonucu üretmez. Telefon hareket paketini sağlar;
`attackId` hareket saldırı eşiğini geçtiğinde PC tarafındaki `Attack Detector`
tarafından oluşturulur. Tur butonları da istek üretir; yetkili `Round Manager`
kesinleşmiş `RoundStarted` ve `RoundEnded` olaylarını yayımlar.

## Behavior ve FSM ilişkisi

Strategy, **hangi savunmanın seçileceğine** karar verir. FSM, **seçilen savunmanın
nasıl ve ne zaman uygulanacağını** yönetir.

```text
AdaptiveDefenseStrategy
  "Üst-sol sektörü için 220 ms sonra savun"
                       ↓
DefenseCommand
                       ↓
EnemyDefenseFSM
  Observing → Reacting → Blocking → Recovering
```

Farklı behavior'lar farklı FSM'ler değildir; aynı FSM'e farklı komut üreten
stratejilerdir.

## Değişmezler

- Aynı `attackId` savunmayı iki kez başlatamaz.
- Aynı anda yalnızca bir güncel state vardır.
- `Blocking` olmadan aktif blok penceresi açılamaz.
- Tur dışında yeni savunma başlamaz.
- Adaptasyon kapatılsa da temel savunma çalışır.
- Savunma modülü hasar veya başarılı blok ilan etmez.

## Önerilen kod sınırları

Bu adlar uygulama başlangıç önerisidir:

```text
EnemyDefense/
  Domain/        AttackEvent, DefenseCommand, DefenseSector, CombatResult
  FSM/           StateMachine ve savunma state'leri
  Decision/      DirectDefenseStrategy, AdaptiveDefenseStrategy
  Adaptation/    PlayerPatternTracker
  Integration/   EnemyDefenseController, DefenseAnimationAdapter
  Configuration/ DefenseSettings
  Tests/EditMode/ FSM, açı, karar stratejisi ve örüntü testleri
```

`Tests/EditMode` ve test doubles Atakan'ın sorumluluğundadır. Bunlar Unity Test
Framework ile çalışır; Yiğit/Latif'in oyun sahnesi veya gerçek telefon bağlantısı
hazır olmadan AI çekirdeğini doğrular.
