using HundredWonArcade.Core;
int fail = 0;
void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) fail++; }

using (var fs = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "sample.xml")))
{
    var res = MameXmlParser.Parse(fs);
    Check(res.Build == "0.289 (mame0289)", "build version read");
    Check(res.MachinesSeen == 9, $"machines seen = {res.MachinesSeen}");
    var names = res.Games.Select(g => g.Name).ToList();
    Check(names.SequenceEqual(new[] { "bloodbro", "bloodbroa", "galaga", "kinst" }), "only coin-op arcade games kept: " + string.Join(",", names));
    var bb = res.Games[0];
    Check(bb.Description == "Blood Bros. (set 1)" && bb.Year == "1990" && bb.Manufacturer == "TAD Corporation", "bloodbro fields");
    Check(bb.Players == 2 && bb.Controls == "stick" && bb.Status == "good" && bb.Rotate == 0 && !bb.NeedsChd, "bloodbro details");
    Check(res.Games[1].IsClone && res.Games[1].CloneOf == "bloodbro", "clone detected");
    Check(res.Games[2].IsVertical && res.Games[2].Controls == "joy", "galaga vertical + joy");
    Check(res.Games[3].NeedsChd && res.Games[3].Status == "imperfect", "kinst needs CHD");

    // ROM scan
    var tmp = Path.Combine(Path.GetTempPath(), "hwa_test_" + Guid.NewGuid().ToString("N"));
    var mameDir = Path.Combine(tmp, "mame");
    Directory.CreateDirectory(Path.Combine(mameDir, "roms"));
    Directory.CreateDirectory(Path.Combine(tmp, "extra", "galaga"));
    File.WriteAllText(Path.Combine(mameDir, "roms", "bloodbro.zip"), "");
    File.WriteAllText(Path.Combine(mameDir, "mame.ini"), "# test\nrompath                   \"roms;" + Path.Combine(tmp, "extra") + "\"\nhashpath hash\n");
    var dirs = RomScanner.GetRomDirs(mameDir);
    Check(dirs.Count == 2, "rompath has 2 dirs: " + string.Join(" | ", dirs));
    var found = RomScanner.Scan(dirs);
    int owned = RomScanner.MarkOwned(res.Games, found);
    Check(owned == 3 && res.Games[0].Owned && res.Games[1].Owned && res.Games[2].Owned && !res.Games[3].Owned, $"owned = {owned} (bloodbro, its clone, galaga folder)");
    Directory.Delete(tmp, true);

    // Search
    Check(GameQuery.Filter(res.Games, "blood", false, false).Count == 2, "search 'blood'");
    Check(GameQuery.Filter(res.Games, "blood", false, true).Count == 1, "parents only");
    Check(GameQuery.Filter(res.Games, "namco 1981", false, false).Count == 1, "maker + year search");
    Check(GameQuery.Filter(res.Games, "", true, false).Count == 3, "owned only");
    Check(GameQuery.ToRows(res.Games, 3).Count == 2, "card rows");

    // Cache round trip
    Storage.SaveCache("test-build", res.Games);
    var back = Storage.LoadCache("test-build");
    Check(back != null && back.Count == 4 && back[3].NeedsChd, "cache save/load");
}

// ---------- Stage 2 ----------
{
    var games = new List<GameInfo>
    {
        new() { Name = "sf2", Description = "Street Fighter II", Year = "1991", Manufacturer = "Capcom", Players = 2, Controls = "joy", Owned = true },
        new() { Name = "sf2ua", CloneOf = "sf2", Description = "Street Fighter II (US)", Year = "1991", Manufacturer = "Capcom", Players = 2, Controls = "joy" },
        new() { Name = "galaga", Description = "Galaga", Year = "1981", Manufacturer = "Namco", Players = 2, Rotate = 90, Controls = "joy", Owned = true },
        new() { Name = "aof", Description = "Art of Fighting", Year = "1992", Manufacturer = "SNK", Players = 2, Controls = "joy", Owned = true },
        new() { Name = "ffight", Description = "Final Fight", Year = "1989", Manufacturer = "Capcom", Players = 2, Controls = "joy", Owned = true },
        new() { Name = "lghost", Description = "Lost Ghost", Year = "198?", Manufacturer = "Sega (Taito license)", Players = 1, Controls = "lightgun" },
        new() { Name = "odd", Description = "Odd", Year = "", Manufacturer = "", Players = 4 },
    };
    for (int i = 0; i < 5; i++) games.Add(new() { Name = "cap" + i, Description = "Capcom game " + i, Year = "1993", Manufacturer = "Capcom / Mitchell", Players = 2, Controls = "joy" });

    // M+GUI ini, saved in old Korean CP949 without BOM
    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    var dir = Path.Combine(Path.GetTempPath(), "hwa2_" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    var iniPath = Path.Combine(dir, "1.Custom.ini");
    File.WriteAllText(iniPath, "[FOLDER_SETTINGS]\r\nRootFolderIcon custom\r\nSubFolderIcon custom\r\n\r\n[ROOT_FOLDER]\r\nsf2\r\ngalaga\r\n\r\n[격투 게임]\r\naof\r\nsf2\r\nsf2\r\n", System.Text.Encoding.GetEncoding(949));
    var imp = FolderIni.Read(iniPath);
    Check(imp.Count == 2 && imp[0].Folder == "1.Custom" && imp[0].Games.SequenceEqual(new[] { "sf2", "galaga" }), "M+GUI root folder read");
    Check(imp[1].Folder == "1.Custom / 격투 게임" && imp[1].Games.Count == 2, "CP949 Korean section name + duplicate removed: " + imp[1].Folder);
    var utf = Path.Combine(dir, "best.ini");
    File.WriteAllText(utf, "[ROOT_FOLDER]\nffight\n", new System.Text.UTF8Encoding(false));
    Check(FolderIni.Read(utf)[0].Games[0] == "ffight", "UTF-8 without BOM ini");

    var cat = Catver.Parse("[VerAdded]\nsf2=0.30\n[Category]\nsf2=Fighter / Versus\nsf2ua=Fighter / Versus\naof=Fighter / Versus * Mature *\nffight=Fighter / Scrolling\ngalaga=Shooter / Flying Vertical\n");
    Check(cat.Count == 5 && cat["aof"] == "Fighter / Versus", "catver parsed, VerAdded ignored, Mature tag removed");

    var ud = new UserData();
    foreach (var (f, g) in imp) foreach (var n in g) ud.AddToFolder(f, n);
    ud.ToggleFavorite("galaga");
    ud.RecordPlay("aof", new DateTime(2026, 12, 1));
    ud.RecordPlay("ffight", new DateTime(2026, 12, 10));
    ud.RecordPlay("ffight", new DateTime(2026, 12, 11));
    Check(ud.Plays["ffight"].Count == 2, "play count");

    var roots = FolderBuilder.Build(games, ud, cat, "ko", false);
    FolderNode N(string key) => roots.SelectMany(r => r.SelfAndDescendants()).First(n => n.Key == key);
    Check(N("fav").Count == 1 && N("fav").Label.Contains("즐겨찾기"), "favorites folder");
    Check(N("recent").Members![0].Name == "ffight" && N("recent").KeepOrder, "recent: newest first");
    Check(N("genre/Fighter").Count == 4 && N("genre/Fighter/Versus").Count == 3, "genre tree");
    Check(N("maker/Capcom").Count == 8, "maker grouping (licenses / partners merged): " + N("maker/Capcom").Count);
    Check(N("maker/~other").Count == 4, "small makers in Other: " + N("maker/~other").Count);
    Check(N("year/1990").Label == "1990년대" && N("year/1990/1991").Count == 2, "decade folders");
    Check(N("year/1980/198?").Count == 1 && N("year/?").Count == 1, "198? and unknown year");
    Check(N("players/4+").Count == 1 && N("players/2").Label == "2인 플레이", "players folders");
    Check(N("orient/v").Count == 1, "vertical folder");
    Check(N("ctl/lightgun").Label == "건 슈팅" && N("ctl/buttons").Count == 1, "control folders");
    var my = N("my");
    Check(N("my/1.Custom").Count == 3 && N("my/1.Custom / 격투 게임").Count == 2, "my folders nest and parent shows sub-folder games: " + N("my/1.Custom").Count);
    Check(N("my/1.Custom").IsRealUserFolder && N("my/1.Custom / 격투 게임").UserPath == "1.Custom / 격투 게임", "user paths");

    var owned = FolderBuilder.Build(games, ud, cat, "en", true);
    Check(owned.SelectMany(r => r.SelfAndDescendants()).First(n => n.Key == "genre/Fighter").Count == 3, "owned-only counts");
    Check(owned.First(n => n.Key == "year").Children[0].Label == "1980s", "English decade label");

    Check(ud.RenameFolder("1.Custom", "Best") && ud.Folders.ContainsKey("Best / 격투 게임") && !ud.Folders.ContainsKey("1.Custom"), "rename moves sub-folders");
    ud.RemoveFromFolder("Best", "sf2");
    Check(ud.Folders["Best"].SequenceEqual(new[] { "galaga" }), "remove from folder");
    ud.DeleteFolder("Best");
    Check(ud.Folders.Count == 0, "delete removes sub-folders too");
    Check(!ud.CreateFolder("  /  ") && ud.CreateFolder(" a /b ") && ud.Folders.ContainsKey("a / b"), "folder name cleaned");

    ud.Save();
    var back = UserData.Load();
    Check(back.Plays["ffight"].Count == 2 && back.Favorites.Contains("galaga") && back.Folders.ContainsKey("A / B"), "userdata save/load, case-insensitive names");
    Directory.Delete(dir, true);
}

// ---------- Stage 3 ----------
{
    var hist = DatFile.Parse("## comment\n$info=sf2,sf2ua,\n$bio\n\nStreet Fighter II (c) 1991 Capcom.\n\n- TRIVIA -\nFamous.\n$end\n$info=galaga,\n$bio\nGalaga text\n$end\n", "bio");
    Check(hist.Count == 3 && hist["sf2ua"].StartsWith("Street Fighter II") && hist["sf2"].Contains("TRIVIA") && !hist["sf2"].EndsWith("\n"), "history.dat parsed, shared entries");
    var xml = "<?xml version=\"1.0\"?><history><entry><systems><system name=\"ffight\"/><system name=\"ffightu\"/></systems><text>Final Fight text</text></entry></history>";
    var hx = DatFile.ParseHistoryXml(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(xml)));
    Check(hx["ffightu"] == "Final Fight text", "history.xml parsed");
    var cmd = DatFile.Parse("$info=sf2\n$cmd\n[ Ryu ]\nHadouken  _2_3_6+_P\nShoryuken _6_2_3+_P\n$end\n", "cmd");
    var pretty = DatFile.PrettyCommand(cmd["sf2"]);
    Check(pretty.Contains("↓↘→+Ⓟ") && pretty.Contains("→↓↘+Ⓟ"), "command.dat symbols: " + pretty.Split('\n')[1]);
    var story = DatFile.Parse("$info=sf2\n$story\nMAMESCORE records\n$end\n", "story");
    Check(story["sf2"] == "MAMESCORE records", "story.dat");

    // translated names: several layouts
    var t1 = NameTable.Parse("bloodbro\t블러드 브라더스 (세트 1)\tTAD 코퍼레이션\nsf2=스트리트 파이터 2\n$galaga\n갤러그\n");
    Check(t1.Titles["bloodbro"] == "블러드 브라더스 (세트 1)" && t1.Makers["bloodbro"] == "TAD 코퍼레이션", "tab layout with maker");
    Check(t1.Titles["sf2"] == "스트리트 파이터 2" && t1.Titles["galaga"] == "갤러그", "= and $ layouts");
    var t2 = NameTable.Parse("ffight\tFinal Fight (World)\t파이널 파이트 (세계판)\t캡콤\n");
    Check(t2.Titles["ffight"] == "파이널 파이트 (세계판)" && t2.Makers["ffight"] == "캡콤", "rom / english / korean / maker layout");
    var gs = new List<GameInfo>
    {
        new() { Name = "sf2", Description = "Street Fighter II: The World Warrior (World 910522)", Manufacturer = "Capcom" },
        new() { Name = "sf2ua", CloneOf = "sf2", Description = "Street Fighter II: The World Warrior (USA 910206)", Manufacturer = "Capcom" },
        new() { Name = "kof98", Description = "The King of Fighters '98", Manufacturer = "SNK" },
    };
    NameTable.Apply(gs, t1);
    Check(gs[0].DisplayName == "스트리트 파이터 2" && gs[1].DisplayName == "스트리트 파이터 2 (USA 910206)" && gs[2].DisplayName == "The King of Fighters '98", "display names with clone fallback: " + gs[1].DisplayName);
    Check(GameQuery.Filter(gs, "스트리트", false, false).Count == 2, "search finds translated titles");
    NameTable.Apply(gs, null);
    Check(gs[0].DisplayName == gs[0].Description && gs[0].DisplayMaker == "Capcom", "back to English");
    var round = NameTable.Parse(t1.ToText());
    Check(round.Count == 3 && round.Makers["bloodbro"] == "TAD 코퍼레이션", "name table save format round trip");

    // artwork in folder and zip, video
    var root = Path.Combine(Path.GetTempPath(), "hwa3_" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(Path.Combine(root, "snap"));
    Directory.CreateDirectory(Path.Combine(root, "videosnaps"));
    File.WriteAllBytes(Path.Combine(root, "snap", "sf2.png"), new byte[] { 1, 2, 3 });
    File.WriteAllBytes(Path.Combine(root, "videosnaps", "sf2.mp4"), new byte[] { 0 });
    using (var z = System.IO.Compression.ZipFile.Open(Path.Combine(root, "flyers.zip"), System.IO.Compression.ZipArchiveMode.Create))
    {
        using var e = z.CreateEntry("flyers/kof98.png").Open();
        e.Write(new byte[] { 9, 9 });
    }
    Snaps.MameDir = root;
    Check(Artwork.Image(gs[1], "snap")?.Length == 3, "clone uses parent snapshot");
    Check(Artwork.Image(gs[2], "flyers")?.Length == 2, "picture from zip (sub-folder inside zip)");
    Check(Artwork.Image(gs[2], "snap") == null, "missing picture is null");
    Check(Artwork.Video(gs[1])?.EndsWith("sf2.mp4") == true, "video found via parent");
}

// ---------- Korean history (real file when present) ----------
{
    var dir = Path.Combine(Path.GetTempPath(), "hwa4_" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(dir);
    File.WriteAllText(Path.Combine(dir, "history.dat"), "$info=sf2,galaga,\n$bio\nEnglish text\n$end\n");
    var real = "/home/claude/samples/history.kr.dat";
    if (File.Exists(real)) File.Copy(real, Path.Combine(dir, "history.kr.dat"));
    else File.WriteAllText(Path.Combine(dir, "history.kr.dat"), "$info=sf2,\n$bio\n한국어 역사\n$end\n", new System.Text.UTF8Encoding(true));
    Snaps.MameDir = dir;
    Artwork.ExtraRoot = "";
    var info = InfoTexts.Load(dir);
    var ko = info.LocalHistory["ko"];
    Console.WriteLine($"   korean history entries: {ko.Count}");
    var sf2 = new GameInfo { Name = "sf2", Description = "SF2" };
    var gal = new GameInfo { Name = "galaga", Description = "Galaga" };
    var koText = info.HistoryFor(sf2, "ko");
    Check(koText != null && koText.Any(c => c >= 0xAC00 && c <= 0xD7A3), "Korean history shown in Korean: " + koText?.Split('\n')[0]);
    Check(info.HistoryFor(sf2, "en") == "English text", "English language keeps English history");
    var galKo = info.HistoryFor(gal, "ko");
    Check(galKo != null, "game without Korean entry: " + (galKo?.Split('\n')[0] ?? "null"));
    Directory.Delete(dir, true);
}

// ---------- M+GUI .mmo + Korean move list (real files when present) ----------
{
    string S(string f) => Path.Combine("/home/claude/samples", f);
    if (File.Exists(S("8e73ae96-lst.mmo")))
    {
        var dir = Path.Combine(Path.GetTempPath(), "hwa5_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.Copy(S("8e73ae96-lst.mmo"), Path.Combine(dir, "lst.mmo"));
        File.Copy(S("0c865b23-manufact.mmo"), Path.Combine(dir, "manufact.mmo"));
        File.Copy(S("005df0b2-Category.mmo"), Path.Combine(dir, "Category.mmo"));
        var pairs = MmoFile.Read(File.ReadAllBytes(Path.Combine(dir, "lst.mmo")));
        Check(pairs.Count == 27962, "lst.mmo entries: " + pairs.Count);
        var games = new List<GameInfo>
        {
            new() { Name = "bloodbro", Description = "Blood Bros. (set 1)", Manufacturer = "TAD Corporation" },
            new() { Name = "sf2", Description = "Street Fighter II: The World Warrior (World 910522)", Manufacturer = "Capcom" },
            new() { Name = "kof98", Description = "The King of Fighters '98 - The Slugfest / King of Fighters '98 - Dream Match Never Ends", Manufacturer = "SNK" },
            new() { Name = "newset", CloneOf = "bloodbro", Description = "Blood Bros. (set 9, 2026 dump)", Manufacturer = "TAD Corporation" },
            new() { Name = "galaga", Description = "Galaga (Namco rev. B)", Manufacturer = "Namco" },
            new() { Name = "mystery", Description = "Totally New Game 2026", Manufacturer = "Capcom / Mitchell (Taito license)" },
        };
        var t = NameTable.ReadAny(Path.Combine(dir, "lst.mmo"), games);
        foreach (var g in games) Console.WriteLine($"   {g.Name,-9} {g.Description} -> {(t.Titles.TryGetValue(g.Name, out var x) ? x : "(none)")}");
        Check(t.Titles["bloodbro"] == "블러드 브라더스 (세트 1)", "exact title match");
        Check(t.Titles.ContainsKey("newset") && t.Titles["newset"].EndsWith("(set 9, 2026 dump)"), "new set: Korean main title + English set label");
        Check(!t.Titles.ContainsKey("mystery"), "unknown game stays English");
        var m = NameTable.ReadAny(Path.Combine(dir, "manufact.mmo"), games);
        var c = NameTable.ReadAny(Path.Combine(dir, "Category.mmo"), games);
        Check(m.MakerNames.Count > 250 && c.Categories.Count > 100, $"makers {m.MakerNames.Count}, categories {c.Categories.Count}");
        t.Merge(m); t.Merge(c);
        Console.WriteLine("   maker: " + t.TranslateMaker("Capcom") + " | " + t.TranslateMaker("Capcom / Mitchell (Taito license)") + " | " + t.TranslateMaker("TAD Corporation"));
        Console.WriteLine("   genre: " + t.TranslateCategory("Fighter / Versus", false) + " | sub: " + t.TranslateCategory("Shooter / Flying Vertical", true) + " | main: " + t.TranslateCategory("Shooter", false));
        NameTable.Apply(games, t);
        Check(games[0].DisplayMaker != "TAD Corporation", "maker shown translated: " + games[0].DisplayMaker);
        var back = NameTable.Parse(t.ToText());
        Check(back.MakerNames.Count == t.MakerNames.Count && back.Categories.Count == t.Categories.Count && back.Titles.Count == t.Titles.Count, "saved list keeps titles, makers, categories");
        Directory.Delete(dir, true);
    }
    if (File.Exists(S("3778a6ca-command.krv1.2.dat")))
    {
        var dir = Path.Combine(Path.GetTempPath(), "hwa6_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        File.Copy(S("3778a6ca-command.krv1.2.dat"), Path.Combine(dir, "command.kr(v1.2).dat"));
        File.WriteAllText(Path.Combine(dir, "command.dat"), "$info=hsf2\n$cmd\nEnglish\n$end\n");
        Snaps.MameDir = dir;
        var info = InfoTexts.Load(dir);
        var g = new GameInfo { Name = "hsf2", Description = "Hyper SF2" };
        var ko = info.CommandsFor(g, "ko");
        Console.WriteLine($"   korean move lists: {info.LocalCommands["ko"].Count} games; hsf2 has {ko!.Split("\n").Length} lines");
        Check(ko.Contains("[기본 조작 방법]") && ko.Contains("[필살기 커맨드 표기에 대해]"), "all $cmd blocks of a game are kept");
        Check(info.CommandsFor(g, "en") == "English", "English keeps English move list");
        var pretty = DatFile.PrettyCommand(ko);
        Console.WriteLine("   " + string.Join(" / ", pretty.Split('\n').Where(l => l.StartsWith("①") || l.Contains("입력으로")).Take(2)));
        Directory.Delete(dir, true);
    }
}

// ---------- Stage 4 ----------
{
    var good = RomAudit.Parse("romset gradius [nemesis] is good\n1 romsets found, 1 were OK.\n", "gradius");
    Check(good.Status == "good" && good.Problems.Count == 0, "verifyroms: good");
    var bad = RomAudit.Parse("kof98    : sp-s2.sp1 (131072 bytes) - NOT FOUND (BIOS)\nkof98    : 242-p1.p1 (2097152 bytes) - INCORRECT CHECKSUM:\nEXPECTED: CRC(1234)\nromset kof98 [neogeo] is bad\n0 romsets found, 0 were OK.\n", "kof98");
    Check(bad.Status == "bad" && bad.Problems.Count == 2, "verifyroms: bad with 2 problems: " + string.Join(" | ", bad.Problems));
    Check(RomAudit.Summary(bad).StartsWith("sp-s2.sp1 - NOT FOUND (BIOS)"), "audit summary readable: " + RomAudit.Summary(bad).Split('\n')[0]);
    var missing = RomAudit.Parse("romset foo not found!\n", "foo");
    Check(missing.Status == "missing", "verifyroms: not found");
    var best = RomAudit.Parse("romset 1942 is best available\n", "1942");
    Check(best.Status == "good", "verifyroms: best available counts as good");

    Check(Recordings.GuessGame("sf2ce_20261219_183000.inp", null) == "sf2ce", "recording name -> game");
    Check(Recordings.GuessGame("mk2_x_20261219_183000.inp", null) == "mk2_x", "game names with _ keep their _");
    Check(Recordings.GuessGame("my_run.inp", new HashSet<string> { "my" }) == "my", "unknown file name falls back to known games");
    Check(Recordings.NewFileName("sf2", new DateTime(2026, 12, 19, 18, 30, 5)) == "sf2_20261219_183005.inp", "new recording file name");
    Check(Recordings.PlaybackArgs("sf2", "a.inp", "a.avi").Contains("-exit_after_playback") , "playback args exit at end");

    var latest = UpdateCheck.ParseLatest("{\"tag_name\":\"v0.5.0\",\"html_url\":\"https://github.com/x/y/releases/tag/v0.5.0\"}");
    Check(latest?.Tag == "v0.5.0", "release json parsed");
    Check(UpdateCheck.IsNewer("v0.5.0", new Version(0, 4, 0, 0)) && !UpdateCheck.IsNewer("v0.4.0", new Version(0, 4, 0, 0)) && !UpdateCheck.IsNewer("v0.3.9", new Version(0, 4, 0)), "version compare");
    Check(UpdateCheck.ParseLatest("{\"message\":\"Not Found\"}") == null, "no release -> no banner");

    var st = new AuditStore();
    st.Results["kof98"] = bad;
    var gl = new List<GameInfo> { new() { Name = "kof98" }, new() { Name = "sf2" } };
    st.ApplyTo(gl);
    Check(gl[0].Audit == "bad" && gl[1].Audit == "", "audit applied to games");
}
Check(!Strings.MissingTranslations().Any(), "all 8 languages filled: " + string.Join(",", Strings.MissingTranslations()));
Check(Strings.Format("ru", "ready", 40000, 2491, "0.289") .Contains("2,491"), "number format: " + Strings.Format("ru", "ready", 40000, 2491, "0.289"));
if (args.Length > 0) { var sw = System.Diagnostics.Stopwatch.StartNew(); using var bs = File.OpenRead(args[0]); var big = MameXmlParser.Parse(bs); Console.WriteLine($"big: {big.MachinesSeen} machines, kept {big.Games.Count}, {sw.ElapsedMilliseconds} ms"); sw.Restart(); Storage.SaveCache("perf", big.Games); var l = Storage.LoadCache("perf"); Console.WriteLine($"cache round trip {sw.ElapsedMilliseconds} ms, {l!.Count}"); sw.Restart(); var q = GameQuery.Filter(big.Games, "game 12", false, false); Console.WriteLine($"search {sw.ElapsedMilliseconds} ms -> {q.Count}"); }
Console.WriteLine(fail == 0 ? "ALL PASS" : $"{fail} FAILED");
return fail;
