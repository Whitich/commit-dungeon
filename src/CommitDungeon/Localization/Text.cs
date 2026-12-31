using System.Globalization;

namespace CommitDungeon.Localization;

public enum Language { English, Turkish }

/// <summary>A name that is looked up when it is shown, not when it is stored.</summary>
public sealed record LocalizedName(string Key, params object[] Args);

/// <summary>
/// Every text in the game, English and Turkish side by side.
/// To add a language, add it to <see cref="Language"/> and give each entry one more text.
/// </summary>
public static class Text
{
    public static readonly IReadOnlyDictionary<string, string[]> Entries = new Dictionary<string, string[]>
    {
        // Title
        ["title.tagline"] = ["Every commit is a room. Every big diff is a boss.", "Her commit bir oda. Her büyük diff bir boss."],
        ["title.repo"] = ["{0}: {1:N0} commits, {2} floors deep", "{0}: {1:N0} commit, {2} kat derinlik"],
        ["title.story"] = ["Dig down through history and defeat the Initial Commit.", "Geçmişin dibine in ve İlk Commit'i yen."],
        ["title.start"] = ["[Enter] Start      [?] How to play      [Q] Quit", "[Enter] Başla      [?] Nasıl oynanır      [Q] Çık"],
        ["title.language"] = ["[T] Türkçe oyna", "[T] Play in English"],

        // Help
        ["help.title"] = ["HOW TO PLAY", "NASIL OYNANIR"],
        ["help.move"] = ["Arrows / WASD / HJKL   move, and attack by walking into things", "Oklar / WASD / HJKL    yürü; saldırmak için canavara doğru yürü"],
        ["help.explore"] = ["X                      explore automatically until something happens", "X                      bir şey olana kadar otomatik keşfet"],
        ["help.wait"] = ["Space                  wait one turn (and look for traps)", "Boşluk                 bir tur bekle (ve tuzak ara)"],
        ["help.descend"] = ["Enter or >             go down the stairs", "Enter veya >           merdivenden in"],
        ["help.items"] = ["1-4                    use an item", "1-4                    eşya kullan"],
        ["help.language"] = ["T                      switch language", "T                      dili değiştir"],
        ["help.quit"] = ["Q                      quit", "Q                      çık"],
        ["help.coffee"] = ["Coffee: heals you", "Kahve: can verir"],
        ["help.duck"] = ["Rubber duck: explains the whole floor and its traps", "Lastik ördek: bütün katı ve tuzakları gösterir"],
        ["help.blame"] = ["git blame: hurts every monster you can see", "git blame: gördüğün bütün canavarlara hasar verir"],
        ["help.stash"] = ["git stash: takes you back to the start of the floor", "git stash: seni katın başına ışınlar"],
        ["help.rooms1"] = ["fix commits hide traps, merge commits offer a choice,", "fix commit'leri tuzak saklar, merge commit'leri seçim sunar,"],
        ["help.rooms2"] = ["test commits may hold armour, and the biggest diff guards the stairs.", "test commit'lerinde zırh olabilir, en büyük diff merdiveni korur."],
        ["help.boss"] = ["When a boss gets ready for a big hit, step away!", "Boss büyük vuruşa hazırlanınca yanından uzaklaş!"],
        ["help.back"] = ["Press any key to go back", "Geri dönmek için bir tuşa bas"],

        // Status
        ["ui.floor"] = ["Floor {0}/{1}", "Kat {0}/{1}"],
        ["ui.hp"] = ["HP", "Can"],
        ["ui.stats"] = ["ATK {0}  DEF {1}  Lv {2} ({3}/{4})  Lines {5:N0}", "Sal {0}  Sav {1}  Sv {2} ({3}/{4})  Satır {5:N0}"],
        ["ui.items"] = ["1 Coffee:{0}  2 Duck:{1}  3 Blame:{2}  4 Stash:{3}", "1 Kahve:{0}  2 Ördek:{1}  3 Blame:{2}  4 Stash:{3}"],
        ["ui.keys"] = ["X explore  ? help  T Türkçe", "X keşfet  ? yardım  T English"],
        ["ui.corridor"] = ["Somewhere between two commits", "İki commit arasında bir yer"],
        ["ui.quit"] = ["Quit this run? [Y] yes  [N] no", "Oyundan çıkılsın mı? [E] evet  [H] hayır"],
        ["ui.small"] = ["Please make the window at least {0}x{1}.", "Lütfen pencereyi en az {0}x{1} yap."],

        // Merge shrine
        ["merge.title"] = ["MERGE CONFLICT", "MERGE ÇAKIŞMASI"],
        ["merge.ours"] = ["[1] ours:   +15 HP, +3 max HP", "[1] ours:   +15 can, +3 azami can"],
        ["merge.theirs"] = ["[2] theirs: +1 attack", "[2] theirs: +1 saldırı"],

        // Items
        ["item.coffee"] = ["coffee", "kahve"],
        ["item.duck"] = ["rubber duck", "lastik ördek"],
        ["item.blame"] = ["git blame", "git blame"],
        ["item.stash"] = ["git stash", "git stash"],
        ["item.linter"] = ["linter", "linter"],
        ["item.testsuite"] = ["test suite", "test paketi"],

        // Monsters
        ["monster.imp"] = ["Callback Imp", "Callback İblisi"],
        ["monster.null"] = ["Null Reference", "Null Referans"],
        ["monster.wraith"] = ["Indentation Wraith", "Girinti Hayaleti"],
        ["monster.slime"] = ["Specificity Slime", "CSS Balçığı"],
        ["monster.hound"] = ["Segfault Hound", "Segfault Tazısı"],
        ["monster.gremlin"] = ["Config Gremlin", "Config Gremlini"],
        ["monster.doc"] = ["Outdated Doc", "Bayat Doküman"],
        ["monster.deadlock"] = ["Deadlock", "Deadlock"],
        ["monster.heisenbug"] = ["Heisenbug", "Heisenbug"],
        ["monster.bigdiff"] = ["{0:N0}-Line Diff", "{0:N0} Satırlık Diff"],
        ["monster.initial"] = ["Initial Commit", "İlk Commit"],

        // Log
        ["log.floor"] = ["Floor {0} of {1}. The commits get older down here.", "Kat {0}/{1}. Aşağı indikçe commit'ler eskiyor."],
        ["log.floor.last"] = ["The last floor. Somewhere here is the Initial Commit.", "Son kat. İlk Commit buralarda bir yerde."],
        ["log.room.boss"] = ["Nobody reviewed this one. The biggest diff of the floor wakes up!", "Bunu kimse incelememiş. Katın en büyük diff'i uyanıyor!"],
        ["log.room.final"] = ["Here is where it all began. The Initial Commit wakes up!", "Her şey burada başladı. İlk Commit uyanıyor!"],
        ["log.room.fix"] = ["A fix commit. Watch your step.", "Bir fix commit'i. Bastığın yere dikkat et."],
        ["log.room.merge"] = ["A merge commit. Two histories meet at the shrine.", "Bir merge commit'i. İki geçmiş sunakta buluşuyor."],
        ["log.room.revert"] = ["A revert. It is as if nothing ever happened here.", "Bir revert. Sanki burada hiçbir şey olmamış."],
        ["log.room.test"] = ["A test commit. It feels a little safer in here.", "Bir test commit'i. Burası biraz daha güvenli geliyor."],
        ["log.room.docs"] = ["Documentation. Something in here is out of date.", "Dokümantasyon. Buradaki bir şey güncel değil."],
        ["log.room.feature"] = ["A new feature. New features attract bugs.", "Yeni bir özellik. Yeni özellikler bug çeker."],
        ["log.hit"] = ["You hit: {0} -{1} ({2}/{3} left)", "Vurdun: {0} -{1} (kalan {2}/{3})"],
        ["log.kill"] = ["Resolved: {0}", "Çözüldü: {0}"],
        ["log.hurt"] = ["{0} hits you: -{1} HP", "{0} sana vurdu: -{1} can"],
        ["log.dodge"] = ["{0} changed when you looked at it. You miss.", "{0} sen bakınca değişti. Iskaladın."],
        ["log.split"] = ["{0} splits in two!", "{0} ikiye bölündü!"],
        ["log.boss.windup"] = ["{0} is about to hit hard. Step away!", "{0} sert vurmaya hazırlanıyor. Uzaklaş!"],
        ["log.boss.slam"] = ["{0} force-pushes you: -{1} HP", "{0} sana force push attı: -{1} can"],
        ["log.boss.miss"] = ["{0} slams the empty floor.", "{0} boş zemine vurdu."],
        ["log.boss.dead"] = ["Approved! The stairs are open.", "Onaylandı! Merdiven açıldı."],
        ["log.trap"] = ["You step on an edge case: -{0} HP", "Bir uç duruma bastın: -{0} can"],
        ["log.trap.seen"] = ["You spot an edge case (^) nearby.", "Yakında bir uç durum (^) fark ettin."],
        ["log.pickup"] = ["You found: {0}", "Buldun: {0}"],
        ["log.linter"] = ["You found a linter: +1 attack", "Linter buldun: +1 saldırı"],
        ["log.testsuite"] = ["You found a test suite: +1 defence", "Test paketi buldun: +1 savunma"],
        ["log.none"] = ["You don't have any: {0}", "Sende yok: {0}"],
        ["log.coffee"] = ["You drink the coffee: +{0} HP", "Kahveyi içtin: +{0} can"],
        ["log.coffee.full"] = ["You are healthy. Save the coffee for later.", "Canın dolu. Kahveyi sonraya sakla."],
        ["log.duck"] = ["You explain the floor to the duck. Now you understand it all.", "Katı ördeğe anlattın. Şimdi sen de anladın."],
        ["log.blame"] = ["git blame! Everyone here is guilty.", "git blame! Buradaki herkes suçlu."],
        ["log.blame.nobody"] = ["There is nobody here to blame.", "Burada suçlanacak kimse yok."],
        ["log.stash"] = ["You stash yourself. Back at the start of the floor.", "Kendini stash'ledin. Katın başına döndün."],
        ["log.stairs"] = ["Stairs. Press Enter to dig deeper into history.", "Merdiven. Geçmişin derinine inmek için Enter'a bas."],
        ["log.stairs.locked"] = ["Changes requested: defeat the boss first.", "Değişiklik istendi: önce boss'u yen."],
        ["log.stairs.none"] = ["There are no stairs here.", "Burada merdiven yok."],
        ["log.explored"] = ["Nothing left to explore here.", "Burada keşfedilecek bir şey kalmadı."],
        ["log.explore.enemy"] = ["Not while a monster is watching. Walk into it to attack.", "Canavar bakarken olmaz. Saldırmak için ona doğru yürü."],
        ["log.merge.ours"] = ["You keep ours. You feel healthier.", "Bizimkini tuttun. Daha sağlıklı hissediyorsun."],
        ["log.merge.theirs"] = ["You take theirs. You feel stronger.", "Onlarınkini aldın. Daha güçlü hissediyorsun."],
        ["log.level"] = ["Promoted! You are now level {0}.", "Terfi ettin! Artık seviye {0}."],

        // End
        ["cause.trap"] = ["an edge case", "bir uç durum"],
        ["end.dead"] = ["PROCESS KILLED", "SÜREÇ ÖLDÜRÜLDÜ"],
        ["end.won"] = ["HISTORY REWRITTEN", "TARİH YENİDEN YAZILDI"],
        ["end.wonText"] = ["The Initial Commit is defeated. The repo is finally clean.", "İlk Commit yenildi. Repo sonunda temiz."],
        ["end.cause"] = ["Cause of death: {0}", "Ölüm sebebi: {0}"],
        ["end.blame"] = ["git blame says:", "git blame diyor ki:"],
        ["end.floor"] = ["Floor reached: {0}/{1}", "Ulaşılan kat: {0}/{1}"],
        ["end.level"] = ["Level: {0}", "Seviye: {0}"],
        ["end.kills"] = ["Bugs resolved: {0}", "Çözülen bug: {0}"],
        ["end.lines"] = ["Lines refactored: {0:N0}", "Düzenlenen satır: {0:N0}"],
        ["end.turns"] = ["Turns: {0:N0}", "Tur: {0:N0}"],
        ["end.keys"] = ["[R] Try again      [T] Türkçe      [Q] Quit", "[R] Tekrar dene      [T] English      [Q] Çık"],

        // Command line
        ["cli.gitMissing"] = ["Could not find git. Install it, or try: commit-dungeon --demo", "git bulunamadı. Kurabilir ya da şunu deneyebilirsin: commit-dungeon --demo"],
        ["cli.notARepo"] = ["This is not a git repository: {0}\nGo to one, pass its path, or try: commit-dungeon --demo", "Burası bir git reposu değil: {0}\nBir repoya geç, yolunu yaz ya da şunu dene: commit-dungeon --demo"],
        ["cli.noCommits"] = ["This repository has no commits yet, so there is nothing to explore.", "Bu repoda henüz commit yok, yani keşfedilecek bir şey de yok."],
        ["cli.failed"] = ["git could not read the history: {0}", "git geçmişi okuyamadı: {0}"],
        ["cli.terminal"] = ["Commit Dungeon needs a real terminal window.", "Commit Dungeon gerçek bir terminal penceresi ister."],
        ["cli.unknown"] = ["Unknown option: {0}\nTry: commit-dungeon --help", "Bilinmeyen seçenek: {0}\nŞunu dene: commit-dungeon --help"],
        ["cli.reading"] = ["Reading history...", "Geçmiş okunuyor..."],
        ["cli.help"] =
        [
            """
            Commit Dungeon: a roguelike that turns a git history into a dungeon.

            Usage: commit-dungeon [path] [options]

              path             repository to play (default: current folder)
              --demo           play an invented history, no repository needed
              --watch          let the game play itself
              --lang en|tr     language (T switches it in the game)
              --ascii          plain ASCII walls, for old terminals
              --version        show the version
              --help           show this help

            The game only reads your repository. It never changes it.
            """,
            """
            Commit Dungeon: git geçmişini zindana çeviren bir roguelike.

            Kullanım: commit-dungeon [yol] [seçenekler]

              yol              oynanacak repo (varsayılan: bulunduğun klasör)
              --demo           uydurma bir geçmişle oyna, repo gerekmez
              --watch          oyun kendi kendini oynasın
              --lang en|tr     dil (oyun içinde T ile değişir)
              --ascii          eski terminaller için düz ASCII duvarlar
              --version        sürümü göster
              --help           bu yardımı göster

            Oyun reponu yalnızca okur, hiçbir şeyi değiştirmez.
            """,
        ],
    };

    public static string Get(Language language, string key, params object[] args)
    {
        var text = Entries[key][(int)language];
        if (args.Length == 0) return text;
        var resolved = args.Select(a => a is LocalizedName name ? Get(language, name.Key, name.Args) : a).ToArray();
        return string.Format(CultureInfo.InvariantCulture, text, resolved);
    }
}
