# Commit Dungeon

**Herhangi bir git geçmişini zindana çeviren bir terminal roguelike'ı.** Her commit bir oda, her büyük diff bir boss.

[English README](README.md)

### [▶ Tarayıcıda oyna](https://whitich.github.io/commit-dungeon/)

Kurulum yok. Herkese açık bir GitHub reposu yaz ya da günün zindanını dene.

![Oynanış](docs/gameplay.gif)

Son commit'inden başla, yılların dibine in ve son boss'u yen: **İlk Commit**.
Ölürsen `git blame` seni kimin commit'inin öldürdüğünü söyler.

Oyun İngilizce açılır. **Türkçe için `T` tuşuna bas**, seçimin hatırlanır.

## Dört karakter, on iki yetenek

| Karakter | Yetenek (`F`) |
| --- | --- |
| **Backend Geliştirici** - dayanıklı | **Force push**: etrafındaki herkese vurur ve duvara fırlatır |
| **Frontend Geliştirici** - sert vurur, kolay kırılır | **!important**: sıradaki vuruşun üç kat hasar verir |
| **SRE** - bütün tuzakları görür | **Rollback**: az önce kaybettiğin canı geri getirir |
| **Stajyer** - zayıf ama hızlı öğrenir | **Foruma sor**: rastgele bir şey olur, genelde işe yarar |

Her seviyede üç özellikten birini seçersin. Büyük harfle çizilen elit canavarlara dikkat: *Legacy* olanların canı iki kat,
*Async* olanlar iki kez hareket eder, *Deprecated* olanlar ölürken etrafındaki her şeyi bozar.

Oyun sonunda sonucunu katkı grafiği olarak kopyalayıp paylaşabilirsin.

## Bölüm, geçmişinin kendisi

| Geçmişinde | Zindanda |
| --- | --- |
| Her commit | Bir oda; girince mesajı ve yazarı görünür |
| Katın en büyük diff'i | Merdiveni koruyan boss |
| `fix:` commit'leri | Gizli tuzaklar |
| Merge commit'leri | Sunaklı bir kavşak: *ours* mu, *theirs* mı? |
| Test commit'leri | Zırh bulma şansı |
| Doküman commit'leri | Bayat Doküman ve bir lastik ördek |
| Revert'ler | Kaçmak için bir `git stash` |
| En çok değişen dosyanın türü | Canavar: C# ve Java'da Null Referans, JavaScript'te Callback İblisi, C, Rust ve Go'da Segfault Tazısı... |
| Değişen satır sayısı | Canavar sayısı ve puanın |

Aynı `HEAD` hep aynı zindanı verir, yani bir arkadaşınla aynı repoda yarışabilirsin. Yeni commit atınca zindan değişir.
Büyük repolardan örnek alınır: en fazla 8 odalı 7 kat.

## Terminalde oyna

Terminal sürümü internetsiz ve özel repolarda da çalışır, gerçek diff boyutlarını ve dosya türlerini okur.
Tarayıcı sürümü bu ikisini tahmin eder, çünkü GitHub bir sayfanın sorabileceği bilgiyi sınırlar.

Windows, Linux ve macOS için hazır programlar [sürümler sayfasında](https://github.com/Whitich/commit-dungeon/releases);
indirip aç ve bir reponun içinde çalıştır. Kendin derlemek istersen git ve [.NET 10 SDK](https://dotnet.microsoft.com/download) gerekir.

```bash
git clone https://github.com/Whitich/commit-dungeon
cd commit-dungeon
dotnet run --project src/CommitDungeon -- --demo         # uydurma bir geçmiş
dotnet run --project src/CommitDungeon -- /bir/repo/yolu # gerçek bir repo
```

Her yerden komut olarak çalıştırmak için:

```bash
dotnet pack src/CommitDungeon -o dist
dotnet tool install --global commit-dungeon --add-source dist
cd herhangi/bir/repo
commit-dungeon
```

| Seçenek | |
| --- | --- |
| `--demo` | Uydurma bir geçmişle oyna, repo gerekmez |
| `--daily` | Günün zindanını oyna, herkes için aynı |
| `--watch` | Oyun kendi kendini oynasın |
| `--lang en\|tr` | Dil; oyun içinde `T` ile de değişir |
| `--ascii` | Eski terminaller için düz ASCII duvarlar |

Pencere en az 80x24 olmalı. Oyun reponu yalnızca okur, hiçbir şeyi değiştirmez ve bilgisayarından dışarı veri göndermez.

## Tuşlar

| Tuş | |
| --- | --- |
| Oklar, `WASD` veya `HJKL` | Yürü. Saldırmak için canavara doğru yürü |
| `X` | Bir şey olana kadar otomatik keşfet |
| `F` | Yeteneğini kullan |
| `Boşluk` | Bir tur bekle ve tuzak ara |
| `Enter` veya `>` | Merdivenden in |
| `1` `2` `3` `4` | Kahve, lastik ördek, git blame, git stash |
| `T` | English / Türkçe |
| `?` | Yardım |
| `Q` | Çık |

İpucu: boss sarı bir `!` olunca yanından uzaklaş.

## Lisans

[MIT](LICENSE)
