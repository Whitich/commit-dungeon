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
        ["title.best"] = ["Your best score here: {0:N0}", "Buradaki en iyi puanın: {0:N0}"],
        ["title.start"] = ["[Enter] Start      [?] How to play      [Q] Quit", "[Enter] Başla      [?] Nasıl oynanır      [Q] Çık"],
        ["title.language"] = ["[T] Türkçe oyna", "[T] Play in English"],

        // Help
        ["help.title"] = ["HOW TO PLAY", "NASIL OYNANIR"],
        ["help.move"] = ["Arrows / WASD / HJKL   move, and attack by walking into things", "Oklar / WASD / HJKL    yürü; saldırmak için canavara doğru yürü"],
        ["help.explore"] = ["X                      explore automatically until something happens", "X                      bir şey olana kadar otomatik keşfet"],
        ["help.skill"] = ["F                      use your skill", "F                      yeteneğini kullan"],
        ["help.wait"] = ["Space                  wait one turn (and look for traps)", "Boşluk                 bir tur bekle (ve tuzak ara)"],
        ["help.descend"] = ["Enter or >             go down the stairs", "Enter veya >           merdivenden in"],
        ["help.items"] = ["1-4                    use an item", "1-4                    eşya kullan"],
        ["help.language"] = ["T / Q                  switch language / quit", "T / Q                  dili değiştir / çık"],
        ["help.elites"] = ["Capital letters are elites: stronger, but they always drop something.", "Büyük harfler elittir: daha güçlüdür ama hep bir şey düşürür."],
        ["help.coffee"] = ["Coffee: heals you", "Kahve: can verir"],
        ["help.duck"] = ["Rubber duck: explains the whole floor and its traps", "Lastik ördek: bütün katı ve tuzakları gösterir"],
        ["help.blame"] = ["git blame: hurts every monster you can see", "git blame: gördüğün bütün canavarlara hasar verir"],
        ["help.stash"] = ["git stash: takes you back to the start of the floor", "git stash: seni katın başına ışınlar"],
        ["help.rooms1"] = ["fix commits hide traps, merge commits offer a choice,", "fix commit'leri tuzak saklar, merge commit'leri seçim sunar,"],
        ["help.rooms2"] = ["test commits may hold armour, and the biggest diff guards the stairs.", "test commit'lerinde zırh olabilir, en büyük diff merdiveni korur."],
        ["help.boss"] = ["When a boss gets ready for a big hit, step away!", "Boss büyük vuruşa hazırlanınca yanından uzaklaş!"],
        ["help.back"] = ["Press any key to go back", "Geri dönmek için bir tuşa bas"],

        // Heroes
        ["heroes.title"] = ["WHO IS ON CALL TODAY?", "BUGÜN NÖBETÇİ KİM?"],
        ["heroes.stats"] = ["HP {0}  ATK {1}  DEF {2}", "Can {0}  Sal {1}  Sav {2}"],
        ["heroes.keys"] = ["Press 1-4 to choose", "Seçmek için 1-4'e bas"],
        ["hero.backend"] = ["Backend Developer", "Backend Geliştirici"],
        ["hero.backend.text"] = ["Sturdy. Good for a first run.", "Dayanıklı. İlk oyun için ideal."],
        ["hero.backend.skill"] = ["Force push", "Force push"],
        ["hero.backend.skill.text"] = ["hits everyone around you and throws them into walls", "etrafındaki herkese vurur ve duvara fırlatır"],
        ["hero.frontend"] = ["Frontend Developer", "Frontend Geliştirici"],
        ["hero.frontend.text"] = ["Hits hard, breaks easily.", "Sert vurur, kolay kırılır."],
        ["hero.frontend.skill"] = ["!important", "!important"],
        ["hero.frontend.skill.text"] = ["your next hit does triple damage and never misses", "sıradaki vuruşun üç kat hasar verir ve ıskalamaz"],
        ["hero.sre"] = ["SRE", "SRE"],
        ["hero.sre.text"] = ["Sees every trap. Brings extra coffee and a stash.", "Bütün tuzakları görür. Fazladan kahve ve stash getirir."],
        ["hero.sre.skill"] = ["Rollback", "Rollback"],
        ["hero.sre.skill.text"] = ["gives back the health you lost in the last turns", "son turlarda kaybettiğin canı geri getirir"],
        ["hero.intern"] = ["Intern", "Stajyer"],
        ["hero.intern.text"] = ["Weak, but learns very fast.", "Zayıf ama çok hızlı öğrenir."],
        ["hero.intern.skill"] = ["Ask online", "Foruma sor"],
        ["hero.intern.skill.text"] = ["something random happens, and it usually helps", "rastgele bir şey olur, genelde işe yarar"],

        // Perks
        ["perk.title"] = ["PROMOTED! CHOOSE ONE", "TERFİ ETTİN! BİRİNİ SEÇ"],
        ["perk.strictmode"] = ["Strict mode", "Strict mode"],
        ["perk.strictmode.text"] = ["+1 attack", "+1 saldırı"],
        ["perk.typesafety"] = ["Type safety", "Tip güvenliği"],
        ["perk.typesafety.text"] = ["+1 defence", "+1 savunma"],
        ["perk.moreram"] = ["More RAM", "Daha çok RAM"],
        ["perk.moreram.text"] = ["+10 max HP, and heal 10", "+10 azami can ve 10 can"],
        ["perk.garbagecollector"] = ["Garbage collector", "Çöp toplayıcı"],
        ["perk.garbagecollector.text"] = ["heal 2 HP for every monster you defeat", "yendiğin her canavar 2 can verir"],
        ["perk.fuzzing"] = ["Fuzzing", "Fuzzing"],
        ["perk.fuzzing.text"] = ["15% chance to hit for double damage", "%15 ihtimalle iki kat hasar"],
        ["perk.defensivecopy"] = ["Defensive copy", "Savunmacı kopya"],
        ["perk.defensivecopy.text"] = ["12% chance that a hit misses you", "%12 ihtimalle vuruş seni ıskalar"],
        ["perk.ratelimiter"] = ["Rate limiter", "İstek sınırı"],
        ["perk.ratelimiter.text"] = ["whoever hits you takes 2 damage", "sana vuran 2 hasar alır"],
        ["perk.cicd"] = ["CI/CD", "CI/CD"],
        ["perk.cicd.text"] = ["your skill recharges 30% faster", "yeteneğin %30 daha hızlı dolar"],
        ["perk.caffeine"] = ["Caffeine tolerance", "Kafein direnci"],
        ["perk.caffeine.text"] = ["coffee heals 50% more", "kahve %50 daha çok can verir"],
        ["perk.retrylogic"] = ["Retry logic", "Tekrar deneme"],
        ["perk.retrylogic.text"] = ["survive death once, with half your HP", "bir kez ölümden yarı canla dön"],
        ["perk.codeowner"] = ["Code owner", "Kod sahibi"],
        ["perk.codeowner.text"] = ["hit bosses 33% harder", "boss'lara %33 daha sert vur"],
        ["perk.opensource"] = ["Open source", "Açık kaynak"],
        ["perk.opensource.text"] = ["heal 2 HP in every new room", "her yeni odada 2 can kazan"],

        // Status
        ["ui.floor"] = ["Floor {0}/{1}", "Kat {0}/{1}"],
        ["ui.hp"] = ["HP", "Can"],
        ["ui.stats"] = ["ATK {0}  DEF {1}  Lv {2} ({3}/{4})  Score {5:N0}", "Sal {0}  Sav {1}  Sv {2} ({3}/{4})  Puan {5:N0}"],
        ["ui.items"] = ["1 Coffee:{0}  2 Duck:{1}  3 Blame:{2}  4 Stash:{3}", "1 Kahve:{0}  2 Ördek:{1}  3 Blame:{2}  4 Stash:{3}"],
        ["ui.keys"] = ["? help", "? yardım"],
        ["ui.skill.ready"] = ["F {0}!", "F {0}!"],
        ["ui.skill.wait"] = ["F {0} {1}", "F {0} {1}"],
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
        ["monster.todo"] = ["TODO", "TODO"],
        ["affix.legacy"] = ["Legacy {0}", "Legacy {0}"],
        ["affix.async"] = ["Async {0}", "Async {0}"],
        ["affix.deprecated"] = ["Deprecated {0}", "Deprecated {0}"],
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
        ["log.critical"] = ["Critical! {0} -{1} ({2}/{3} left)", "Kritik! {0} -{1} (kalan {2}/{3})"],
        ["log.kill"] = ["Resolved: {0}", "Çözüldü: {0}"],
        ["log.hurt"] = ["{0} hits you: -{1} HP", "{0} sana vurdu: -{1} can"],
        ["log.dodge"] = ["{0} changed when you looked at it. You miss.", "{0} sen bakınca değişti. Iskaladın."],
        ["log.split"] = ["{0} splits in two!", "{0} ikiye bölündü!"],
        ["log.boss.windup"] = ["{0} is about to hit hard. Step away!", "{0} sert vurmaya hazırlanıyor. Uzaklaş!"],
        ["log.boss.slam"] = ["{0} force-pushes you: -{1} HP", "{0} sana force push attı: -{1} can"],
        ["log.boss.miss"] = ["{0} slams the empty floor.", "{0} boş zemine vurdu."],
        ["log.boss.help"] = ["{0} opens two TODOs!", "{0} iki TODO açtı!"],
        ["log.explode"] = ["{0} is removed, breaking everything around it!", "{0} kaldırıldı ve etrafındaki her şeyi bozdu!"],
        ["log.explode.hurt"] = ["The breaking change hits you too: -{0} HP", "Bozan değişiklik seni de vurdu: -{0} can"],
        ["log.player.dodge"] = ["{0} hits a copy of you.", "{0} senin bir kopyana vurdu."],
        ["log.retry"] = ["Fatal error... retrying. You are back!", "Ölümcül hata... yeniden deneniyor. Geri döndün!"],
        ["log.skill.wait"] = ["Your skill is ready in {0} turns.", "Yeteneğin {0} tur sonra hazır."],
        ["log.skill.nobody"] = ["Nobody is close enough to push.", "İtecek kadar yakında kimse yok."],
        ["log.skill.push"] = ["git push --force!", "git push --force!"],
        ["log.skill.important"] = ["Your next hit is !important.", "Sıradaki vuruşun !important."],
        ["log.skill.norollback"] = ["Nothing to roll back.", "Geri alınacak bir şey yok."],
        ["log.skill.rollback"] = ["Rolled back: +{0} HP", "Geri alındı: +{0} can"],
        ["log.skill.answer.damage"] = ["You paste the top answer. It hurts everybody but you.", "En üstteki cevabı yapıştırdın. Senden başka herkes yandı."],
        ["log.skill.answer.heal"] = ["\"Have you tried turning it off and on?\" +{0} HP", "\"Kapatıp açmayı denedin mi?\" +{0} can"],
        ["log.skill.answer.item"] = ["Somebody kind sends you a package.", "İyi kalpli biri sana bir paket yolladı."],
        ["log.skill.answer.important"] = ["A great answer from 2009. Your next hit does triple damage.", "2009'dan harika bir cevap. Sıradaki vuruşun üç kat."],
        ["log.skill.answer.duplicate"] = ["Closed as duplicate. A TODO appears.", "Yinelenen soru diye kapatıldı. Bir TODO belirdi."],
        ["log.perk"] = ["Learned: {0}", "Öğrendin: {0}"],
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
        ["end.score"] = ["Score: {0:N0}", "Puan: {0:N0}"],
        ["end.best"] = ["Best: {0:N0}", "En iyi: {0:N0}"],
        ["end.newbest"] = ["NEW BEST!", "YENİ REKOR!"],
        ["share.won"] = ["Rewrote history as {1}, score {0:N0}", "{1} olarak tarihi yeniden yazdım, puan {0:N0}"],
        ["share.dead"] = ["Score {0:N0} as {1}, killed by: {2}", "{1} olarak {0:N0} puan, öldüren: {2}"],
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

              path             repository to play (default: current folder,
                               or the dungeon of the day outside a repository)
              --demo           play an invented history, no repository needed
              --daily          play the dungeon of the day, the same for everyone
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

              yol              oynanacak repo (varsayılan: bulunduğun klasör,
                               repo değilse günün zindanı)
              --demo           uydurma bir geçmişle oyna, repo gerekmez
              --daily          günün zindanını oyna, herkes için aynı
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
