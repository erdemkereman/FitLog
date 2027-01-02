# FIT-054 — Mobil uygulama, yerel geliştirme paketi

Bu değişiklikler FIT-053 altyapı sürümünün üstüne hazırlanmıştır. Sunucu, registry ve SQL mimarisi değişmedi; mevcut iOS/Android Expo Router projesi genişletildi. Üretime deploy edildiği veya iPhone üzerinde çalıştığı henüz doğrulanmadı.

## Neler eklendi?
- Oturum: kayıt, giriş, /me ile oturum doğrulama, çıkış; native cihazlarda JWT Expo SecureStore/Keychain/Keystore içinde, web'de yalnızca bellekte. JWT, API origin ile eşleştirilir; 401 durumunda oturum temizlenir. Refresh token backend'de yok; süre bittiğinde yeniden giriş gerekir.
- Program yönetimi: program listeleme/oluşturma/güncelleme/silme, katalogdan planlanan egzersiz ekleme/güncelleme/silme, ayrıntılı plan setleri.
- Aktif antrenman: programdan antrenman oturumu başlatma, aktif oturumları yeniden açma, egzersiz ve gerçek set kaydetme, oturumu tamamlama.
- Geçmiş: tamamlanan antrenman geçmişi, detay, toplam yük ve aktif egzersizde önceki performans.
- Arayüz: mevcut koyu tema, üç sekme, yüklenme/boş/hata durumları, form doğrulama, silme/tamamlama onayı, bağlantı teşhisi.

## Gerekli iki ek API değişikliği
- WorkoutDto.Id, veritabanından gelen gerçek kayıt ID'si ile create/list/detail yanıtlarında döner. POST gövdesindeki ID entity'ye atanmaz. Mevcut sahiplik filtresi geçerlidir.
- GET /api/WorkoutSession/active, yalnızca JWT'nin sahibine ait tamamlanmamış oturumları verir. /history sözleşmesi ve tamamlanmış oturum kuralları değişmedi. Veritabanı şemasında değişiklik yok.
- Ownership integration testlerine ID ve aktif session kontrolleri eklendi.

## Doğrulama (Windows, proje kökü)
    dotnet test
    cd mobile
    npm ci
    npm run typecheck
    npm test

Sonrasında `npm start` çalıştır. Expo Go'nun cihazdaki SDK ile uyumlu olması gerekir. Expo Go bağlantısı tek başına API'ye ulaşmayı sağlamaz. `mobile/.env` içinde kullanıcı tarafından ulaşılabilen, geçerli sertifikalı HTTPS API origin'i yer almalı (EXPO_PUBLIC_API_URL). Bu değer gizli değildir. API anahtarları, JWT imza anahtarı, SQL şifresi veya kullanıcı parolası EXPO_PUBLIC_* alanlarına konmaz.
HTTP üzerinde sadece mevcut geliştirme sağlık kontrolü çalışabilir; giriş ve tüm yetkili işlemler HTTPS ister. Telefonun localhost'u Windows bilgisayarı değildir. Güvenilir HTTPS erişimi hazır değilse production/staging sunucusunu bekle; güvenlik kontrolünü kapatma.

## Gerçek cihaz senaryosu (henüz doğrulanmadı)
1. Kayıt → giriş → uygulamayı kapat/aç → /me doğrulaması → çıkış → tekrar giriş.
2. Program oluştur → listele → güncelle → katalogdaki egzersizi ekle → set planı oluştur. Yeni production DB'de katalog boşsa yetkili Admin hesabı ile mevcut Exercise API üzerinden örnek katalog hazırlanmadan egzersiz eklenemez; normal kullanıcıya Admin yetkisi verilmez.
3. Program başlat → aktif oturumu tekrar aç → egzersiz ekle → gerçek set gir → tamamla → geçmişte detayı kontrol et.
4. Aynı set numarası, yanlış veri, token süresi, bağlantı kesilmesi, yanlış hesap ile oturum erişimi ve farklı API origin'i senaryolarını dene.
5. Telefon ve backend erişimi doğrulandıktan sonra cihaz testi ve nihai release değerlendirilir.

Mevcut API tamamlanmış oturumun setlerini düzenleme/silme endpoint'i sağlamıyor; mobilde sadece yeni set kayıtları yapılır. Bir ağ hatası sonrası yazma işlemini otomatik tekrarlama: önce sunucu listesini yenile. Web tarayıcı, native iPhone için tasarlanan onay diyalogları ve API CORS nedeniyle desteklenen yayın hedefi değildir. Jenkins mobil test aşaması ve gerçek cihaz testleri daha sonra eklenmeli.
