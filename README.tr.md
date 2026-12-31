# Commit Dungeon

**Herhangi bir git geçmişini zindana çeviren bir terminal roguelike'ı.** Her commit bir oda, her büyük diff bir boss.

[English README](README.md)

![Oynanış](docs/gameplay.gif)

Son commit'inden başla, yılların dibine in ve son boss'u yen: **İlk Commit**.
Ölürsen `git blame` seni kimin commit'inin öldürdüğünü söyler.

Oyun İngilizce açılır. **Türkçe için `T` tuşuna bas**, seçimin hatırlanır.

## Kendi projeni nasıl oynarsın

**1. Tarayıcıda.** **[whitich.github.io/commit-dungeon](https://whitich.github.io/commit-dungeon/)** adresini aç, `sahip/repo` yaz
ve Aç'a bas. Kurulum yok. Herkese açık her GitHub reposunda çalışır, ayrıca her gün herkes için yeni bir günün zindanı var.

**2. Bilgisayarında, özel projelerde de.** Oyunu [sürümler sayfasından](https://github.com/Whitich/commit-dungeon/releases) indir ve aç.

- Windows: proje klasörünü `commit-dungeon.exe` dosyasının üstüne sürükle.
- Her sistemde: terminalde projenin yoluyla çalıştır, `./commit-dungeon projenin/yolu`.

Projene hiçbir şey eklemezsin. Oyun yalnızca git geçmişini okur ve bilgisayarından dışarı veri göndermez.

Programlar imzalı değil. Windows ilk açılışta uyarırsa *Ek bilgi*, sonra *Yine de çalıştır* seçeneğine bas.
macOS'ta bir kez `xattr -d com.apple.quarantine commit-dungeon` çalıştır.

**3. Projeni başkaları da oynasın.** Bu düğmeyi kendi `OWNER/REPO` bilginle README dosyana koy:

```markdown
[![Play this repo](https://img.shields.io/badge/play-this%20repo%20as%20a%20dungeon-5fd7d7)](https://whitich.github.io/commit-dungeon/?repo=OWNER/REPO)
```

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

## Terminal sürümü hakkında

Terminal sürümü internetsiz ve özel repolarda da çalışır, gerçek diff boyutlarını ve dosya türlerini okur.
Tarayıcı sürümü bu ikisini tahmin eder, çünkü GitHub bir sayfanın sorabileceği bilgiyi sınırlar.

Kendi projeni oynamak için git kurulu olmalı. Oyunu kendin derlemek istersen git ve [.NET 10 SDK](https://dotnet.microsoft.com/download) gerekir.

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
