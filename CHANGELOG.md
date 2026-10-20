# Değişiklik Günlüğü

Bu dosya projedeki kullanıcıya görünen, entegrasyonu etkileyen ve mimari kapsamı
değiştiren gelişmeleri kaydeder. Biçim, [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
yaklaşımını temel alır.

## [Unreleased]

### Added

- Proje kapsamını ve ekip sorumluluklarını açıklayan ana README eklendi.
- Fazlar, bağımlılıklar ve tamamlanma kapıları için faz rehberi eklendi.
- Sistem bileşenleri ve uçtan uca veri akışı belgelendi.
- ADR şablonu ve kronolojik karar dizini eklendi.
- Faz rehberi Atakan'ın düşman savunma sorumluluğuna göre daraltıldı; diğer ekip işleri dış bağımlılık olarak işaretlendi.
- Prompt örnekleri yerine FSM tasarımı, küçük adımlarla uygulama, test, hata ayıklama ve öğrenme kontrolü odaklı geliştirme rehberi eklendi.
- README yalnızca düşman savunma AI deposunu tarif edecek şekilde daraltıldı; veri akışı, açı standardı, saldırı/tur yaşam döngüsü ve Mermaid FSM diyagramı eklendi.
- Nötr telefon tutuşu kalp merkezinin altında, ekran sağa ve sanal kılıç `270°` aşağı bakacak biçimde netleştirildi.
- AI testleri, test doubles ve kayıt oynatma girdilerinin Atakan'a ait olduğu mimari diyagramlarda belirtildi.

### Changed

- `RoundActive` birleşik state'i geri getirildi; tur bitişi veya bağlantı kopması tüm savunma state'lerini güvenli biçimde keser.
- FSM geçişleri `DefenseCommand`, `CombatResult` ve blok penceresi süresiyle tutarlı hale getirildi.
- Mimari akış şeması güncellendi: `PlayerPatternTracker`, `Animator Adapter`, tur sıfırlama döngüsü ve alt sistem sınırları (`Mobil`, `Unity`, `AI`) şemaya eklendi; Mermaid yerleşim bozukluğu giderildi.

### Decisions

- [ADR-0001](docs/adr/0001-mvp-scope.md): MVP, 60 saniyelik ve savunma yapan tek düşmanlı skor deneyimi olarak sınırlandı.
- [ADR-0002](docs/adr/0002-single-defense-fsm.md): Tek savunma FSM'i ve değiştirilebilir karar stratejileri seçildi.
- [ADR-0003](docs/adr/0003-continuous-angle-eight-sectors.md): 360 derece saldırı açısı korunurken savunma sekiz bölgeye ayrıldı.
- [ADR-0004](docs/adr/0004-rule-based-adaptation.md): MVP adaptasyonu için eğitilmiş model yerine tur içi örüntü takibi seçildi.
- [ADR-0005](docs/adr/0005-combat-data-contracts.md): Mobil giriş ile AI arasındaki `AttackEvent` ve `DefenseCommand` sözleşmeleri tanımlandı.
- [ADR-0006](docs/adr/0006-input-source-independence.md): Unity dövüş çekirdeğinin telefon bağlantısından bağımsız geliştirilebilmesi kararlaştırıldı.
- [ADR-0007](docs/adr/0007-enemy-defense-ownership-boundary.md): Atakan'ın sorumluluğu düşman savunma modülüyle sınırlandı.
- [ADR-0008](docs/adr/0008-motion-attack-round-lifecycle.md): Hareket koordinatı, saldırı kimliği ve tur otoritesi tanımlandı.

## [0.0.0] - 2026-10-19

### Added

- Depo oluşturuldu.
