# EasyTranslator Kullanım Kılavuzu

EasyTranslator, kopyaladığınız metinleri anında çevirmenizi, kelime kelime analiz etmenizi ve kaydetmenizi sağlayan akıllı bir çeviri asistanıdır. Google, DeepL ve Gemini AI motorlarını destekler.

---

## 🚀 Başlangıç ve İlk Kurulum

Uygulamayı kullanmaya başlamak çok basittir:
1. `EasyTranslator.exe` dosyasını çalıştırın.
2. Sağ alt köşede (Windows Sistem Tepsisi) "Mavi Dünya" ikonumuz belirecektir. Uygulama arka planda çalışmaya başlar.
3. Uygulamanın ana ekranına ulaşmak için sağ alttaki ikona tıklayabilirsiniz.

## 🎯 Nasıl Kullanılır? (Anında Çeviri)

EasyTranslator, siz internette gezinirken veya belge okurken arka planda sizi bekler.

1. Çevirmek istediğiniz bir metni (İngilizce vb.) farenizle seçin.
2. Klavyenizden **`Ctrl + C`** (Kopyala) tuşlarına basın.
3. Farenizin bulunduğu noktada anında şık bir **Çeviri Baloncuğu** açılacaktır.

### Çeviri Baloncuğu Özellikleri
- **Sürükle-Bırak:** Baloncuğu üst kısmından farenin sol tuşuyla tutarak ekranın istediğiniz yerine taşıyabilirsiniz.
- **Motor Değiştirme:** Sol üstteki ikonlardan çeviriyi anında Google, DeepL veya Gemini arasında değiştirebilirsiniz.
- **⭐ Kaydet:** Çeviriyi daha sonra tekrar incelemek veya çalışmak isterseniz "Kaydet" butonuna basarak kütüphanenize ekleyebilirsiniz.

---

## ⚙️ Çeviri Motorları ve API Ayarları

Uygulamanın en büyük gücü farklı yapay zeka ve çeviri altyapılarını sunmasıdır. Ana pencerede veya baloncukta "API Ayarları" kısmına girerek ayarlarınızı yapabilirsiniz.

### 1. Google Çeviri (Ücretsiz ve Varsayılan)
- Hiçbir ayar gerektirmez, doğrudan çalışır.
- Tek bir kelime seçtiğinizde o kelimenin **farklı sözlük anlamlarını** size kelime türlerine (isim, sıfat, zarf) göre gösterir.

### 2. DeepL Çeviri (Doğal ve Akıcı)
- Dünyanın en iyi nöral çeviri motorlarından biridir.
- Kullanmak için `deepl.com/pro-api` adresinden ücretsiz üye olup size verilen API anahtarını programa girmelisiniz. (Ücretsiz DeepL API anahtarları genellikle `:fx` ile biter).

### 3. ✨ Gemini AI (Kelime Eşleştirmeli Akıllı Çeviri)
- Cümle çevirisini yapar ve İngilizce kelimelerin Türkçe karşılıklarını **renklerle (fosforlu kalem efekti)** eşleştirerek gösterir. Dil öğrenenler için mükemmeldir.
- Kullanmak için `aistudio.google.com/app/apikey` adresine gidip tamamen ücretsiz bir API anahtarı almalı ve uygulamanın ayarlar kısmına yapıştırmalısınız.

---

## 📚 Kaydedilen Kelimeler Sözlüğü

Beğendiğiniz veya öğrenmek istediğiniz kelimeleri kaydettiğinizde, kendi kişisel sözlüğünüzü oluşturursunuz.
- **Kelime Arama:** Ana penceredeki arama çubuğunu kullanarak daha önce kaydettiğiniz kelimelerde arama yapabilirsiniz.
- **Kelime Silme:** Öğrendiğiniz bir kelimeyi listeden "Çöp Kutusu" ikonuna tıklayarak silebilirsiniz.
- **Toplu Temizleme:** Sağ üstteki çöp kutusu ikonundan tüm listeyi temizleyebilirsiniz.

---

## ❓ Sıkça Sorulan Sorular

**S: Çeviri baloncuğu çıkmıyor, ne yapmalıyım?**
C: Uygulamanın sağ alt köşede (saat yanında) açık olduğundan emin olun. Kopyalama işlemi sadece metin içerdiğinde baloncuk çıkar. Görsel vs. kopyalarsanız tepki vermez.

**S: Gemini / DeepL motoruna tıkladığımda çevirmiyor.**
C: Ana menüden "API Ayarları" (dişli çark) bölümüne giderek ilgili motorun API anahtarını doğru girdiğinizden emin olun. Anahtar girilmeden o motorlar çalışamaz.

**S: Programın verileri (kaydettiğim kelimeler ve ayarlarım) nerede tutuluyor?**
C: `EasyTranslator.exe` dosyasının bulunduğu klasörde `settings.json` ve `translations.db` (SQLite) adlı iki küçük dosya oluşturulur. Bu dosyaları silmezseniz verileriniz asla kaybolmaz. Uygulamayı başka bilgisayara taşırken `.exe` ile birlikte bu iki dosyayı da taşıyabilirsiniz.
