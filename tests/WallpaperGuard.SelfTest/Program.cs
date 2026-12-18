using System.Diagnostics;
using WallpaperGuard.Core;

namespace WallpaperGuard.SelfTest;

internal static class Program
{
    private static int _failures;
    private static int _checks;

    private static int Main(string[] args)
    {
        var phase = "all";
        string? realSteam = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--phase" && i + 1 < args.Length)
                phase = args[++i].ToLowerInvariant();
            else if (args[i] == "--real" && i + 1 < args.Length)
                realSteam = args[++i];
        }

        if (realSteam != null)
        {
            Console.WriteLine($"WallpaperGuard 真实只读扫描：{realSteam}");
            RunReal(realSteam);
            return _failures == 0 ? 0 : 1;
        }

        Console.WriteLine($"WallpaperGuard SelfTest phase={phase}");

        if (phase is "all" or "p0")
            RunP0();
        if (phase is "all" or "p1")
            RunP1();
        if (phase is "all" or "p2")
            RunP2();
        if (phase is "all" or "p3")
            RunP3();
        if (phase is "all" or "p4")
            RunP4();
        if (phase is "all" or "p5")
            RunP5();
        if (phase is "all" or "p8")
            RunP8();
        if (phase is "all" or "p9")
            RunP9();
        if (phase is "all" or "p10")
            RunP10();
        if (phase is "all" or "p11")
            RunP11();
        if (phase is "all" or "p12")
            RunP12();
        if (phase is "all" or "p13")
            RunP13();
        if (phase is "all" or "p14")
            RunP14();
        if (phase is "all" or "p15")
            RunP15();

        if (phase is "all" or "p16")
            RunP16();

        if (phase is "all" or "p17")
            RunP17();

        if (phase is "all" or "p18")
            RunP18();

        Console.WriteLine($"检查 {_checks} 项，失败 {_failures} 项。");
        return _failures == 0 ? 0 : 1;
    }

    private static void RunReal(string steamPath)
    {
        var appId = 431960u;
        var logger = new Logger(Path.Combine(Directory.GetCurrentDirectory(), ".test-temp", "real-scan-logs"));
        var libraries = SteamWorkshop.FindLibraries(steamPath);
        Console.WriteLine($"库数量：{libraries.Count}");
        var contentIds = new HashSet<uint>();
        var acfIds = new HashSet<uint>();

        foreach (var library in libraries)
        {
            var contentDir = SteamWorkshop.FindContentDir(library, appId);
            var contentCount = 0;
            if (contentDir != null && Directory.Exists(contentDir))
            {
                try
                {
                    contentCount = Directory.EnumerateDirectories(contentDir)
                        .Count(path => uint.TryParse(Path.GetFileName(path), out _));
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"内容扫描失败：{contentDir}：{ex.Message}");
                }
            }

            var acfPath = SteamWorkshop.FindAcfPath(library, appId);
            var installed = acfPath != null && File.Exists(acfPath)
                ? SteamWorkshop.ReadInstalledItems(acfPath)
                : new Dictionary<uint, string?>();
            foreach (var id in installed.Keys)
                acfIds.Add(id);

            Console.WriteLine($"库：{library}");
            Console.WriteLine($"  内容：{contentCount} 项");
            Console.WriteLine($"  ACF：{installed.Count} 项（{acfPath ?? "缺失"}）");
        }

        foreach (var item in SteamWorkshop.ScanItems(appId, steamPath, logger))
            contentIds.Add(item.Id);

        Console.WriteLine($"内容总计：{contentIds.Count}");
        Console.WriteLine($"ACF 合计：{acfIds.Count}");

        var logPath = Path.Combine(PathUtil.Normalize(steamPath), "logs", "workshop_log.txt");
        var reader = new WorkshopLogReader(appId);
        var changed = 0;
        var removalUnknown = 0;
        var removalUnsubscribed = 0;
        var unsubscribed = 0;
        var detailsFailed = 0;
        if (File.Exists(logPath))
        {
            var read = reader.ReadFrom(logPath, 0);
            foreach (var evt in read.Events)
            {
                switch (evt.Kind)
                {
                    case LogEventKind.ChangedCached: changed++; break;
                    case LogEventKind.RemovalUnknown: removalUnknown++; break;
                    case LogEventKind.RemovalUnsubscribed: removalUnsubscribed++; break;
                    case LogEventKind.Unsubscribed: unsubscribed++; break;
                    case LogEventKind.DetailsFailed: detailsFailed++; break;
                }
            }

            Console.WriteLine($"日志：{logPath}（{read.FileLength} 字节，{read.Events.Count} 个事件）");
        }
        else
        {
            Console.WriteLine($"日志：缺失（{logPath}）");
        }

        Console.WriteLine($"事件计数：changed={changed}，removing-unknown={removalUnknown}，removing-unsubscribed={removalUnsubscribed}，unsubscribed={unsubscribed}，details-failed={detailsFailed}");

        var ids = new HashSet<uint>(contentIds);
        ids.UnionWith(acfIds);
        var reasonNone = 0;
        var reasonUnknown = 0;
        var reasonUnsubscribed = 0;
        foreach (var id in ids)
        {
            switch (reader.LastRemoval(id))
            {
                case LogEventKind.RemovalUnknown: reasonUnknown++; break;
                case LogEventKind.RemovalUnsubscribed: reasonUnsubscribed++; break;
                default: reasonNone++; break;
            }
        }

        Console.WriteLine($"当前条目历史原因：无记录={reasonNone}，下架未知={reasonUnknown}，取消订阅={reasonUnsubscribed}");
        Console.WriteLine($"只读检查：未创建影子或备份目录（本次仅枚举与读取）。");
        Check(contentIds.Count > 0, "真实内容扫描非空");
        Check(acfIds.Count > 0, "真实 ACF 扫描非空");
    }

    private static void RunP0()
    {
        Section("P0 配置与日志");

        var root = NewTemp();
        try
        {
            var log = new Logger(Path.Combine(root, "logs"));
            log.Info("自检日志");
            var logFile = log.CurrentLogPath;
            Check(File.Exists(logFile), "日志文件已创建");
            Check(File.ReadAllText(logFile).Contains("自检日志"), "日志内容写入");

            var expectedDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WallpaperGuard");
            Equal(expectedDataDir, AppConfig.DataDir, "默认数据目录位于 %APPDATA%");
            Equal(Path.Combine(expectedDataDir, "config.json"), AppConfig.ConfigPath, "默认配置路径");

            // 便携模式（v1.1.15）：数据目录可切换，配置路径跟着一起走；复位后必须回到 %APPDATA%。
            var portable = Path.Combine(root, "portable");
            AppConfig.UseDataDir(portable);
            Check(AppConfig.UsesCustomDataDir, "指定数据目录后标记为自定义");
            Equal(PathUtil.Normalize(portable), AppConfig.DataDir, "自定义数据目录生效");
            Equal(Path.Combine(PathUtil.Normalize(portable), "config.json"), AppConfig.ConfigPath, "配置路径跟随数据目录");
            AppConfig.UseDataDir("   ");
            Check(!AppConfig.UsesCustomDataDir, "空白数据目录视为未指定");
            Equal(expectedDataDir, AppConfig.DataDir, "复位后回到 %APPDATA%");

            var configPath = Path.Combine(root, "config", "config.json");
            var config = AppConfig.LoadOrCreateAt(configPath, log);
            Check(File.Exists(configPath), "默认配置已创建");
            Equal(431960u, config.AppId, "默认 AppId");

            config.SteamPath = Path.Combine(root, "steam");
            config.ShadowRoot = Path.Combine(root, "shadow");
            config.BackupRoot = Path.Combine(root, "backup");
            config.SaveAt(configPath);

            var loaded = AppConfig.LoadOrCreateAt(configPath, log);
            Equal(config.SteamPath, loaded.SteamPath, "配置往返 SteamPath");
            Equal(config.ShadowRoot, loaded.ShadowRoot, "配置往返 ShadowRoot");
            Equal(config.BackupRoot, loaded.BackupRoot, "配置往返 BackupRoot");

            // 路径设置模式用副本改动，绝不能影响正在跑的那份配置。
            var copy = config.Clone();
            copy.ShadowRoot = Path.Combine(root, "shadow2");
            copy.IgnoreItemIds.Add(42);
            Equal(config.ShadowRoot, loaded.ShadowRoot, "副本改动不影响原配置");
            Equal(0, config.IgnoreItemIds.Count, "副本的列表是独立的");
            Equal(1, copy.IgnoreItemIds.Count, "副本列表改动生效");
            Equal(copy.ShadowRoot, PathUtil.Normalize(copy.ShadowRoot), "副本已归一化");

            // 阶段二 #1：单条路径为空/非法只退回该类默认值，不能把整份配置判为“损坏”改名重写
            //（那样 IgnoreItemIds 等用户设置会一起丢）。
            var partialPath = Path.Combine(root, "config", "partial.json");
            var partial = new AppConfig
            {
                AppId = 999,
                SteamPath = root,
                ShadowRoot = "   ",
                BackupRoot = Path.Combine(root, "backup-keep")
            };
            partial.IgnoreItemIds.Add(4242);
            partial.SaveAt(partialPath);
            var repaired = AppConfig.LoadOrCreateAt(partialPath, log);
            Equal(999u, repaired.AppId, "单条路径非法时保留其余设置");
            Equal(new AppConfig().ShadowRoot, repaired.ShadowRoot, "空路径退回默认影子目录");
            Equal(Path.Combine(root, "backup-keep"), repaired.BackupRoot, "合法路径保持原样");
            Equal(1, repaired.IgnoreItemIds.Count, "忽略清单不丢");
            using (var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(partialPath)))
            {
                var written = doc.RootElement.GetProperty("ShadowRoot").GetString();
                Equal(PathUtil.Normalize(new AppConfig().ShadowRoot), written, "修复结果已回写配置文件");
            }
            Check(!Directory.GetFiles(Path.GetDirectoryName(partialPath)!, "config.invalid-*.json").Any(),
                "路径问题不会被当成配置损坏而备份改名");

            File.WriteAllText(configPath, "{ 这不是 JSON");
            var recovered = AppConfig.LoadOrCreateAt(configPath, log);
            Equal(431960u, recovered.AppId, "损坏配置回退默认值");
            var badFiles = Directory.GetFiles(Path.GetDirectoryName(configPath)!, "config.invalid-*.json");
            Equal(1, badFiles.Length, "损坏配置已保留");

            // 直接构造 + Normalize 的旧路径仍要拦下空路径（调用方显式要求“必须合法”时用这个）。
            var blank = new AppConfig { ShadowRoot = "  " };
            var threw = false;
            try
            {
                blank.Normalize();
            }
            catch (ArgumentException ex)
            {
                threw = true;
                Check(ex.Message.Contains(nameof(AppConfig.ShadowRoot)), "Normalize 报出是哪一项非法");
            }

            Check(threw, "Normalize 对空路径仍然抛异常");
        }
        finally
        {
            AppConfig.UseDataDir(null);
            Cleanup(root);
        }
    }

    private static void RunP1()
    {
        Section("P1 路径、KeyValues 与 Steam 扫描");

        Equal(@"D:\a", PathUtil.Normalize(@"D:\a\"), "Normalize 去除尾部斜杠");
        Equal(@"\\?\C:\x", PathUtil.Long(@"C:\x"), "Long 本地路径前缀");
        Equal(@"\\?\UNC\server\share\x", PathUtil.Long(@"\\server\share\x"), "Long UNC 前缀");
        Check(PathUtil.SameVolume(@"D:\a", @"D:\b"), "同一磁盘卷");
        Check(!PathUtil.SameVolume(@"C:\a", @"D:\b"), "不同磁盘卷");

        // 阶段二 #4 的读取上限：缺失文件必须返回空串（FileInfo.Length 会抛），
        // 否则 state.json / index.json 被删掉时会以 FileNotFoundException 冒进“文件损坏”分支。
        Equal(string.Empty, PathUtil.ReadAllTextLimited(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".missing")),
            "缺失文件返回空串而不是抛异常");

        var kv = KeyValues.Parse("// 注释\n\"root\" { \"AppId\" \"431960\" \"Items\" { \"111\" { \"timeupdated\" \"123\" } } }");
        Equal("431960", kv.Child("root")?.Child("APPID")?.Value, "KeyValues 大小写不敏感");
        Equal("123", kv.Child("root")?.Child("Items")?.Child("111")?.Child("timeupdated")?.Value, "KeyValues 嵌套");
        Equal(null, kv.Child("root")?.Child("missing"), "KeyValues 缺失键");

        var acfPath = SteamWorkshop.FindAcfPath(@"D:\steam", 431960);
        Check(acfPath != null, "真实 ACF 存在");
        if (acfPath != null)
        {
            var items = SteamWorkshop.ReadInstalledItems(acfPath);
            // 期望值不写死：真实库会随用户订阅增长（v1.1.19 时 1085，2026-12-05 已 1090）。
            // 这里只守下限——解析真出问题会成片掉到几十条，而不是差几条。
            Check(items.Count >= 1000, $"真实 ACF 项目数（实际 {items.Count}，下限 1000）");
            Check(items.ContainsKey(1116186855), "真实 ACF 包含已知项目");
        }

        var libraries = SteamWorkshop.FindLibraries(@"D:\steam");
        Check(libraries.Any(x => string.Equals(x, @"D:\steam", StringComparison.OrdinalIgnoreCase)), "发现主 Steam 库");

        var root = NewTemp();
        try
        {
            var log = new Logger(Path.Combine(root, "logs"));
            var scanned = SteamWorkshop.ScanItems(431960, @"D:\steam", log);
            Check(scanned.Count >= 1000, $"真实内容目录项目数（实际 {scanned.Count}，下限 1000）");
            Check(scanned.All(x => Directory.Exists(x.ContentPath)), "扫描路径均存在");

            var itemDir = Path.Combine(root, "999");
            Directory.CreateDirectory(itemDir);
            File.WriteAllText(Path.Combine(itemDir, "project.json"), "{\"title\":\"测试标题\"}");
            Equal("测试标题", SteamWorkshop.ReadTitle(itemDir), "读取 project.json 标题");
            File.WriteAllText(Path.Combine(itemDir, "project.json"), "{ 无效");
            Equal(null, SteamWorkshop.ReadTitle(itemDir), "无效 project.json 回退 null");
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP2()
    {
        Section("P2 硬链接影子与备份");

        var root = NewTemp();
        try
        {
            var log = new Logger(Path.Combine(root, "logs"));
            var sourceRoot = Path.Combine(root, "content");
            var shadowRoot = Path.Combine(root, "shadow");
            var backupRoot = Path.Combine(root, "backup");
            var config = new AppConfig
            {
                SteamPath = Path.Combine(root, "fake-steam"),
                ShadowRoot = shadowRoot,
                BackupRoot = backupRoot
            };
            Directory.CreateDirectory(config.SteamPath);

            var store = new ShadowStore(config, log);
            var source = Path.Combine(sourceRoot, "123");
            CreateShadowSource(source);
            var build = store.Build(123, source, "111", CancellationToken.None);
            Check(build.Success, "建立影子成功：" + build.Error);
            Equal(3, build.FileCount, "影子文件数");
            Equal(8L, build.TotalBytes, "影子字节数");
            Check(store.HasShadow(123), "影子目录存在");
            Equal(3, store.GetEntry(123)?.FileCount, "索引文件数");

            Directory.Delete(source, true);
            Equal("hello", File.ReadAllText(Path.Combine(shadowRoot, "123", "中文 目录", "壁纸.txt")), "删除源后影子可读");
            Equal(3, File.ReadAllBytes(Path.Combine(shadowRoot, "123", "sub", "data.bin")).Length, "删除源后二进制影子可读");
            Equal(0L, new FileInfo(Path.Combine(shadowRoot, "123", "empty.txt")).Length, "零字节文件保留");

            var refreshed = Path.Combine(sourceRoot, "123");
            Directory.CreateDirectory(refreshed);
            File.WriteAllText(Path.Combine(refreshed, "new.txt"), "v2");
            var rebuild = store.Build(123, refreshed, "222", CancellationToken.None);
            Check(rebuild.Success, "刷新影子成功");
            Equal("v2", File.ReadAllText(Path.Combine(shadowRoot, "123", "new.txt")), "刷新后内容为新版本");
            Check(!File.Exists(Path.Combine(shadowRoot, "123", "中文 目录", "壁纸.txt")), "刷新替换旧影子");
            Equal("222", store.GetEntry(123)?.TimeUpdated, "刷新索引时间");

            Check(store.Remove(123), "清理影子");
            Check(!store.HasShadow(123), "影子目录已删除");
            Equal(null, store.GetEntry(123), "索引条目已删除");

            var sourceMove = Path.Combine(sourceRoot, "321");
            CreateShadowSource(sourceMove);
            Check(store.Build(321, sourceMove, "1", CancellationToken.None).Success, "移动测试影子建立");
            var moved = store.Backup(321, backupRoot, out var movedDest, out var movedError);
            Equal(BackupOutcome.Moved, moved, $"同卷备份移动（{movedError}）");
            Check(Directory.Exists(movedDest), "移动目标存在");
            Check(!store.HasShadow(321), "移动后影子清理");
            Equal(3, Directory.GetFiles(movedDest, "*", SearchOption.AllDirectories).Length, "移动目标文件数");

            // 中危 5：判断“备份已存在”只需要确认有文件，不该逐文件 stat 整棵目录。
            Check(ShadowStore.HasAnyFile(movedDest), "HasAnyFile：有文件的目录为真");
            var emptyDir = Path.Combine(backupRoot, "empty-probe");
            Directory.CreateDirectory(emptyDir);
            Check(!ShadowStore.HasAnyFile(emptyDir), "HasAnyFile：空目录为假（空备份目录仍算可恢复）");
            Check(!ShadowStore.HasAnyFile(Path.Combine(backupRoot, "no-such-dir")), "HasAnyFile：目录不存在为假");
            Directory.Delete(emptyDir, true);

            var sourceCopy = Path.Combine(sourceRoot, "654");
            CreateShadowSource(sourceCopy);
            Check(store.Build(654, sourceCopy, "1", CancellationToken.None).Success, "复制测试影子建立");
            var copied = store.Backup(654, backupRoot, out var copiedDest, out var copiedError, forceCopy: true);
            Equal(BackupOutcome.Copied, copied, $"强制复制备份（{copiedError}）");
            Check(Directory.Exists(copiedDest), "复制目标存在");
            Check(!store.HasShadow(654), "复制后影子清理");
            Equal("hello", File.ReadAllText(Path.Combine(copiedDest, "中文 目录", "壁纸.txt")), "复制内容一致");

            var sourceExists = Path.Combine(sourceRoot, "777");
            CreateShadowSource(sourceExists);
            Check(store.Build(777, sourceExists, "1", CancellationToken.None).Success, "已存在测试影子建立");
            Directory.CreateDirectory(Path.Combine(backupRoot, "777"));
            File.WriteAllText(Path.Combine(backupRoot, "777", "existing.txt"), "keep");
            var exists = store.Backup(777, backupRoot, out _, out _);
            Equal(BackupOutcome.DestinationExists, exists, "目标已存在不覆盖");
            Check(store.HasShadow(777), "目标存在时保留影子");
            Check(!store.IsDestinationComplete(777, Path.Combine(backupRoot, "777")), "不完整目标被识别");
            store.Remove(777);

            var sourceFail = Path.Combine(sourceRoot, "888");
            CreateShadowSource(sourceFail);
            Check(store.Build(888, sourceFail, "1", CancellationToken.None).Success, "失败清理测试影子建立");
            var badRoot = Path.Combine(root, "backup-bad");
            Directory.CreateDirectory(badRoot);
            File.WriteAllText(Path.Combine(badRoot, "888"), "blocking file");
            var failed = store.Backup(888, badRoot, out _, out _, forceCopy: true);
            Equal(BackupOutcome.Failed, failed, "复制到文件目标失败");
            Check(store.HasShadow(888), "失败后保留影子");
            Equal(0, Directory.GetDirectories(badRoot, ".888.copying-*").Length, "失败后临时目录已清理");
            store.Remove(888);

            var corruptRoot = Path.Combine(root, "shadow-corrupt");
            var corruptConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "fake-steam"),
                ShadowRoot = corruptRoot,
                BackupRoot = backupRoot
            };
            Directory.CreateDirectory(corruptRoot);
            File.WriteAllText(Path.Combine(corruptRoot, "index.json"), "not json");
            var recovered = new ShadowStore(corruptConfig, log);
            Check(Directory.GetFiles(corruptRoot, "index.json.bad-*").Length == 1, "损坏索引已保留");
            Equal(0, recovered.ShadowIds().Count, "损坏索引重建为空");

            // 索引损坏时优先从 index.json.bak 回退，别把 1085 张全判成“没有影子”。
            var bakRoot = Path.Combine(root, "shadow-bak");
            var bakConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "fake-steam"),
                ShadowRoot = bakRoot,
                BackupRoot = backupRoot
            };
            var bakStore = new ShadowStore(bakConfig, log);
            var bakSourceA = Path.Combine(root, "bak-src", "11");
            CreateShadowSource(bakSourceA);
            Check(bakStore.Build(11, bakSourceA, "1", CancellationToken.None).Success, "备份回退测试影子建立");
            var bakSourceB = Path.Combine(root, "bak-src", "22");
            CreateShadowSource(bakSourceB);
            Check(bakStore.Build(22, bakSourceB, "2", CancellationToken.None).Success, "备份回退测试第二张影子建立");
            Check(File.Exists(Path.Combine(bakRoot, "index.json.bak")), "落盘后留下 index.json.bak");
            File.WriteAllText(Path.Combine(bakRoot, "index.json"), "not json");
            var fromBak = new ShadowStore(bakConfig, log);
            Equal(1, fromBak.IndexedCount, "损坏后从 .bak 回退（上一份只含一条）");
            Check(fromBak.GetEntry(11) != null, "回退的条目是上一份成功落盘的");
            Check(fromBak.GetEntry(22) == null, "回退不会凭空补上最后一条未落盘的");

            RunP4IndexBatch(root, backupRoot, log);
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP4IndexBatch(string root, string backupRoot, Logger log)
    {
        // 一次对账要增删成百上千条，批量作用域内只置脏标记，结束写一次（PERF 阶段一第三步）。
        var batchRoot = Path.Combine(root, "shadow-batch");
        var batchConfig = new AppConfig
        {
            SteamPath = Path.Combine(root, "fake-steam"),
            ShadowRoot = batchRoot,
            BackupRoot = backupRoot
        };
        var store = new ShadowStore(batchConfig, log);
        var indexPath = Path.Combine(batchRoot, "index.json");
        var srcA = Path.Combine(root, "batch-src", "31");
        CreateShadowSource(srcA);
        var srcB = Path.Combine(root, "batch-src", "32");
        CreateShadowSource(srcB);

        using (store.BeginIndexBatch())
        {
            Check(store.Build(31, srcA, "1", CancellationToken.None).Success, "批量作用域内建立第一张");
            Check(store.Build(32, srcB, "2", CancellationToken.None).Success, "批量作用域内建立第二张");
            Check(!File.Exists(indexPath), "批量作用域内不落盘");
            Equal(2, store.IndexedCount, "批量作用域内索引已更新");
        }

        Check(File.Exists(indexPath), "批量作用域结束落盘一次");
        Equal(2, new ShadowStore(batchConfig, log).ShadowIds().Count, "落盘内容包含作用域内全部条目");

        // 作用域外仍立即落盘（事件路径依赖这条）。
        var srcC = Path.Combine(root, "batch-src", "33");
        CreateShadowSource(srcC);
        Check(store.Build(33, srcC, "3", CancellationToken.None).Success, "作用域外建立第三张");
        Equal(3, new ShadowStore(batchConfig, log).ShadowIds().Count, "作用域外立即落盘");

        // 作用域内没有增删时不该白写一次。
        using (store.BeginIndexBatch())
        {
        }
        Equal(3, new ShadowStore(batchConfig, log).ShadowIds().Count, "空批量作用域不破坏索引");
    }

    private static void CreateShadowSource(string path)
    {
        Directory.CreateDirectory(Path.Combine(path, "中文 目录"));
        Directory.CreateDirectory(Path.Combine(path, "sub"));
        File.WriteAllText(Path.Combine(path, "中文 目录", "壁纸.txt"), "hello");
        File.WriteAllBytes(Path.Combine(path, "sub", "data.bin"), new byte[] { 1, 2, 3 });
        File.WriteAllBytes(Path.Combine(path, "empty.txt"), Array.Empty<byte>());
    }

    private static void RunP3()
    {
        Section("P3 日志解析与增量读取");

        var root = NewTemp();
        try
        {
            var logPath = Path.Combine(root, "workshop_log.txt");
            File.WriteAllText(logPath, string.Join("\n", new[]
            {
                "[2026-11-30 20:00:00] [AppID 999] Unsubscribed from item 1",
                "[2026-11-30 20:00:01] [AppID 999] Detected workshop change : removing unsubscribed item 1",
                "[2026-11-30 20:00:02] [AppID 431960] Unsubscribed from item 111",
                "[2026-11-30 20:00:03] [AppID 431960] Detected workshop change : removing unsubscribed item 111",
                "[2026-11-30 20:00:04] [AppID 431960] Get details for item 222 failed : Access Denied",
                "[2026-11-30 20:00:05] [AppID 431960] Detected workshop change : removing unknown item 222",
                "[2026-11-30 20:00:06] [AppID 431960] Detected workshop change : changed cached item 333, new manifest abc",
                ""
            }));

            var reader = new WorkshopLogReader(431960);
            var first = reader.ReadFrom(logPath, 0);
            Equal(5, first.Events.Count, "日志事件数（过滤其他 AppID）");
            Check(first.Events.Any(x => x.Kind == LogEventKind.Unsubscribed && x.ItemId == 111), "识别主动取消订阅");
            Check(first.Events.Any(x => x.Kind == LogEventKind.RemovalUnknown && x.ItemId == 111 && x.Detail?.Contains("用户取消订阅") == true), "主动取消也归安全分支统一备份");
            Check(first.Events.Any(x => x.Kind == LogEventKind.RemovalUnknown && x.ItemId == 222), "识别下架移除");
            Check(first.Events.Any(x => x.Kind == LogEventKind.ChangedCached && x.ItemId == 333 && x.Detail == "abc"), "识别工坊更新");
            Equal("Access Denied", first.Events.First(x => x.Kind == LogEventKind.RemovalUnknown && x.ItemId == 222).Detail, "下架原因来自失败详情");
            // v1.1.25 审计 P2 #4：每个事件都带「本行结束偏移」，取消时才能只推进已处理的那部分。
            Check(first.Events.All(x => x.LineEnd > 0), "每个事件都带行结束偏移");
            Check(first.Events.Zip(first.Events.Skip(1)).All(p => p.First.LineEnd < p.Second.LineEnd), "行结束偏移严格递增");
            // 首个事件不是文件第一行（前两行属于别的 AppID，被过滤掉了）：偏移必须指到它自己那一行的行尾。
            var rawLines = File.ReadAllText(logPath).Split('\n');
            var firstEventLine = Array.FindIndex(rawLines, l => l.Contains("Unsubscribed from item 111"));
            var expectedLineEnd = rawLines
                .Take(firstEventLine + 1)
                .Sum(l => System.Text.Encoding.UTF8.GetByteCount(l) + 1);
            Equal((long)expectedLineEnd, first.Events[0].LineEnd, "行结束偏移等于该行在文件里的字节位置");

            Equal(LogEventKind.RemovalUnknown, reader.LastRemoval(111), "历史原因：主动取消也统一备份");
            Equal(LogEventKind.RemovalUnknown, reader.LastRemoval(222), "历史原因：下架");

            // Steam 同步/云端变化也会写 removing unsubscribed item：无论有没有显式 Unsubscribed
            // from item 都归到安全分支（走备份，绝不静默删影子）。
            var syncLogPath = Path.Combine(root, "sync-log.txt");
            File.WriteAllText(syncLogPath, string.Join("\n", new[]
            {
                "[2026-12-09 12:12:12] [AppID 431960] Detected workshop change : removing unsubscribed item 3846782841",
                ""
            }));
            var syncReader = new WorkshopLogReader(431960);
            var syncEvents = syncReader.ReadFrom(syncLogPath, 0).Events;
            Equal(1, syncEvents.Count, "无主动取消记录也保留日志事件");
            Equal(LogEventKind.RemovalUnknown, syncEvents[0].Kind, "云端列表移除按安全分支处理");
            Equal(LogEventKind.RemovalUnknown, syncReader.LastRemoval(3846782841), "云端移除历史按安全分支记录");
            Check(syncEvents[0].Detail?.Contains("订阅列表移除") == true, "云端移除详情说明统一备份");
            Check(!first.Events.Any(x => x.ItemId == 1), "其他 AppID 事件被忽略");

            var second = reader.ReadFrom(logPath, first.NextOffset);
            Equal(0, second.Events.Count, "未追加时无新事件");

            File.AppendAllText(logPath, "[2026-11-30 20:01:00] [AppID 431960] Detected workshop change : changed cached item 444, new manifest def\n");
            var third = reader.ReadFrom(logPath, second.NextOffset);
            Equal(1, third.Events.Count, "追加后只读新增");
            Equal(444u, third.Events[0].ItemId, "新增事件 id");

            var partialOffset = third.NextOffset;
            File.AppendAllText(logPath, "[2026-11-30 20:02:00] [AppID 431960] Detected workshop change : changed cached item 555");
            var partial = reader.ReadFrom(logPath, partialOffset);
            Equal(0, partial.Events.Count, "未完成行不产生事件");
            Equal(partialOffset, partial.NextOffset, "未完成行不推进偏移");

            File.AppendAllText(logPath, ", new manifest ghi\n");
            var completed = reader.ReadFrom(logPath, partialOffset);
            Equal(1, completed.Events.Count, "补全换行后读取事件");
            Equal(555u, completed.Events[0].ItemId, "补全事件 id");

            File.WriteAllText(logPath, "[2026-11-30 21:00:00] [AppID 431960] Detected workshop change : changed cached item 666, new manifest x\n");
            var truncated = reader.ReadFrom(logPath, completed.NextOffset);
            Check(truncated.Reset, "文件截断触发重置");
            Equal(1, truncated.Events.Count, "截断后从文件头读取");
            Equal(666u, truncated.Events[0].ItemId, "截断后事件 id");

            // 阶段二 #4：单次读取有上限，不再按剩余长度整块 new（GB 级日志会直接 OOM）。
            var capLimit = WorkshopLogReader.MaxReadBytes;
            Equal(8 * 1024 * 1024, capLimit, "单次读取上限为 8 MB");
            var mixed = string.Join("\n", new[]
            {
                "[2026-11-30 22:00:00] [AppID 431960] Detected workshop change : changed cached item 777, new manifest cap",
                ""
            });
            File.WriteAllText(logPath, mixed);
            var small = reader.ReadFrom(logPath, 0);
            Check(!reader.LastReadTruncated, "小文件不触发截断标记");
            Equal(1, small.Events.Count, "小文件照常解析");

            File.WriteAllText(logPath, mixed);
            File.AppendAllText(logPath, new string('x', capLimit) + "\n");
            var big = reader.ReadFrom(logPath, 0);
            Check(reader.LastReadTruncated, "超限文件标记为截断");
            Equal(1, big.Events.Count, "截断读取仍返回本次完整行");

            // 接着从截断处读：剩下的 8 MB 一个换行都没有，必须跳过，否则下一轮会原地重读同一段。
            var skipped = reader.ReadFrom(logPath, big.NextOffset);
            Check(reader.SkippedOversizeLines > 0, "超出上限且无换行的行被跳过");
            Equal(0, skipped.Events.Count, "超长单行不产生事件");
            Check(skipped.NextOffset > big.NextOffset, "跳过后偏移前进（不会卡死在同一位置）");
            Check(!skipped.Reset, "跳过是顺序读取，不是文件被截断");
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP4()
    {
        Section("P4 对账引擎五场景");

        var root = NewTemp();
        try
        {
            var steam = Path.Combine(root, "steam");
            var log = new Logger(Path.Combine(root, "logs"));
            var config = new AppConfig
            {
                SteamPath = steam,
                ShadowRoot = Path.Combine(root, "shadow"),
                BackupRoot = Path.Combine(root, "backup"),
                UpdateRefreshDelaySeconds = 1
            };
            Directory.CreateDirectory(steam);
            WriteAcf(steam, new uint[] { 111, 333, 444, 555, 666, 777, 888 });
            CreateContent(steam, 111);

            var store = new ShadowStore(config, log);
            foreach (var id in new uint[] { 333, 444, 555, 666, 888 })
            {
                var content = CreateContent(steam, id);
                Check(store.Build(id, content, id.ToString(), CancellationToken.None).Success, $"准备影子 {id}");
                Directory.Delete(content, true);
            }

            var dest666 = Path.Combine(config.BackupRoot, "666");
            Directory.CreateDirectory(dest666);
            File.WriteAllText(Path.Combine(dest666, "existing.txt"), "keep");

            var logPath = Path.Combine(steam, "logs", "workshop_log.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            File.WriteAllText(logPath, string.Join("\n", new[]
            {
                "[2026-11-30 20:00:00] [AppID 431960] Unsubscribed from item 444",
                "[2026-11-30 20:00:01] [AppID 431960] Detected workshop change : removing unsubscribed item 444",
                "[2026-11-30 20:00:02] [AppID 431960] Get details for item 333 failed : Access Denied",
                "[2026-11-30 20:00:03] [AppID 431960] Detected workshop change : removing unknown item 333",
                "[2026-11-30 20:00:04] [AppID 431960] Get details for item 666 failed : Access Denied",
                "[2026-11-30 20:00:05] [AppID 431960] Detected workshop change : removing unknown item 666",
                "[2026-11-30 20:00:06] [AppID 431960] Detected workshop change : removing unsubscribed item 888",
                ""
            }));

            var notifier = new TestNotifier();
            var engine = new GuardEngine(config, log, notifier, Path.Combine(root, "state.json"));
            var summary = engine.ReconcileAsync().GetAwaiter().GetResult();

            Equal(1, summary.ShadowsBuilt, "111 建立影子");
            Equal(4, summary.Backups, "333/444/555/888 所有删除事件统一备份");
            Equal(0, summary.Cleaned, "主动取消也不再直接清理影子");
            Equal(1, summary.DestinationExists, "666 目标已存在");
            Equal(1, summary.Unrecoverable, "777 无法恢复");
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "888")), "888 云端移除也备份");
            Check(!Directory.Exists(Path.Combine(config.ShadowRoot, "888")), "888 影子已从影子根移走");
            Equal(0, summary.Failed, "五场景无失败");
            Check(notifier.Messages.Any(m => m.Contains("壁纸已备份") && m.Contains("444")), "主动取消也发备份通知 444");
            Check(notifier.Messages.Any(m => m.Contains("目标已存在，未覆盖") && m.Contains("666")), "不覆盖通知 666");
            Check(notifier.Messages.Any(m => m.Contains("壁纸已备份") && m.Contains("333")), "下架备份通知 333");

            Check(Directory.Exists(Path.Combine(config.ShadowRoot, "111")), "111 影子存在");
            Equal("v1-111", File.ReadAllText(Path.Combine(config.ShadowRoot, "111", "wallpaper.png")), "111 影子内容");
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "333")), "333 已备份");
            Check(!Directory.Exists(Path.Combine(config.ShadowRoot, "333")), "333 影子已移动");
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "444")), "444 主动取消也备份，由用户自行删除");
            Check(!Directory.Exists(Path.Combine(config.ShadowRoot, "444")), "444 影子已移入备份");
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "555")), "555 保守备份");
            Check(Directory.Exists(Path.Combine(config.ShadowRoot, "666")), "666 不覆盖并保留影子");
            Equal("keep", File.ReadAllText(Path.Combine(dest666, "existing.txt")), "666 原文件未被覆盖");
            Check(!Directory.Exists(Path.Combine(config.ShadowRoot, "777")), "777 无影子");
            Equal(2, engine.Status.ProtectedCount, "对账后保护张数（666 目标已存在保留，111 新建）");

            var inventory = BackupInventory.Scan(config.BackupRoot);
            Equal(5, inventory.Items, "备份容量：张数");
            Equal(9, inventory.Files, "备份容量：文件数");
            Check(inventory.Bytes > 0, "备份容量：字节数大于零");
            Check(inventory.LargestItemId != null, "备份容量：能指出最大一张");
            Check(engine.Status.BackupUsage is { Items: 5 }, "对账后状态带备份容量");

            // 中危 1：备份成功后按增量累加一张，不再整份重扫备份根（误差由下一次对账尾的 Scan 纠正）。
            var grow = new BackupInventory(2, 4, 200, 20, 120);
            var grew = grow.AddItem(901, 2, 1024);
            Equal(3, grew.Items, "增量累加：张数 +1");
            Equal(6, grew.Files, "增量累加：文件数累加");
            Equal(1224L, grew.Bytes, "增量累加：字节数累加");
            Equal(901u, grew.LargestItemId, "增量累加：新一张更大时更新最大项");
            Equal(1024L, grew.LargestBytes, "增量累加：最大项字节数");

            var smaller = grew.AddItem(902, 1, 10);
            Equal(901u, smaller.LargestItemId, "增量累加：更小的一张不抢最大项");
            Equal(1024L, smaller.LargestBytes, "增量累加：最大项字节数保持不变");
            Equal(1234L, smaller.Bytes, "增量累加：小目录只加字节");

            var first = BackupInventory.Empty.AddItem(903, 1, 5);
            Equal(903u, first.LargestItemId, "增量累加：空摘要的第一张即最大项");
            Equal(5L, first.LargestBytes, "增量累加：空摘要第一张记最大字节");
            Equal(0L, BackupInventory.Empty.Bytes, "空摘要字节数为零");

            // 复制中的临时目录（.333.copying-xxx）不能算成一张备份。
            Directory.CreateDirectory(Path.Combine(config.BackupRoot, ".333.copying-temp"));
            File.WriteAllText(Path.Combine(config.BackupRoot, ".333.copying-temp", "junk.txt"), "junk");
            Equal(5, BackupInventory.Scan(config.BackupRoot).Items, "临时目录不计入备份张数");

            var second = engine.ReconcileAsync().GetAwaiter().GetResult();
            Equal(0, second.ShadowsBuilt, "重复对账不重复建立");
            Equal(0, second.Backups, "重复对账不重复备份");
            Equal(1, second.DestinationExists, "重复对账仍报告目标存在");
            Check(Directory.Exists(dest666), "重复对账不覆盖目标");

            var dryRoot = NewTemp();
            try
            {
                var drySteam = Path.Combine(dryRoot, "steam");
                Directory.CreateDirectory(drySteam);
                WriteAcf(drySteam, new uint[] { 111 });
                CreateContent(drySteam, 111);
                var dryConfig = new AppConfig
                {
                    SteamPath = drySteam,
                    ShadowRoot = Path.Combine(dryRoot, "shadow"),
                    BackupRoot = Path.Combine(dryRoot, "backup"),
                    DryRun = true
                };
                var dryEngine = new GuardEngine(dryConfig, new Logger(Path.Combine(dryRoot, "logs")), new TestNotifier(), Path.Combine(dryRoot, "state.json"));
                var drySummary = dryEngine.ReconcileAsync().GetAwaiter().GetResult();
                Equal(1, drySummary.ShadowsBuilt, "演练统计将建立影子");
                Check(!Directory.Exists(Path.Combine(dryConfig.ShadowRoot, "111")), "演练不写影子");
            }
            finally
            {
                Cleanup(dryRoot);
            }

            // 影子缺失（TOCTOU 兜底）：影子在 Backup 之前消失。用零填充目录名确定性触发——
            // 目录 "000999" 能过 uint.TryParse 被当成 999，但 ShadowItemPath(999) 是 "999"，于是 Backup 返回 ShadowMissing。
            var missRoot = NewTemp();
            try
            {
                var missSteam = Path.Combine(missRoot, "steam");
                Directory.CreateDirectory(missSteam);
                WriteAcf(missSteam, new uint[] { 111 });
                CreateContent(missSteam, 111);
                var missConfig = new AppConfig
                {
                    SteamPath = missSteam,
                    ShadowRoot = Path.Combine(missRoot, "shadow"),
                    BackupRoot = Path.Combine(missRoot, "backup")
                };
                Directory.CreateDirectory(Path.Combine(missConfig.ShadowRoot, "000999"));

                var missNotifier = new TestNotifier();
                var missEngine = new GuardEngine(missConfig, new Logger(Path.Combine(missRoot, "logs")), missNotifier, Path.Combine(missRoot, "state.json"));
                var missSummary = missEngine.ReconcileAsync().GetAwaiter().GetResult();

                Equal(1, missSummary.Failed, "影子缺失计入失败");
                Equal(0, missSummary.Backups, "影子缺失不产生备份");
                Check(!Directory.Exists(Path.Combine(missConfig.BackupRoot, "999")), "影子缺失不写备份目录");
                Check(missNotifier.Messages.Any(m => m.StartsWith("Warning: 影子缺失，无法备份") && m.Contains("999")), "影子缺失有气泡提醒 999");
                Check(missEngine.Status.LastBackupDetail is { Success: false, ItemId: 999 }, "状态记录影子缺失详情");
                Check((missEngine.Status.LastError ?? "").Contains("影子缺失：999"), "状态错误行指向 999");
            }
            finally
            {
                Cleanup(missRoot);
            }
        }
        finally
        {
            Cleanup(root);
        }

        RunP4Events();
    }

    private static void RunP4Events()
    {
        Section("P4 事件、并发与状态");

        var root = NewTemp();
        try
        {
            var steam = Path.Combine(root, "steam");
            var log = new Logger(Path.Combine(root, "logs"));
            var config = new AppConfig
            {
                SteamPath = steam,
                ShadowRoot = Path.Combine(root, "shadow"),
                BackupRoot = Path.Combine(root, "backup"),
                UpdateRefreshDelaySeconds = 1
            };
            Directory.CreateDirectory(steam);
            WriteAcf(steam, new uint[] { 777, 888, 999 });
            CreateContent(steam, 777);
            CreateContent(steam, 888);
            CreateContent(steam, 999);

            var logPath = Path.Combine(steam, "logs", "workshop_log.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            File.WriteAllText(logPath, "");

            var notifier = new TestNotifier();
            var statePath = Path.Combine(root, "state.json");
            var engine = new GuardEngine(config, log, notifier, statePath);
            var initial = engine.ReconcileAsync().GetAwaiter().GetResult();
            Equal(3, initial.ShadowsBuilt, "事件测试初始影子");
            Check(notifier.Messages.Any(m => m.Contains("WallpaperGuard 已开始保护")), "首次对账通知已发送");

            var content777 = Path.Combine(steam, "steamapps", "workshop", "content", "431960", "777");
            Directory.Delete(content777, true);
            File.AppendAllText(logPath, "[2026-11-30 21:00:00] [AppID 431960] Get details for item 777 failed : File Not Found\n[2026-11-30 21:00:01] [AppID 431960] Detected workshop change : removing unknown item 777\n");
            var processed = engine.PollOnceAsync().GetAwaiter().GetResult();
            Equal(2, processed, "监听读取下架事件");
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "777")), "下架事件自动备份");
            Check(!Directory.Exists(Path.Combine(config.ShadowRoot, "777")), "下架事件备份后清理影子");
            Check(notifier.Messages.Any(m => m.Contains("壁纸已备份") && m.Contains("777")), "下架事件备份通知 777");
            var detail777 = engine.Status.LastBackupDetail;
            Check(detail777 != null && detail777.ItemId == 777 && detail777.Success, "备份详情记录 777 成功");
            Equal(2L, detail777?.Trigger?.LineNumber ?? -1, "备份详情绑定工坊日志行号");
            Equal(LogEventKind.RemovalUnknown, detail777?.Trigger?.Kind ?? LogEventKind.Unsubscribed, "备份详情绑定事件类型");
            Check(
                notifier.Messages.Any(m => m.Contains("壁纸已备份") && m.Contains("777") && m.Contains("workshop_log.txt:2")),
                "备份通知带触发日志行号");
            // 中危 1：备份成功后容量是按增量累加的（不再整份重扫备份根），状态里立刻能读到这一张。
            var usage777 = engine.Status.BackupUsage;
            Check(usage777 != null, "备份成功后状态带备份容量");
            Equal(1, usage777?.Items ?? -1, "增量累加：张数 +1");
            Equal(2, usage777?.Files ?? -1, "增量累加：文件数与实测一致");
            Equal(777u, usage777?.LargestItemId ?? 0u, "增量累加的最大一张是刚备份的作品");
            Equal(
                new FileInfo(Path.Combine(config.BackupRoot, "777", "wallpaper.png")).Length +
                new FileInfo(Path.Combine(config.BackupRoot, "777", "project.json")).Length,
                usage777?.Bytes ?? -1,
                "增量累加的字节数与实测一致");

            Equal(0, engine.PollOnceAsync().GetAwaiter().GetResult(), "重复轮询不重放");

            var content888 = Path.Combine(steam, "steamapps", "workshop", "content", "431960", "888");
            File.Delete(Path.Combine(content888, "wallpaper.png"));
            File.WriteAllText(Path.Combine(content888, "wallpaper.png"), "v2-888");
            File.AppendAllText(logPath, "[2026-11-30 21:01:00] [AppID 431960] Detected workshop change : changed cached item 888, new manifest def\n");
            engine.PollOnceAsync().GetAwaiter().GetResult();
            engine.ProcessPendingUpdatesAsync(force: true).GetAwaiter().GetResult();
            Equal("v2-888", File.ReadAllText(Path.Combine(config.ShadowRoot, "888", "wallpaper.png")), "工坊更新刷新影子");

            var content999 = Path.Combine(steam, "steamapps", "workshop", "content", "431960", "999");
            Directory.Delete(content999, true);
            var evt = new WorkshopLogEvent(LogEventKind.RemovalUnknown, 999, DateTime.Now, "test", 1, "Access Denied");
            var tasks = Enumerable.Range(0, 8).Select(_ => engine.HandleEventAsync(evt)).ToArray();
            Task.WhenAll(tasks).GetAwaiter().GetResult();
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "999")), "并发下架只产生一个备份");
            Check(!Directory.Exists(Path.Combine(config.ShadowRoot, "999")), "并发下架影子已清理");
            Equal(0, Directory.GetDirectories(config.BackupRoot, ".999.copying-*").Length, "并发下架无临时残留");

            var restarted = new GuardEngine(config, log, notifier, statePath);
            Equal(0, restarted.PollOnceAsync().GetAwaiter().GetResult(), "重启后不重放日志");
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "777")), "重启后备份仍在");
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP5()
    {
        Section("P5 引擎生命周期");

        var root = NewTemp();
        try
        {
            var steam = Path.Combine(root, "steam");
            var config = new AppConfig
            {
                SteamPath = steam,
                ShadowRoot = Path.Combine(root, "shadow"),
                BackupRoot = Path.Combine(root, "backup"),
                PollSeconds = 1,
                Notify = false
            };
            Directory.CreateDirectory(steam);
            WriteAcf(steam, new uint[] { 111 });
            CreateContent(steam, 111);
            var logPath = Path.Combine(steam, "logs", "workshop_log.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            File.WriteAllText(logPath, "");

            var notifier = new TestNotifier();
            var engine = new GuardEngine(config, new Logger(Path.Combine(root, "logs")), notifier, Path.Combine(root, "state.json"));
            var statusEvents = 0;
            engine.StatusChanged += _ => Interlocked.Increment(ref statusEvents);

            engine.Start();
            engine.Start();
            Check(WaitUntil(() => engine.Status.Phase == "监控中", 10000), "启动后进入监控中");
            Equal(1, engine.Status.ProtectedCount, "启动对账保护 1 张");
            Check(Directory.Exists(Path.Combine(config.ShadowRoot, "111")), "启动对账建立影子");
            Check(statusEvents > 0, "状态事件已触发");

            engine.StopAsync().GetAwaiter().GetResult();
            engine.StopAsync().GetAwaiter().GetResult();
            Check(true, "停止幂等");
            Thread.Sleep(1200);
            Check(!Directory.Exists(Path.Combine(config.BackupRoot, "111")), "停止后不再处理事件");
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP10()
    {
        Section("P10 暂停监控");

        var root = NewTemp();
        try
        {
            var steam = Path.Combine(root, "steam");
            var config = new AppConfig
            {
                SteamPath = steam,
                ShadowRoot = Path.Combine(root, "shadow"),
                BackupRoot = Path.Combine(root, "backup"),
                PollSeconds = 1,
                Notify = true
            };
            Directory.CreateDirectory(steam);
            WriteAcf(steam, new uint[] { 321 });
            CreateContent(steam, 321);

            var logPath = Path.Combine(steam, "logs", "workshop_log.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            File.WriteAllText(logPath, "");

            var notifier = new TestNotifier();
            var engine = new GuardEngine(
                config,
                new Logger(Path.Combine(root, "logs")),
                notifier,
                Path.Combine(root, "state.json"));

            var built = engine.ReconcileAsync().GetAwaiter().GetResult();
            Equal(1, built.ShadowsBuilt, "暂停测试初始影子");

            Check(!engine.IsPaused, "初始未暂停");
            var threw = false;
            try
            {
                engine.Pause(TimeSpan.Zero);
            }
            catch (ArgumentOutOfRangeException)
            {
                threw = true;
            }

            Check(threw, "零时长暂停被拒绝");

            engine.Pause(TimeSpan.FromSeconds(2));
            Check(engine.IsPaused, "暂停后 IsPaused");
            Equal("已暂停", engine.Status.Phase, "暂停后阶段");
            Check(engine.Status.PauseUntilUtc != null, "暂停带结束时刻");
            Check(notifier.Messages.Any(m => m.Contains("已暂停监控")), "暂停通知已发送");

            // 暂停期间工坊日志里有下架事件：不读日志、不备份、偏移不推进。
            var content321 = Path.Combine(steam, "steamapps", "workshop", "content", "431960", "321");
            Directory.Delete(content321, true);
            File.AppendAllText(
                logPath,
                "[2026-11-30 22:00:00] [AppID 431960] Get details for item 321 failed : Access Denied\n" +
                "[2026-11-30 22:00:01] [AppID 431960] Detected workshop change : removing unknown item 321\n");

            Equal(0, engine.PollOnceAsync().GetAwaiter().GetResult(), "暂停期间不处理事件");
            Check(!Directory.Exists(Path.Combine(config.BackupRoot, "321")), "暂停期间不备份");
            Check(Directory.Exists(Path.Combine(config.ShadowRoot, "321")), "暂停期间影子保留");

            // 手动恢复：回到监控中；对账补做在轮询循环里，这里只断言状态与标记。
            engine.Resume("自检手动恢复");
            Check(!engine.IsPaused, "恢复后 IsPaused=false");
            Equal("监控中", engine.Status.Phase, "恢复后阶段");
            Check(notifier.Messages.Any(m => m.Contains("已恢复监控")), "恢复通知已发送");

            // 再暂停一次，等它到点自动恢复：到点后第一次 Poll 只负责恢复，第二次才处理积压事件。
            engine.Pause(TimeSpan.FromSeconds(2));
            Thread.Sleep(2600);
            Equal(0, engine.PollOnceAsync().GetAwaiter().GetResult(), "到点那次只做恢复");
            Check(!engine.IsPaused, "到点自动恢复");
            Equal("监控中", engine.Status.Phase, "到点后阶段回到监控中");
            Check(Directory.Exists(Path.Combine(config.BackupRoot, "321")), "到点恢复后补对账并完成备份");
            Check(!Directory.Exists(Path.Combine(config.ShadowRoot, "321")), "到点恢复后影子已清理");

            var backlog = engine.PollOnceAsync().GetAwaiter().GetResult();
            Equal(2, backlog, "暂停期间积压的事件在恢复后补处理");

            engine.StopAsync().GetAwaiter().GetResult();
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP8()
    {
        Section("P8 主界面文本");
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        Equal("监控中", DashboardText.Phase(new GuardStatus(3, "监控中", null, null, now)), "状态阶段");
        Equal("未知", DashboardText.Phase(new GuardStatus(0, "  ", null, null, now)), "空阶段回退");
        Equal("已保护 1,085 张壁纸", DashboardText.ProtectedSummary(new GuardStatus(1085, "监控中", null, null, now)), "保护数量千分位");
        Equal("尚无备份", DashboardText.LastBackup(new GuardStatus(0, "监控中", null, null, now)), "无备份文案");
        Equal("wallpaper.png", DashboardText.LastBackup(new GuardStatus(1, "监控中", null, "C:\\backup\\1085\\wallpaper.png", now)), "备份文件名");
        Equal("1085", DashboardText.LastBackup(new GuardStatus(1, "监控中", null, "C:\\backup\\1085\\", now)), "备份目录名");
        Equal(string.Empty, DashboardText.LastError(new GuardStatus(0, "监控中", null, null, now)), "无错误为空");
        Equal("读取失败", DashboardText.LastError(new GuardStatus(0, "监控中", "读取失败", null, now)), "错误原文");
        Equal("刚刚", DashboardText.RelativeTime(now, now), "刚刚");
        Equal("刚刚", DashboardText.RelativeTime(now.AddSeconds(-30), now), "30 秒内仍是刚刚");
        Equal("3 分钟前", DashboardText.RelativeTime(now.AddSeconds(-180), now), "分钟文案");
        Equal("2 小时前", DashboardText.RelativeTime(now.AddHours(-2), now), "小时文案");
        Equal("4 天前", DashboardText.RelativeTime(now.AddDays(-4), now), "天文案");
        Equal("更新于 刚刚", DashboardText.Updated(new GuardStatus(0, "监控中", null, null, now), now), "更新时间");
        Equal(
            "对账完成：建立 1，刷新 2，备份 3，清理 4，目标已存在 5，无法恢复 6，失败 7。",
            DashboardText.ReconcileResult(new ReconcileSummary(1, 2, 3, 4, 5, 6, 7)),
            "对账摘要文案");

        var logPath = "D:\\steam\\logs\\workshop_log.txt";
        var unknownTrigger = new WorkshopLogEvent(
            LogEventKind.RemovalUnknown, 777, new DateTime(2026, 11, 30, 21, 0, 1), "removing unknown item 777", 42, "Access Denied");
        var okDetail = new BackupDetail(777, "C:\\backup\\777", true, "作品被下架或删除", null, unknownTrigger, now, logPath);
        var failDetail = new BackupDetail(778, "C:\\backup\\778", false, "作品被下架或删除", "磁盘已满", null, now, logPath);
        var noLogDetail = new BackupDetail(779, "C:\\backup\\779", true, "内容消失且无日志记录", null, null, now, logPath);

        Equal("备份成功", DashboardText.BackupStatusWord(okDetail), "备份成功短语");
        Equal("备份失败：磁盘已满", DashboardText.BackupStatusWord(failDetail), "备份失败短语");
        Equal("备份失败：未知原因", DashboardText.BackupStatusWord(failDetail with { Error = null }), "备份失败无原因");
        Equal("触发：下架/未知删除 21:00:01 · workshop_log.txt:42", DashboardText.BackupTrigger(okDetail), "备份触发含日志行号");
        Equal("触发：启动对账发现内容消失（workshop_log.txt 无相关记录）", DashboardText.BackupTrigger(noLogDetail), "无日志记录时的触发说明");
        Equal(
            "备份成功｜触发：下架/未知删除 21:00:01 · workshop_log.txt:42",
            DashboardText.BackupDetailText(okDetail),
            "备份详情整行文案");

        var changedTrigger = unknownTrigger with { Kind = LogEventKind.ChangedCached, Timestamp = null };
        Equal("触发：工坊更新 · workshop_log.txt:42", DashboardText.BackupTrigger(okDetail with { Trigger = changedTrigger }), "缺时间戳的触发文案");
        Equal(
            "触发：取消订阅 21:00:01 · workshop_log.txt:42",
            DashboardText.BackupTrigger(okDetail with { Trigger = unknownTrigger with { Kind = LogEventKind.RemovalUnsubscribed } }),
            "取消订阅触发文案");
        Equal(
            "触发：下架/未知删除 21:00:01 · workshop_log.txt:42",
            DashboardText.BackupTrigger(okDetail),
            "云端移除走下架/未知删除文案");

        Equal("剩余 45 秒", DashboardText.RemainingText(TimeSpan.FromSeconds(45)), "剩余秒数");
        Equal("剩余 5 分钟", DashboardText.RemainingText(TimeSpan.FromMinutes(5)), "剩余整分钟");
        Equal("剩余 3 分 20 秒", DashboardText.RemainingText(TimeSpan.FromSeconds(200)), "剩余分秒");
        Equal("已到点", DashboardText.RemainingText(TimeSpan.Zero), "已到点");

        // 暂停时间按本地时区展示：这里用本地 kind 的 DateTime 让断言与机器时区无关。
        var localUntil = DateTime.SpecifyKind(now.AddMinutes(30), DateTimeKind.Local);
        Equal(
            string.Empty,
            DashboardText.PauseStatus(new GuardStatus(3, "监控中", null, null, now)),
            "未暂停无暂停文案");
        Equal(
            "已暂停监控，12:30:00 自动恢复",
            DashboardText.PauseStatus(new GuardStatus(3, "已暂停", null, null, now, null, localUntil)),
            "暂停说明文案");
        Equal(
            "暂停监控",
            DashboardText.PauseMenuText(new GuardStatus(3, "监控中", null, null, now), now),
            "托盘暂停菜单未暂停文案");
        Equal(
            "暂停中（剩余 30 分钟）",
            DashboardText.PauseMenuText(new GuardStatus(3, "已暂停", null, null, now, null, now.AddMinutes(30)), now),
            "托盘暂停菜单暂停中文案");

        // 备份容量文案：主界面“备份目录”行与托盘菜单共用。
        Equal("尚无备份", DashboardText.BackupUsage(null), "空容量文案");
        Equal("尚无备份", DashboardText.BackupUsage(BackupInventory.Empty), "零张容量文案");
        Equal("备份 3 张 · 1.5 KB", DashboardText.BackupUsage(new BackupInventory(3, 12, 1536)), "容量摘要");
        Equal("备份目录为空：D:\bak", DashboardText.BackupUsageDetail(null, "D:\bak"), "空容量明细");
        Equal(
            "备份 3 张，共 12 个文件，占用 1.5 KB；最大一张 42（1 KB）",
            DashboardText.BackupUsageDetail(new BackupInventory(3, 12, 1536, 42, 1024), "D:\bak"),
            "容量明细含最大一张");
        Equal(
            "备份 1 张，共 2 个文件，占用 1 KB",
            DashboardText.BackupUsageDetail(new BackupInventory(1, 2, 1024), "D:\bak"),
            "容量明细不含最大一张");

        // 版本号与仓库链接（v1.3.0）：界面展示的纯文本全部由 DashboardText 生成。
        Equal("https://github.com/exmax27/WallpaperGuard", DashboardText.RepositoryUrl, "仓库地址");
        Equal("GitHub 仓库", DashboardText.RepositoryLinkText, "仓库链接文案");
        Equal(
            "在浏览器中打开 GitHub 仓库：https://github.com/exmax27/WallpaperGuard",
            DashboardText.RepositoryTooltip,
            "仓库链接悬停提示");
        Equal("v1.3.0", DashboardText.VersionLabel("1.3.0"), "版本号加 v 前缀");
        Equal("v1.3.0", DashboardText.VersionLabel("1.3.0+abc123"), "版本号去掉构建元数据");
        Equal("v1.3.0", DashboardText.VersionLabel(" v1.3.0 "), "版本号去空白与重复 v");
        Equal(string.Empty, DashboardText.VersionLabel(null), "空版本号返回空串");
        Equal(string.Empty, DashboardText.VersionLabel("   "), "空白版本号返回空串");
        Equal("WallpaperGuard 壁纸保护 v1.3.0", DashboardText.MainWindowTitle("1.3.0"), "标题带版本号");
        Equal("WallpaperGuard 壁纸保护", DashboardText.MainWindowTitle(null), "无版本号时标题不变");
        Equal("打开 GitHub 仓库失败：未知原因", DashboardText.RepositoryOpenFailed(" "), "打开仓库失败无原因");
        Equal("打开 GitHub 仓库失败：boom", DashboardText.RepositoryOpenFailed(" boom "), "打开仓库失败原因");
    }

private static void RunP9()
    {
        Section("P9 DPI 缩放布局");

        Equal(1f, DpiLayout.DpiFactor(0), "非法 DPI 视为 96");
        Equal(1f, DpiLayout.DpiFactor(96), "96 DPI 系数");
        Equal(1.25f, DpiLayout.DpiFactor(120), "120 DPI 系数");
        Equal(1.5f, DpiLayout.DpiFactor(144), "144 DPI 系数");

        Equal(1350, DpiLayout.Px(DpiLayout.LogicalWidth, 1.5f), "900 逻辑宽在 150% 下的像素");
        Equal(1020, DpiLayout.Px(DpiLayout.LogicalHeight, 1.5f), "680 逻辑高在 150% 下的像素");
        Equal(7, DpiLayout.Px(6.5f, 1f), "浮点像素按远离零取整");

        Equal(12, DpiLayout.FontPx(9f, 1f), "9 磅在 96 DPI 下的像素字号");
        Equal(18, DpiLayout.FontPx(9f, 1.5f), "9 磅在 150% 下的像素字号");
        Equal(21, DpiLayout.FontPx(16f, 1f), "16 磅在 96 DPI 下的像素字号");
        Equal(32, DpiLayout.FontPx(16f, 1.5f), "16 磅在 150% 下的像素字号");
        Equal(1, DpiLayout.FontPx(1f, 0.75f), "极小字号不低于 1 像素");

        Equal(51, DpiLayout.LineBox(19f, 1.5f), "19 磅在 150% 下的文本行盒");
        Equal(44, DpiLayout.RowHeight(44, 19f, 1f, 8), "96 DPI 下卡片数值行保持设计高");
        Equal(66, DpiLayout.RowHeight(44, 19f, 1.5f, 8), "150% 下卡片数值行随字号放大");
        Equal(51, DpiLayout.RowHeight(34, 9f, 1.5f, 10), "150% 下状态胶囊不矮于文本行盒");
        Check(
            DpiLayout.RowHeight(44, 19f, 1.5f, 8) > DpiLayout.RowHeight(44, 19f, 1f, 8),
            "行高随缩放单调变大");

        var plan96 = DpiLayout.Plan(96, 0, 0);
        Equal(1f, plan96.Scale, "96 DPI 不缩放");
        Equal(DpiLayout.LogicalWidth, plan96.Width, "96 DPI 客户区宽");
        Equal(DpiLayout.LogicalHeight, plan96.Height, "96 DPI 客户区高");

        var plan120 = DpiLayout.Plan(120, 0, 0);
        Equal(1125, plan120.Width, "125% 客户区宽");
        Equal(850, plan120.Height, "125% 客户区高");

        var plan144 = DpiLayout.Plan(144, 0, 0);
        Equal(1.5f, plan144.Scale, "150% 系数");
        Equal(1350, plan144.Width, "150% 客户区宽");
        Equal(1020, plan144.Height, "150% 客户区高");

        // 1536x864 的笔记本屏开 150%：整体收缩到放得下，而不是把窗口撑出屏幕。
        var laptop = DpiLayout.Plan(144, 1536, 864);
        Check(Math.Abs(laptop.Scale - (864f - 69f) / 680f) < 0.0005f, "小屏按高度收缩缩放系数");
        Check(laptop.Scale < 1.5f, "小屏缩放小于 DPI 系数");
        Equal(1052, laptop.Width, "小屏收缩后客户区宽");
        Check(
            laptop.Height + DpiLayout.Px(DpiLayout.FrameHeight, 1.5f) <= 864,
            "150% 下窗口整体不超出屏幕工作区");

        var tiny = DpiLayout.Plan(144, 700, 500);
        Equal(DpiLayout.MinScale, tiny.Scale, "极小屏夹到最小缩放");
        Equal(675, tiny.Px(DpiLayout.LogicalWidth), "最小缩放下客户区宽");
        Equal(510, tiny.Px(DpiLayout.LogicalHeight), "最小缩放下客户区高");

        var wide = DpiLayout.Plan(96, 1920, 1040);
        Equal(1f, wide.Scale, "大屏 96 DPI 不放大");
    }

    private static void RunP11()
    {
        Section("P11 首次运行引导探测");

        var root = NewTemp();
        try
        {
            var steam = Path.Combine(root, "steam");
            Directory.CreateDirectory(Path.Combine(steam, "steamapps", "workshop"));
            Directory.CreateDirectory(Path.Combine(steam, "logs"));
            File.WriteAllText(Path.Combine(steam, "logs", "workshop_log.txt"), "");
            WriteAcf(steam, new uint[] { 501, 502 });
            CreateContent(steam, 501);
            CreateContent(steam, 502);
            // Steam 自己会留下的临时目录不算作品。
            Directory.CreateDirectory(Path.Combine(steam, "steamapps", "workshop", "content", "431960", "1234.temp_write"));

            var shadow = Path.Combine(root, "shadow");
            var backup = Path.Combine(root, "backup");
            var ok = SetupProbe.Inspect(steam, shadow, backup);
            Check(ok.Ok, "三条路径都合法时 Ok");
            Equal(2, ok.ItemCount, "只统计数字 id 目录");
            Check(ok.HasManifest, "识别到工坊清单");
            Check(ok.HasWorkshopLog, "识别到工坊日志");

            var empty = SetupProbe.Inspect("", "", "");
            Check(!empty.Ok, "空路径不通过");
            Equal(SetupIssue.Empty, empty.SteamIssue, "Steam 路径为空");
            Equal(SetupIssue.Empty, empty.ShadowIssue, "影子路径为空");
            Equal(SetupIssue.Empty, empty.BackupIssue, "备份路径为空");

            Equal(SetupIssue.Missing, SetupProbe.Inspect(Path.Combine(root, "nope"), shadow, backup).SteamIssue, "Steam 目录不存在");
            var notSteam = Path.Combine(root, "plain");
            Directory.CreateDirectory(notSteam);
            Equal(SetupIssue.NotSteamRoot, SetupProbe.Inspect(notSteam, shadow, backup).SteamIssue, "缺少 steamapps 不算 Steam 根");

            var contentRoot = Path.Combine(steam, "steamapps", "workshop", "content", "431960");
            Equal(
                SetupIssue.InsideWorkshop,
                SetupProbe.Inspect(steam, Path.Combine(contentRoot, "shadow"), backup).ShadowIssue,
                "影子不能放在工坊内容里");
            Equal(
                SetupIssue.InsideWorkshop,
                SetupProbe.Inspect(steam, shadow, Path.Combine(contentRoot, "backup")).BackupIssue,
                "备份不能放在工坊内容里");
            Equal(
                SetupIssue.SameAsShadow,
                SetupProbe.Inspect(steam, shadow, shadow).BackupIssue,
                "备份不能与影子相同");

            // 换一个盘符即跨卷；SameVolume 只比较盘根，路径不必真实存在。
            var otherRoot = Path.GetPathRoot(Path.GetFullPath(root)) ?? "C:\\";
            var otherDrive = otherRoot[..1].Equals("Z", StringComparison.OrdinalIgnoreCase) ? "Y:" : "Z:";
            Equal(
                SetupIssue.CrossVolume,
                SetupProbe.Inspect(steam, otherDrive + "\\WallpaperGuard\\shadow", backup).ShadowIssue,
                "影子跨卷不通过");

            Equal(
                Path.Combine(Path.GetPathRoot(Path.GetFullPath(steam))!, "WallpaperGuard", "shadow"),
                SetupProbe.SuggestShadowRoot(steam),
                "推荐影子目录在 Steam 所在卷");
            Equal(
                Path.Combine(steam, "steamapps", "common", "wallpaper_engine", "projects", "myprojects"),
                SetupProbe.SuggestBackupRoot(steam),
                "推荐备份目录在 myprojects");
            Equal(string.Empty, SetupProbe.SuggestShadowRoot("  "), "空 Steam 路径没有推荐影子目录");
            Equal(string.Empty, SetupProbe.SuggestBackupRoot(""), "空 Steam 路径没有推荐备份目录");

            // 注册表里可能残留已卸载的 Steam，探测结果只要求“要么没有、要么是绝对路径”。
            var detected = SetupProbe.DetectSteamPath();
            Check(detected == null || Path.IsPathFullyQualified(detected), "探测到的 Steam 路径要么为空要么是绝对路径");

            // 引导页文案（P8 约定：所有面向用户的字符串都在 DashboardText）。
            Equal("可用", DashboardText.SetupIssueText(SetupIssue.None), "问题码 None 文案");
            Equal("目录不存在", DashboardText.SetupIssueText(SetupIssue.Missing), "问题码 Missing 文案");
            Equal("不是 Steam 根目录（缺少 steamapps）", DashboardText.SetupIssueText(SetupIssue.NotSteamRoot), "问题码 NotSteamRoot 文案");
            Equal("与 Steam 不在同一磁盘卷，硬链接会失败", DashboardText.SetupIssueText(SetupIssue.CrossVolume), "问题码 CrossVolume 文案");
            Equal("不能放在工坊内容目录里，会被 Steam 一起删掉", DashboardText.SetupIssueText(SetupIssue.InsideWorkshop), "问题码 InsideWorkshop 文案");
            Equal("不能与影子目录相同", DashboardText.SetupIssueText(SetupIssue.SameAsShadow), "问题码 SameAsShadow 文案");
            Equal(DashboardText.SetupSteamHint, DashboardText.SetupFieldHint(DashboardText.SetupSteamHint, SetupIssue.None), "无问题时保留原提示");
            Equal("目录不存在", DashboardText.SetupFieldHint(DashboardText.SetupSteamHint, SetupIssue.Missing), "有问题时替换成问题说明");
            Equal("请先修正上面标红的问题。", DashboardText.SetupSummary(empty), "未通过时要求先修正");
            Equal(
                "已检测到工坊内容 2 个作品",
                DashboardText.SetupSummary(ok),
                "通过时报告作品数");
            Equal(
                "已检测到工坊内容 2 个作品（未找到工坊清单，可能还没订阅）",
                DashboardText.SetupSummary(ok with { HasManifest = false }),
                "缺清单时附加说明");
            Equal(
                "这个 Steam 里还没有已订阅的壁纸；启动后随时订阅，程序会自动补建影子。",
                DashboardText.SetupSummary(ok with { ItemCount = 0 }),
                "没有作品时的说明");
            Check(DashboardText.SetupSaved(@"D:\x\config.json").Contains(@"D:\x\config.json", StringComparison.Ordinal), "保存成功文案带路径");
            Check(DashboardText.SetupTip.Contains("不会", StringComparison.Ordinal), "引导页补充说明涵盖只读承诺");
            Equal("保存失败：拒绝访问", DashboardText.SetupSaveFailed("拒绝访问"), "保存失败文案");
            Equal("保存失败：未知原因", DashboardText.SetupSaveFailed(null), "保存失败无原因文案");

            // 路径设置（v1.1.10）：复用向导，但文案必须与首次运行区分，且保存提示要说清“重启生效”。
            Check(
                !string.Equals(DashboardText.SettingsWindowTitle, DashboardText.SetupWindowTitle, StringComparison.Ordinal),
                "路径设置窗口标题与首次运行不同");
            Check(
                !string.Equals(DashboardText.SettingsHeaderTitle, DashboardText.SetupHeaderTitle, StringComparison.Ordinal),
                "路径设置头部标题与首次运行不同");
            Check(
                !string.Equals(DashboardText.SettingsIntro, DashboardText.SetupIntro, StringComparison.Ordinal),
                "路径设置说明与首次运行不同");
            Check(
                !string.Equals(DashboardText.SettingsSaveButton, DashboardText.SetupSaveButton, StringComparison.Ordinal),
                "路径设置保存按钮文案不同");
            Equal("保存", DashboardText.SettingsSaveButton, "路径设置保存按钮");
            Equal("取消", DashboardText.SettingsCancelButton, "路径设置取消按钮");
            Check(
                DashboardText.SettingsSaved(@"D:\x\config.json").Contains("重启", StringComparison.Ordinal),
                "路径设置保存文案说明需重启");
            Check(
                DashboardText.SettingsSaved(@"D:\x\config.json").Contains(@"D:\x\config.json", StringComparison.Ordinal),
                "路径设置保存文案带路径");
            Check(DashboardText.SettingsSavedHint.Contains("重启", StringComparison.Ordinal), "主界面提示重启生效");
            Check(DashboardText.SettingsTip.Contains("同卷", StringComparison.Ordinal), "路径设置提示说明同卷约束");
            Check(
                !string.Equals(DashboardText.SettingsSkipped, DashboardText.SetupSkipped, StringComparison.Ordinal),
                "路径设置取消文案与首次运行不同");
            Equal(DashboardText.SettingsHeaderSubtitle, DashboardText.SetupHeaderSubtitle, "两种模式共用副标题");

            // 换机自愈（v1.1.15）：路径不成立时要不要弹修复、弹窗说什么。
            Check(!SetupProbe.NeedsRepair(ok), "三条路径都合法时不需要修复");
            Check(SetupProbe.NeedsRepair(empty), "路径为空时需要修复");
            Equal("三处路径都可用，不需要修复。", DashboardText.RepairReason(ok), "无需修复时的说明");
            var missingReason = DashboardText.RepairReason(empty);
            Check(missingReason.Contains("Steam 根目录", StringComparison.Ordinal), "修复说明点名失效的路径");
            Check(missingReason.Contains("Steam 路径不能为空", StringComparison.Ordinal) ||
                  missingReason.Contains("路径不能为空", StringComparison.Ordinal), "修复说明引用问题码文案");
            Check(
                !string.Equals(DashboardText.RepairWindowTitle, DashboardText.SettingsWindowTitle, StringComparison.Ordinal) &&
                !string.Equals(DashboardText.RepairWindowTitle, DashboardText.SetupWindowTitle, StringComparison.Ordinal),
                "修复窗口标题与另外两种模式都不同");
            Check(
                !string.Equals(DashboardText.RepairHeaderTitle, DashboardText.SettingsHeaderTitle, StringComparison.Ordinal),
                "修复页头标题与路径设置不同");
            Check(
                !string.Equals(DashboardText.RepairSaveButton, DashboardText.SettingsSaveButton, StringComparison.Ordinal),
                "修复保存按钮文案与路径设置不同");
            Check(
                !string.Equals(DashboardText.RepairSkipped, DashboardText.SettingsSkipped, StringComparison.Ordinal),
                "修复取消文案与路径设置不同");

            // 多库（v1.1.15）：Steam 装了两块盘时，只有与影子同卷的库能建影子。
            var secondLibrary = Path.Combine(root, "lib2");
            CreateContent(secondLibrary, 601);
            File.WriteAllText(
                Path.Combine(steam, "steamapps", "libraryfolders.vdf"),
                "\"libraryfolders\"\n{\n" +
                "  \"0\"\n  {\n    \"path\" \"" + steam.Replace("\\", "\\\\") + "\"\n  }\n" +
                "  \"1\"\n  {\n    \"path\" \"" + secondLibrary.Replace("\\", "\\\\") + "\"\n  }\n}\n");

            var libraries = SetupProbe.ListLibraries(steam, 431960, shadow);
            Equal(2, libraries.Count, "识别出两个 Steam 库");
            Equal(2, libraries[0].ItemCount, "主库统计到 2 张壁纸");
            Check(libraries[0].CanHostShadow, "主库与影子同卷，可建影子");
            Check(libraries[1].HasContentDir, "第二库有工坊内容目录");
            Equal(1, libraries[1].ItemCount, "第二库统计到 1 张壁纸");
            Check(libraries[1].CanHostShadow, "第二库也在同一卷，可建影子");
            Check(
                SetupProbe.ListLibraries(steam, 431960, otherDrive + "\\WallpaperGuard\\shadow").All(l => !l.CanHostShadow),
                "影子换到别的卷后所有库都建不了影子");
            Equal(0, SetupProbe.ListLibraries("  ", 431960, shadow).Count, "空 Steam 路径没有库");
            Check(libraries[1].Path.Contains("lib2", StringComparison.Ordinal), "库路径原样返回");

            var singleSummary = DashboardText.LibrarySummary(new[] { libraries[0] });
            Check(singleSummary.Contains("2 张壁纸", StringComparison.Ordinal), "单库摘要带作品数");
            Check(singleSummary.Contains("可建影子", StringComparison.Ordinal), "单库摘要说明能否建影子");
            var multiSummary = DashboardText.LibrarySummary(libraries);
            Check(multiSummary.Contains("2 个 Steam 库", StringComparison.Ordinal), "多库摘要带库数量");
            Check(multiSummary.Contains("lib2", StringComparison.Ordinal), "多库摘要逐条列出");
            Check(
                DashboardText.LibrarySummary(Array.Empty<SteamLibrary>()).Contains("重新检测", StringComparison.Ordinal),
                "没有库时提示重新检测");
            Equal("数据目录：D:\\wg\\data", DashboardText.DataDirSummary(@"D:\wg\data"), "数据目录摘要");
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP12()
    {
        Section("P12 磁盘余量与影子体检");

        const long gb = 1024L * 1024 * 1024;
        Equal(DiskSpaceLevel.Unknown, DiskSpaceProbe.Level(-1), "负剩余视为未知");
        Equal(DiskSpaceLevel.Critical, DiskSpaceProbe.Level(0), "0 字节是危险");
        Equal(DiskSpaceLevel.Critical, DiskSpaceProbe.Level(DiskSpaceProbe.CriticalThresholdBytes - 1), "不足 2 GB 是危险");
        Equal(DiskSpaceLevel.Low, DiskSpaceProbe.Level(DiskSpaceProbe.CriticalThresholdBytes), "刚好 2 GB 是偏低");
        Equal(DiskSpaceLevel.Low, DiskSpaceProbe.Level(DiskSpaceProbe.LowThresholdBytes - 1), "不足 10 GB 是偏低");
        Equal(DiskSpaceLevel.Normal, DiskSpaceProbe.Level(DiskSpaceProbe.LowThresholdBytes), "刚好 10 GB 算正常");

        Check(DiskSpaceProbe.HasRoom(100 * gb, 10 * gb), "空间充裕时放行");
        Check(!DiskSpaceProbe.HasRoom(10 * gb, 10 * gb), "复制后零余量不放行");
        Check(!DiskSpaceProbe.HasRoom(5 * gb, 10 * gb), "空间不够不放行");
        Check(!DiskSpaceProbe.HasRoom(-1, 0), "未知剩余不放行");
        Check(DiskSpaceProbe.HasRoom(12 * gb + DiskSpaceProbe.CriticalThresholdBytes, 12 * gb), "刚好留 2 GB 余量放行");

        Equal(string.Empty, DiskSpaceProbe.RootOf(null), "空路径没有盘根");
        Equal(string.Empty, DiskSpaceProbe.RootOf("  "), "空白路径没有盘根");
        Check(DiskSpaceProbe.Check(null) == null, "空路径探测返回 null");
        Check(DiskSpaceProbe.Check("") == null, "空白路径探测返回 null");

        var root = NewTemp();
        try
        {
            var driveRoot = DiskSpaceProbe.RootOf(root);
            Check(driveRoot.Length > 0, "临时目录能解析出盘根");
            var disk = DiskSpaceProbe.Check(Path.Combine(root, "不存在的子目录"));
            Check(disk != null, "未创建的目录也能探测所在卷");
            Check(disk!.TotalBytes > 0, "探测到卷总容量");
            Check(disk.FreeBytes >= 0, "探测到卷剩余容量");
            Equal(driveRoot, DiskSpaceProbe.RootOf(Path.Combine(root, "不存在的子目录")), "探测结果带盘根");

            var steam = Path.Combine(root, "steam");
            var shadow = Path.Combine(root, "shadow");
            var backup = Path.Combine(root, "backup");
            Directory.CreateDirectory(Path.Combine(steam, "steamapps", "workshop"));
            var config = new AppConfig
            {
                SteamPath = steam,
                ShadowRoot = shadow,
                BackupRoot = backup,
                UpdateRefreshDelaySeconds = 1
            };
            config.Normalize();
            var log = new Logger(Path.Combine(root, "logs"));
            var store = new ShadowStore(config, log);

            var contentA = CreateContent(steam, 701);
            var contentB = CreateContent(steam, 702);
            Check(store.Build(701, contentA, "1", CancellationToken.None).Success, "影子 A 建立");
            Check(store.Build(702, contentB, "2", CancellationToken.None).Success, "影子 B 建立");

            var health = store.InspectHealth();
            Equal(2, health.Indexed, "体检覆盖两张影子");
            Equal(2, health.Healthy, "两张都与索引一致");
            Equal(0, health.Problems, "没有问题影子");
            Check(health.Clean, "体检通过");

            // 索引说两个文件，磁盘上少一个：算“与索引不符”，不能算通过。
            File.Delete(Path.Combine(store.ShadowItemPath(701), "wallpaper.png"));
            var mismatched = store.InspectHealth();
            Equal(1, mismatched.Mismatched, "少文件的影子被标为不符");
            Equal(1, mismatched.Healthy, "另一张仍然通过");
            Check(!mismatched.Clean, "有不符时体检不通过");

            // 目录在、索引里没有：上次 index.json 写入中断的样子。
            Directory.CreateDirectory(Path.Combine(shadow, "999"));
            var untracked = store.InspectHealth();
            Equal(1, untracked.Untracked, "索引外的目录被标为无记录");
            Equal(2, untracked.Indexed, "无记录目录不计入索引张数");

            // 索引有、目录没了：不能静默丢掉。
            Directory.Delete(store.ShadowItemPath(702), true);
            var missing = store.InspectHealth();
            Equal(1, missing.Missing, "索引里的目录缺失被标出");

            // v1.2.0 自愈：不符且内容目录还在 → 按当前内容重建，重建后体检回到一致。
            var repairIds = new List<uint>();
            var collected = store.InspectHealth(CancellationToken.None, repairIds);
            Equal(1, collected.Mismatched, "自愈前仍有一张不符");
            Equal(1, repairIds.Count, "体检把不符的影子 id 收集出来");
            Check(repairIds[0] == 701, "收集到的是少文件的那张");
            var repair = store.RepairMismatchedShadows(repairIds, id => id == 701 ? contentA : null, _ => "1");
            Equal(1, repair.Repaired, "内容还在时按当前内容重建");
            Equal(0, repair.SkippedNoContent, "内容还在不算跳过");
            Equal(0, repair.Failed, "自愈没有失败");
            Equal(0, store.InspectHealth().Mismatched, "自愈后不再有不符");
            Equal(2, store.GetEntry(701)!.FileCount, "自愈把索引文件数写成实测值");

            // 内容目录读不到（作品真没了 / 库离线）：一张都不重建，影子与索引原样保留。
            File.Delete(Path.Combine(store.ShadowItemPath(701), "wallpaper.png"));
            var skipIds = new List<uint>();
            store.InspectHealth(CancellationToken.None, skipIds);
            var skipped = store.RepairMismatchedShadows(skipIds, _ => null, _ => null);
            Equal(1, skipped.SkippedNoContent, "内容目录不存在时跳过");
            Equal(0, skipped.Repaired, "内容目录不存在时一张都不重建");
            Equal(1, store.InspectHealth().Mismatched, "跳过之后仍然告警");
            Check(File.Exists(Path.Combine(store.ShadowItemPath(701), "project.json")), "跳过时影子原样保留");

            // 复原 701，后面的备份场景按完整影子跑。
            Check(store.Build(701, contentA, "1", CancellationToken.None).Success, "复原 701 影子");

            // 空间不足时绝不复制，也绝不删影子。
            var noSpaceProbe = new Func<string, DiskSpace?>(_ => new DiskSpace(driveRoot, 1, 1000, DiskSpaceLevel.Critical));
            var outcome = store.Backup(701, Path.Combine(root, "backup2"), out var destPath, out var error, forceCopy: true, probe: noSpaceProbe);
            Equal(BackupOutcome.NotEnoughSpace, outcome, "空间不足返回 NotEnoughSpace");
            Check(error != null && error.Contains("剩余空间不足", StringComparison.Ordinal), "空间不足错误说明原因");
            Check(Directory.Exists(store.ShadowItemPath(701)), "空间不足时影子保留");
            Check(!Directory.Exists(destPath), "空间不足时没有产生备份目录");

            // 读不到磁盘（网络盘/未就绪）时不能阻断备份：退回原流程。
            var unknownProbe = new Func<string, DiskSpace?>(_ => null);
            var copied = store.Backup(701, Path.Combine(root, "backup3"), out var copiedPath, out _, forceCopy: true, probe: unknownProbe);
            Equal(BackupOutcome.Copied, copied, "读不到磁盘时仍可复制备份");
            Check(Directory.Exists(copiedPath), "复制备份落到目标目录");

            // 文案（P8 约定：所有面向用户的字符串都在 DashboardText）。
            Equal("未知", DashboardText.DiskSummary(null), "没有磁盘信息时摘要为未知");
            Equal("未知", DashboardText.DiskSummary(new DiskSpace(driveRoot, 0, 0, DiskSpaceLevel.Unknown)), "未知级别摘要为未知");
            Equal("剩余 60 GB", DashboardText.DiskSummary(new DiskSpace(@"D:\", 60 * gb, 931 * gb, DiskSpaceLevel.Normal)), "磁盘摘要显示剩余");
            Check(DashboardText.DiskDetail(new DiskSpace(@"D:\", 60 * gb, 120 * gb, DiskSpaceLevel.Normal)).Contains("已用 50%", StringComparison.Ordinal), "磁盘明细带已用百分比");
            Equal(string.Empty, DashboardText.DiskWarning(new DiskSpace(@"D:\", 100 * gb, 200 * gb, DiskSpaceLevel.Normal)), "空间正常不告警");
            Equal(string.Empty, DashboardText.DiskWarning(null), "读不到磁盘不告警");
            Check(DashboardText.DiskWarning(new DiskSpace(@"D:\", 5 * gb, 200 * gb, DiskSpaceLevel.Low)).Contains("可能失败", StringComparison.Ordinal), "偏低时提示可能失败");
            Check(DashboardText.DiskWarning(new DiskSpace(@"D:\", 1 * gb, 200 * gb, DiskSpaceLevel.Critical)).Contains("拦下", StringComparison.Ordinal), "危险时说明会拦下备份");

            Equal(string.Empty, DashboardText.ShadowHealthSummary(null), "没有体检结果不占行");
            Equal(string.Empty, DashboardText.ShadowHealthSummary(new ShadowHealth(0, 0, 0, 0, 0)), "没有影子不占行");
            Equal("影子 3 张与索引一致", DashboardText.ShadowHealthSummary(new ShadowHealth(3, 3, 0, 0, 0)), "健康摘要");
            Equal("影子 3 张，2 张对不上索引", DashboardText.ShadowHealthSummary(new ShadowHealth(3, 1, 1, 0, 1)), "异常摘要统计问题张数");
            Check(DashboardText.ShadowHealthDetail(new ShadowHealth(3, 1, 1, 1, 0)).Contains("目录缺失 1", StringComparison.Ordinal), "明细列出缺失张数");
            Equal("还没有影子", DashboardText.ShadowHealthDetail(new ShadowHealth(0, 0, 0, 0, 0)), "空索引明细");
            Equal("影子体检尚未运行", DashboardText.ShadowHealthDetail(null), "未体检明细");
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static void RunP13()
    {
        Section("P13 清理旧备份（回收站）");

        // ---- 文案 ----
        Check(DashboardText.CleanupWindowTitle.Length > 0, "清理窗口有标题");
        Check(DashboardText.CleanupIntro.Contains("回收站", StringComparison.Ordinal), "说明里强调回收站");
        Check(DashboardText.CleanupIntro.Contains("影子", StringComparison.Ordinal), "说明里说清不动影子");
        Check(DashboardText.CleanupIntro.Contains("实测", StringComparison.Ordinal), "说明里讲清删除前后都会实测回收站");
        Check(
            !string.Equals(DashboardText.SettingsWindowTitle, DashboardText.CleanupWindowTitle, StringComparison.Ordinal),
            "清理窗口标题与路径设置不同");
        Equal("备份目录里还没有可清理的备份", DashboardText.CleanupSummary(0, 0), "空列表文案");
        Equal("共 3 张 · 1.5 KB", DashboardText.CleanupSummary(3, 1536), "列表计数带上占用");
        Equal("未选择任何备份", DashboardText.CleanupSelection(0, 0), "未选择文案");
        Equal("已选 2 张 · 2 KB", DashboardText.CleanupSelection(2, 2048), "勾选计数带上占用");
        Check(DashboardText.CleanupConfirm(2, 2048).Contains("回收站", StringComparison.Ordinal), "确认框说明去向");
        Check(DashboardText.CleanupConfirm(2, 2048).Contains("还原", StringComparison.Ordinal), "确认框说明可还原");

        var dry = new CleanupResult(3, new uint[] { 1, 2 }, Array.Empty<uint>(), Array.Empty<uint>(), 2048, false, true, null);
        Equal("演练中：2 张备份（2 KB）没有实际删除。", DashboardText.CleanupResultText(dry), "演练结果文案");

        var done = new CleanupResult(2, new uint[] { 1, 2 }, Array.Empty<uint>(), Array.Empty<uint>(), 2048, false, false, null);
        Equal("已把 2 张备份（2 KB）移入回收站。", DashboardText.CleanupResultText(done), "成功结果文案");

        var partial = new CleanupResult(3, new uint[] { 1 }, Array.Empty<uint>(), new uint[] { 2 }, 1024, false, false, null);
        Check(DashboardText.CleanupResultText(partial).Contains("没清理成功", StringComparison.Ordinal), "部分失败要说清");
        Check(done.Ok, "全部成功的 Ok 为真");
        Check(!partial.Ok, "有失败时 Ok 为假");

        var aborted = new CleanupResult(2, Array.Empty<uint>(), Array.Empty<uint>(), new uint[] { 1, 2 }, 0, true, false, "已取消");
        Equal("已取消，没有清理任何备份。", DashboardText.CleanupResultText(aborted), "取消文案");
        Check(!aborted.Ok, "取消时 Ok 为假");

        var root = NewTemp();
        try
        {
            var backup = Path.Combine(root, "backup");
            Directory.CreateDirectory(backup);

            // 101：两个文件；102：一个文件；非数字目录、临时目录、普通文件都不算备份。
            var b101 = Path.Combine(backup, "101");
            Directory.CreateDirectory(b101);
            File.WriteAllText(Path.Combine(b101, "wallpaper.png"), "v1-101");
            File.WriteAllText(Path.Combine(b101, "project.json"), "{\"title\":\"item 101\"}");
            var b102 = Path.Combine(backup, "102");
            Directory.CreateDirectory(b102);
            File.WriteAllText(Path.Combine(b102, "wallpaper.png"), "v1-102");
            Directory.CreateDirectory(Path.Combine(backup, ".103.copying-abc"));
            Directory.CreateDirectory(Path.Combine(backup, "notanid"));
            File.WriteAllText(Path.Combine(backup, "readme.txt"), "x");

            Directory.SetLastWriteTimeUtc(b101, new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            Directory.SetLastWriteTimeUtc(b102, new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc));

            var items = BackupCleaner.List(backup);
            Equal(2, items.Count, "只把数字目录算作备份");
            Equal(102u, items[0].Id, "列表按最后修改时间倒序");
            Equal(1, items[0].Files, "102 的文件数");
            Equal(2, items[1].Files, "101 的文件数");
            Check(items[1].Bytes > 0, "测到字节数");
            Equal(0, BackupCleaner.List(Path.Combine(root, "missing")).Count, "目录不存在返回空列表");

            // 回收站读不到（被组策略关掉等）：一张都不许删，这是 v1.1.13 的数据安全保险。
            var blind = new ShellRecycler(_ => null);
            var blindResult = blind.Recycle(new[] { b101, b102 });
            Check(!blindResult.Ok, "读不到回收站时不算成功");
            Check(Directory.Exists(b101) && Directory.Exists(b102), "读不到回收站时一张都不删");
            Check(blindResult.Error.Contains("回收站", StringComparison.Ordinal), "读不到回收站时说明原因");

            // 删除后的实测判定（纯函数，不会真的删任何东西）：
            // 条目数必须严格变多才算真的进了回收站。
            var binBefore = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase) { [@"C:\"] = 10, [@"D:\"] = 20 };
            Check(
                ShellRecycler.VolumesWithoutGrowth(binBefore, volume => volume == @"C:\" ? 11 : 21).Count == 0,
                "条目增加时通过实测");
            Check(
                ShellRecycler.VolumesWithoutGrowth(binBefore, volume => volume == @"C:\" ? 10 : 21).Single() == @"C:\",
                "只有没增加的那个卷被点名");
            Check(ShellRecycler.VolumesWithoutGrowth(binBefore, _ => 9).Count == 2, "条目变少也算没进回收站");
            Check(ShellRecycler.VolumesWithoutGrowth(binBefore, _ => null).Count == 2, "读不到同样算没进回收站");

            // 演练：列出但绝不删。
            var dryRun = BackupCleaner.Recycle(backup, new uint[] { 101, 102 }, new FakeRecycler(), dryRun: true);
            Check(dryRun.DryRun, "演练模式被标出");
            Equal(2, dryRun.Recycled.Count, "演练列出将清理的张数");
            Check(Directory.Exists(b101) && Directory.Exists(b102), "演练没有删掉任何目录");

            // 请求了不存在的 id：跳过，不算失败。
            var skippedOnly = BackupCleaner.Recycle(backup, new uint[] { 999 }, new FakeRecycler());
            Equal(1, skippedOnly.Skipped.Count, "不存在的备份被跳过");
            Equal(0, skippedOnly.Failed.Count, "跳过不算失败");
            Check(skippedOnly.Ok, "只跳过时整体算成功");

            // 回收站失败：目录原样保留，用户数据不能丢。
            var failing = new FakeRecycler { FailWith = "回收站不可用" };
            var failed = BackupCleaner.Recycle(backup, new uint[] { 101, 102 }, failing);
            Check(!failed.Ok, "回收站失败时不算成功");
            Equal(2, failed.Failed.Count, "失败张数正确");
            Equal("回收站不可用", failed.Error, "保留失败原因");
            Check(Directory.Exists(b101) && Directory.Exists(b102), "回收站失败时备份原样保留");

            // 真正清理：假回收站只记录路径并删除，用来模拟成功路径。
            var recycler = new FakeRecycler();
            var ok = BackupCleaner.Recycle(backup, new uint[] { 101 }, recycler);
            Equal(1, ok.Recycled.Count, "成功清理一张");
            Equal(0, ok.Failed.Count, "成功时没有失败");
            Equal(1, recycler.Paths.Count, "回收站只收到选中的一张");
            Equal(Path.Combine(Path.GetFullPath(backup), "101"), recycler.Paths[0], "传来的路径是备份根下的真实目录");
            Check(!Directory.Exists(b101), "清理后目录消失");
            Check(Directory.Exists(b102), "没选中的备份不受影响");

            // 引擎层：容量快照跟着刷新。
            var steam = Path.Combine(root, "steam");
            Directory.CreateDirectory(Path.Combine(steam, "steamapps", "workshop"));
            var config = new AppConfig
            {
                SteamPath = steam,
                ShadowRoot = Path.Combine(root, "shadow"),
                BackupRoot = backup,
                UpdateRefreshDelaySeconds = 1
            };
            config.Normalize();
            var log = new Logger(Path.Combine(root, "logs"));
            var engineRecycler = new FakeRecycler();
            var engine = new GuardEngine(
                config,
                log,
                new TestNotifier(),
                Path.Combine(root, "state.json"),
                recycler: engineRecycler);

            Equal(1, engine.ListBackups().Count, "引擎能列出剩余备份");
            var engineResult = engine.CleanupBackupsAsync(new uint[] { 102 }).GetAwaiter().GetResult();
            Equal(1, engineResult.Recycled.Count, "引擎清理一张");
            Check(engineResult.Ok, "引擎清理成功");
            Equal(0, engine.ListBackups().Count, "清理后列表为空");
            var usage = engine.Status.BackupUsage;
            Check(usage != null, "清理后状态带容量快照");
            Equal(0, usage!.Items, "容量快照跟着归零");
        }
        finally
        {
            Cleanup(root);
        }
    }

    /// <summary>假的回收站：默认记下路径并删掉，用来在自检里验证成功路径。</summary>
    private sealed class FakeRecycler : IRecycler
    {
        public List<string> Paths { get; } = new();

        public string? FailWith { get; init; }

        public RecycleResult Recycle(IReadOnlyList<string> paths)
        {
            if (FailWith != null)
                return new RecycleResult(false, false, FailWith);

            foreach (var path in paths)
            {
                Paths.Add(path);
                if (Directory.Exists(path))
                    Directory.Delete(path, true);
            }

            return new RecycleResult(true, false, string.Empty);
        }
    }

    private static bool WaitUntil(Func<bool> predicate, int timeoutMs)
    {
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < timeoutMs)
        {
            if (predicate())
                return true;
            Thread.Sleep(50);
        }

        return predicate();
    }

    /// <summary>写 libraryfolders.vdf：Steam 多库时用它列出所有库里有哪些盘（v1.1.23 自动对账回归用）。</summary>
    private static void WriteLibraries(string steam, params string[] libraries)
    {
        var lines = new List<string> { "\"libraryfolders\"", "{" };
        for (var i = 0; i < libraries.Length; i++)
        {
            lines.Add("  \"" + i + "\"");
            lines.Add("  {");
            lines.Add("    \"path\" \"" + libraries[i].Replace("\\", "\\\\") + "\"");
            lines.Add("  }");
        }

        lines.Add("}");
        Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        File.WriteAllText(Path.Combine(steam, "steamapps", "libraryfolders.vdf"), string.Join("\n", lines));
    }

    private static void WriteAcf(string steam, IEnumerable<uint> ids)
    {
        var contentRoot = Path.Combine(steam, "steamapps", "workshop");
        Directory.CreateDirectory(contentRoot);
        var lines = new List<string>
        {
            "\"AppWorkshop\"",
            "{",
            "  \"appid\" \"431960\"",
            "  \"WorkshopItemsInstalled\"",
            "  {"
        };

        foreach (var id in ids)
        {
            lines.Add("    \"" + id + "\" { \"size\" \"100\" \"timeupdated\" \"" + id + "\" }");
        }

        lines.Add("  }");
        lines.Add("}");
        File.WriteAllText(Path.Combine(contentRoot, "appworkshop_431960.acf"), string.Join("\n", lines));
    }

    private static string CreateContent(string steam, uint id)
    {
        var dir = Path.Combine(steam, "steamapps", "workshop", "content", "431960", id.ToString());
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "project.json"), "{\"title\":\"item " + id + "\"}");
        File.WriteAllText(Path.Combine(dir, "wallpaper.png"), "v1-" + id);
        return dir;
    }

    private sealed class TestNotifier : INotifier
    {
        public List<string> Messages { get; } = new();

        public void Notify(NotificationLevel level, string title, string message)
        {
            Messages.Add($"{level}: {title}: {message}");
        }
    }

    /// <summary>
    /// v1.1.27：卸载收尾清理。断言两件事——该删的（影子目录、配置日志）真的删了，
    /// 不该碰的（备份目录、别人的目录、危险根）一个字节都没动。
    /// </summary>
    private static void RunP18()
    {
        Section("P18 卸载收尾清理（v1.1.27）");

        var root = Path.Combine(Path.GetTempPath(), "wg-p18-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        try
        {
            // ---- 归属判据：与 ShadowStore 认领时用的是同一套 ----
            var marked = Path.Combine(root, "marked");
            Directory.CreateDirectory(marked);
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(marked), "test");
            Check(UninstallCleanup.IsOwnShadowRoot(marked), "有归属标记 → 认作影子根");

            var legacy = Path.Combine(root, "legacy");
            Directory.CreateDirectory(legacy);
            File.WriteAllText(Path.Combine(legacy, "index.json"), "{}");
            Check(UninstallCleanup.IsOwnShadowRoot(legacy), "老版本影子根（index.json）→ 仍然认领");

            var foreign = Path.Combine(root, "foreign");
            Directory.CreateDirectory(foreign);
            File.WriteAllText(Path.Combine(foreign, "我的笔记.txt"), "别删我");
            Check(!UninstallCleanup.IsOwnShadowRoot(foreign), "别人的目录（无标记、无 index.json）→ 不认领");

            // 端到端演练里实测到的事故：用户目录里恰好有一个数字命名的子文件夹（2024、999999……），
            // 老的判据（LooksLikeLegacyShadowRoot：任意 uint 名子目录即认领）会把它当影子根整目录删掉。
            // 认领可以宽（漏认的代价是多重一张影子），删除必须严（删错的代价是用户数据）。
            var numericChild = Path.Combine(root, "user-folder-with-number");
            Directory.CreateDirectory(Path.Combine(numericChild, "2024"));
            File.WriteAllText(Path.Combine(numericChild, "2024", "我的照片说明.txt"), "别删我");
            File.WriteAllText(Path.Combine(numericChild, "简历.docx"), "别删我");
            Check(!UninstallCleanup.IsOwnShadowRoot(numericChild),
                "用户目录里只有数字命名的子文件夹（无标记、无 index.json）→ 不认领，不删");

            // ---- 正常一次：影子删掉、配置日志删掉、备份原封不动 ----
            var case1 = Path.Combine(root, "case1");
            var data = Path.Combine(case1, "data");
            var shadow = Path.Combine(case1, "shadow");
            var backup = Path.Combine(case1, "backup");
            var configPath = Path.Combine(data, "config.json");
            Directory.CreateDirectory(data);
            Directory.CreateDirectory(shadow);
            Directory.CreateDirectory(Path.Combine(shadow, "123456"));
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(shadow), "test");
            File.WriteAllText(Path.Combine(shadow, "123456", "project.json"), "{}");
            Directory.CreateDirectory(Path.Combine(backup, "999999"));
            File.WriteAllText(Path.Combine(backup, "999999", "keep.bin"), "backup-bytes");
            File.WriteAllText(configPath,
                "{\"ShadowRoot\":\"" + shadow.Replace("\\", "\\\\") + "\",\"BackupRoot\":\"" +
                backup.Replace("\\", "\\\\") + "\"}");
            File.WriteAllText(Path.Combine(data, "state.json"), "{}");

            var report = UninstallCleanup.Run(data, configPath);
            Check(report.ShadowRemoved, "影子目录被删除");
            Check(!Directory.Exists(shadow), "影子目录确实不在盘上");
            Check(report.DataRemoved, "配置与日志目录被删除");
            Check(!Directory.Exists(data), "配置与日志目录确实不在盘上");
            Check(!report.Failed, "正常清理不报失败");
            Check(Directory.Exists(Path.Combine(backup, "999999")) &&
                  File.ReadAllText(Path.Combine(backup, "999999", "keep.bin")) == "backup-bytes",
                "备份目录与备份内容一个字节都没动");
            Check(report.Lines.Any(l => l.Contains("备份目录保留未动")), "报告里点名备份目录保留未动");

            // ---- 影子根判不出归属：不删，用户文件留着 ----
            var case2 = Path.Combine(root, "case2");
            var data2 = Path.Combine(case2, "data");
            var mine = Path.Combine(case2, "mine");
            Directory.CreateDirectory(data2);
            Directory.CreateDirectory(mine);
            File.WriteAllText(Path.Combine(mine, "photos.txt"), "用户自己的文件");
            var config2 = Path.Combine(data2, "config.json");
            File.WriteAllText(config2, "{\"ShadowRoot\":\"" + mine.Replace("\\", "\\\\") + "\"}");

            var report2 = UninstallCleanup.Run(data2, config2);
            Check(!report2.ShadowRemoved, "陌生目录不删");
            Check(File.Exists(Path.Combine(mine, "photos.txt")), "陌生目录里的文件原样保留");
            Check(report2.Lines.Any(l => l.Contains("没有本程序的归属标记")), "报告里说明为什么没删");

            // ---- 没有配置文件：不猜、不删、不崩 ----
            var case3 = Path.Combine(root, "case3");
            var data3 = Path.Combine(case3, "data");
            Directory.CreateDirectory(data3);
            var report3 = UninstallCleanup.Run(data3, Path.Combine(case3, "nope.json"));
            Check(!report3.ShadowRemoved, "没有配置时不删任何影子目录");
            Check(report3.Lines.Any(l => l.Contains("没有找到配置文件")), "报告里说明缺配置");

            // ---- --keep-data：配置日志留着（影子照删）----
            // 注意：配置里必须显式写影子根。写 "{}" 会让 ShadowRoot 退回 AppConfig 的生产默认值
            // D:\WallpaperGuard\shadow，于是这条用例会把本机真实的影子根整根删掉（2026-12-12 实测：
            // 每跑一次 --phase all 就丢一次 1120 张影子，运行中的实例再花 15 秒重建）。
            var case4 = Path.Combine(root, "case4");
            var data4 = Path.Combine(case4, "data");
            var shadow4 = Path.Combine(case4, "shadow");
            Directory.CreateDirectory(data4);
            Directory.CreateDirectory(Path.Combine(shadow4, "246810"));
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(shadow4), "test");
            File.WriteAllText(Path.Combine(shadow4, "index.json"), "{}");
            var config4 = Path.Combine(data4, "config.json");
            File.WriteAllText(config4, "{\"ShadowRoot\":\"" + shadow4.Replace("\\", "\\\\") + "\"}");
            var report4 = UninstallCleanup.Run(data4, config4, true);
            Check(Directory.Exists(data4) && !report4.DataRemoved, "--keep-data 保留配置与日志");
            Check(report4.Lines.Any(l => l.Contains("--keep-data")), "报告里点名按 --keep-data 保留");
            Check(report4.ShadowRemoved && !Directory.Exists(shadow4), "--keep-data 不保护影子：沙箱里的影子照删");

            // ---- 配置里没有影子目录字段：绝不按出厂默认路径去删 ----
            // 2026-12-12 的事故就是这样：某条用例写了 "{}"，反序列化后 ShadowRoot 是
            // D:\WallpaperGuard\shadow（AppConfig 的生产默认值），卸载清理照着它把本机 1120 张
            // 真实影子整根删了。删除只认配置里显式写下的路径。
            var case4b = Path.Combine(root, "case4b");
            var data4b = Path.Combine(case4b, "data");
            Directory.CreateDirectory(data4b);
            var config4b = Path.Combine(data4b, "config.json");
            File.WriteAllText(config4b, "{}");
            var report4b = UninstallCleanup.Run(data4b, config4b, true);
            Check(!report4b.ShadowRemoved, "配置里没写影子目录：不按默认路径删");
            Check(report4b.Lines.Any(l => l.Contains("没有影子目录字段")), "报告里说明为什么不删影子");

            // ---- 坏配置：不崩，且不按默认路径去删 ----
            var case5 = Path.Combine(root, "case5");
            var data5 = Path.Combine(case5, "data");
            Directory.CreateDirectory(data5);
            var config5 = Path.Combine(data5, "config.json");
            File.WriteAllText(config5, "{ 这不是 json");
            var report5 = UninstallCleanup.Run(data5, config5);
            Check(!report5.ShadowRemoved, "配置解析失败时不删影子目录");
            Check(report5.Lines.Any(l => l.Contains("无法解析")), "报告里说明配置解析失败");

            // ---- v1.1.27 事故防护：数据目录不属于这份安装 → 一个影子都不许删 ----
            // 现场：演练用的外来安装（D:\WallpaperGuard\e2e-*\app）跑卸载时没有 data 子目录，
            // 主程序按 AppConfig.DataDir 退回 %APPDATA%\WallpaperGuard，读到真实配置里的
            // ShadowRoot=D:\WallpaperGuard\shadow，把 1090 张影子整根删了。判据本身安全还不够——
            // 必须在「这个数据目录不是这次被卸载那份安装的」时候，连影子都不碰。
            var case6 = Path.Combine(root, "case6");
            var shared = Path.Combine(case6, "shared-data");   // 冒充 %APPDATA%\WallpaperGuard
            var foreignApp = Path.Combine(case6, "app");       // 冒充 e2e-*\app
            var homeApp = Path.Combine(case6, "home-app");     // 冒充本机登记的那份安装
            var sharedShadow = Path.Combine(case6, "shadow");
            Directory.CreateDirectory(shared);
            Directory.CreateDirectory(foreignApp);
            Directory.CreateDirectory(homeApp);
            Directory.CreateDirectory(Path.Combine(sharedShadow, "123456"));
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(sharedShadow), "test");
            File.WriteAllText(Path.Combine(sharedShadow, "index.json"), "{}");
            File.WriteAllText(Path.Combine(sharedShadow, "123456", "project.json"), "{}");
            var sharedConfig = Path.Combine(shared, "config.json");
            File.WriteAllText(sharedConfig, "{\"ShadowRoot\":\"" + sharedShadow.Replace("\\", "\\\\") + "\"}");

            // 本机登记的是 homeApp，但这次卸载的是 foreignApp：共享数据目录属于 homeApp，不能动。
            // 开机自启动同样指向 homeApp（真实机器上就是这个状态：自启动项只有本程序自己会改）。
            // 自启动项的形态是命令行，且指向的 exe 必须真实存在——造一个占位 exe 让判据走通。
            File.WriteAllText(Path.Combine(homeApp, "WallpaperGuard.exe"), "stub");
            var homeCommand = "\"" + Path.Combine(homeApp, "WallpaperGuard.exe") + "\" --minimized";
            UninstallCleanup.RegisteredInstallDirProbe = () => homeApp;
            UninstallCleanup.AutoStartInstallDirProbe = () => homeCommand;
            try
            {
                var foreignReport = UninstallCleanup.Run(shared, sharedConfig, false, foreignApp);
                Check(!foreignReport.ShadowRemoved, "外来安装 + 共享数据目录：影子目录不删");
                Check(Directory.Exists(Path.Combine(sharedShadow, "123456")), "外来安装：影子子目录原样在盘上");
                Check(File.Exists(Path.Combine(sharedShadow, "index.json")), "外来安装：index.json 原样保留");
                Check(foreignReport.Lines.Any(l => l.Contains("不是这份安装")), "报告里说明为什么不删影子");
                Check(Directory.Exists(shared), "外来安装：共享配置日志目录也不删");
                Check(foreignReport.Lines.Any(l => l.Contains("属于另一份")), "配置目录同样给出原因");

                // 反过来：这次卸载的正是本机登记的那份安装 → 照常删。
                var homeReport = UninstallCleanup.Run(shared, sharedConfig, false, homeApp);
                Check(homeReport.ShadowRemoved, "本机登记的那份安装：共享数据目录的影子照常删除");
                Check(!Directory.Exists(sharedShadow), "本机登记的那份安装：影子目录确实删除");
                Check(homeReport.DataRemoved, "本机登记的那份安装：配置日志目录照常删除");
                Check(!Directory.Exists(shared), "本机登记的那份安装：配置日志目录确实删除");
            }
            finally
            {
                UninstallCleanup.RegisteredInstallDirProbe = null;
                UninstallCleanup.AutoStartInstallDirProbe = null;
            }

            // ---- 事故复刻：登记项被演练安装覆盖，但自启动还指向原安装 → 依旧不许删 ----
            // 2026-12-07 那次就是「登记项被外来安装写成了自己」，只查登记不足以拦住。
            Directory.CreateDirectory(Path.Combine(sharedShadow, "888888"));
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(sharedShadow), "test");
            File.WriteAllText(Path.Combine(sharedShadow, "index.json"), "{}");
            Directory.CreateDirectory(shared);
            // 上一段用例把共享配置目录整个删了，这里得把配置写回去，否则「跳过」的原因会变成「没有读到配置」。
            File.WriteAllText(sharedConfig, "{\"ShadowRoot\":\"" + sharedShadow.Replace("\\", "\\\\") + "\"}");
            UninstallCleanup.RegisteredInstallDirProbe = () => foreignApp; // 登记项已被覆盖成外来安装
            UninstallCleanup.AutoStartInstallDirProbe = () => homeCommand;  // 自启动仍是本机那份
            try
            {
                var covered = UninstallCleanup.Run(shared, sharedConfig, false, foreignApp);
                Check(!covered.ShadowRemoved, "登记项被覆盖但自启动指向别处：影子目录不删（事故复刻）");
                Check(Directory.Exists(Path.Combine(sharedShadow, "888888")), "事故复刻：影子子目录原样在盘上");
                Check(covered.Lines.Any(l => l.Contains("不是本机开机自启动的那份")), "报告点名自启动指向别处");
                Check(!covered.DataRemoved, "事故复刻：共享配置日志目录也不删");
            }
            finally
            {
                UninstallCleanup.RegisteredInstallDirProbe = null;
                UninstallCleanup.AutoStartInstallDirProbe = null;
            }

            // ---- 便携安装：数据目录就在安装目录下面 → 与登记无关，照旧删 ----
            var portableApp = Path.Combine(case6, "portable-app");
            var portableData = Path.Combine(portableApp, "data");
            var portableShadow = Path.Combine(case6, "portable-shadow");
            Directory.CreateDirectory(portableData);
            Directory.CreateDirectory(Path.Combine(portableShadow, "654321"));
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(portableShadow), "test");
            File.WriteAllText(Path.Combine(portableShadow, "index.json"), "{}");
            var portableConfig = Path.Combine(portableData, "config.json");
            File.WriteAllText(portableConfig, "{\"ShadowRoot\":\"" + portableShadow.Replace("\\", "\\\\") + "\"}");
            UninstallCleanup.RegisteredInstallDirProbe = () => Path.Combine(case6, "somewhere-else");
            try
            {
                var portableReport = UninstallCleanup.Run(portableData, portableConfig, false, portableApp);
                Check(portableReport.ShadowRemoved, "便携安装：data 目录在安装目录里，影子照常删除");
                Check(!Directory.Exists(portableShadow), "便携安装：影子目录确实删除");
                Check(portableReport.DataRemoved, "便携安装：data 目录照常删除");
            }
            finally
            {
                UninstallCleanup.RegisteredInstallDirProbe = null;
            }

            // ---- 没有 --install-dir 线索（正常启动链）→ 保持旧行为，照常删 ----
            Directory.CreateDirectory(Path.Combine(sharedShadow, "777777"));
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(sharedShadow), "test");
            File.WriteAllText(Path.Combine(sharedShadow, "index.json"), "{}");
            var legacyReport = UninstallCleanup.Run(shared, sharedConfig, false, (string?)null);
            Check(legacyReport.ShadowRemoved, "没有安装目录线索：按旧行为照常删影子");
            Check(!Directory.Exists(sharedShadow), "没有安装目录线索：影子目录确实删除");
        }
        finally
        {
            try
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, true);
            }
            catch
            {
                // 清理测试沙箱失败不算失败项。
            }
        }
    }

    /// <summary>阶段二 #2/#3：命令行解析只做纯计算，直接用 args 数组断言。</summary>
    private static void RunP14()
    {
        Section("P14 命令行参数（阶段二 #2/#3）");

        const string sample = "路径带空格 config.json";
        var options = WallpaperGuard.App.CommandLineOptions.Parse(
            new[] { "--config", sample, "--log-dir", sample + ".logs", "--state", sample + ".state",
                    "--smoke-ms", "1500", "--dpi-override", "144" },
            out var errors, out var warnings);
        Equal(0, errors.Count, "合法参数无错误");
        Equal(0, warnings.Count, "合法参数无警告");
        // 显式写 string? 是给编译器看的：这三个属性是 string?，泛型推断成 string 会报可空警告（门禁要 0 警告）。
        Equal<string?>(PathUtil.Normalize(sample), options.ConfigPath, "--config 已归一化为绝对路径");
        Equal<string?>(PathUtil.Normalize(sample + ".logs"), options.LogDirectory, "--log-dir 已归一化");
        Equal<string?>(PathUtil.Normalize(sample + ".state"), options.StatePath, "--state 已归一化");
        Equal(1500, options.SmokeMilliseconds, "--smoke-ms 生效");
        Equal(144, options.DpiOverride, "--dpi-override 生效");

        Equal<string?>(Path.Combine(PathUtil.Normalize(sample + ".logs"), "state.json"),
            WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--log-dir", sample + ".logs" }, out var e2, out _).StatePath,
            "只给 --log-dir 时 state 落在日志目录");
        Equal(0, e2.Count, "--log-dir 单独使用无错误");

        // 缺值 / 空串 / 非整数：必须报错，绝不带着默认值继续跑（--smoke-ms 写错会让脚本一直挂着）。
        foreach (var (args, name) in new (string[], string)[]
                 {
                     (new[] { "--config" }, "--config 缺值"),
                     (new[] { "--cleanup-report" }, "--cleanup-report 缺值（表驱动）"),
                     (new[] { "--log-dir" }, "--log-dir 缺值"),
                     (new[] { "--state" }, "--state 缺值"),
                     (new[] { "--data-dir" }, "--data-dir 缺值"),
                     (new[] { "--smoke-ms" }, "--smoke-ms 缺值"),
                     (new[] { "--dpi-override" }, "--dpi-override 缺值"),
                     (new[] { "--config", "   " }, "--config 空串"),
                     (new[] { "--smoke-ms", "abc" }, "--smoke-ms 非数字"),
                     (new[] { "--dpi-override", "1.5" }, "--dpi-override 非整数"),
                     (new[] { "--config", "--minimized" }, "--config 后面跟的是另一个参数"),
                     (new[] { "--smoke-ms", "--setup" }, "--smoke-ms 后面跟的是另一个参数")
                 })
        {
            WallpaperGuard.App.CommandLineOptions.Parse(args, out var bad, out _);
            Check(bad.Count > 0, $"参数错误被报告：{name}");
        }

        // v1.1.27：卸载器拉起的清理子进程——三个开关必须能被解析，且 --cleanup-report 走路径校验。
        var cleanupOptions = WallpaperGuard.App.CommandLineOptions.Parse(
            new[] { "--uninstall-cleanup", "--cleanup-report", sample + ".txt" },
            out var cleanupErrors, out _);
        Equal(0, cleanupErrors.Count, "清理参数无错误");
        Check(cleanupOptions.UninstallCleanup, "--uninstall-cleanup 生效");
        Check(!cleanupOptions.KeepData, "默认不保留配置（--keep-data 才保留）");
        Equal<string?>(PathUtil.Normalize(sample + ".txt"), cleanupOptions.CleanupReportPath, "--cleanup-report 已归一化");
        Check(WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--uninstall-cleanup", "--keep-data" },
            out _, out _).KeepData, "--keep-data 生效");
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--cleanup-report" }, out var reportMissing, out _);
        Check(reportMissing.Count > 0, "--cleanup-report 缺值报错");

        // v1.1.27 事故防护：--install-dir 是卸载器告诉清理子进程「给哪个安装目录收尾」的唯一线索。
        // 它决定清理能不能动共享数据目录（%APPDATA%\WallpaperGuard）里的影子，缺值必须报错。
        var installDirOptions = WallpaperGuard.App.CommandLineOptions.Parse(
            new[] { "--uninstall-cleanup", "--install-dir", sample },
            out var installDirErrors, out _);
        Equal(0, installDirErrors.Count, "--install-dir 无错误");
        Equal<string?>(PathUtil.Normalize(sample), installDirOptions.InstallDir, "--install-dir 已归一化");
        Check(WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--uninstall-cleanup" }, out _, out _).InstallDir == null,
            "没给 --install-dir 时为空（保持旧行为）");
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--install-dir" }, out var installDirMissing, out _);
        Check(installDirMissing.Count > 0, "--install-dir 缺值报错");
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--install-dir", "   " }, out var installDirBlank, out _);
        Check(installDirBlank.Count > 0, "--install-dir 空串报错");
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--install-dir", "--keep-data" }, out var installDirNext, out _);
        Check(installDirNext.Count > 0, "--install-dir 后面跟的是另一个参数时报错");

        // 未知参数只记警告，行为与旧版一致（忽略），避免老脚本因一个新参数启动失败。
        var unknownOptions = WallpaperGuard.App.CommandLineOptions.Parse(
            new[] { "--minimised", "--no-wizard" }, out var unknownErrors, out var unknownWarnings);
        Equal(0, unknownErrors.Count, "未知参数不算错误");
        Equal(1, unknownWarnings.Count, "未知参数记一条警告");
        Check(unknownWarnings[0].Contains("--minimised"), "警告里带上原始参数");
        Check(unknownOptions.NoWizard, "未知参数不影响其余参数解析");

        // v1.1.25：负数/零值不再静默当成"没给"，按参数错误处理（脚本写错时要能看出来）。
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--smoke-ms", "-5" }, out var smokeErrors, out _);
        Check(smokeErrors.Count > 0, "负数冒烟时长报错");
        Equal(0, WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--smoke-ms", "-5" }, out _, out _).SmokeMilliseconds,
            "负数冒烟时长不生效（保持 0）");

        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--dpi-override", "0" }, out var dpiZeroErrors, out _);
        Check(dpiZeroErrors.Count > 0, "DPI 覆盖为 0 报错");
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--dpi-override", "-96" }, out var dpiNegErrors, out _);
        Check(dpiNegErrors.Count > 0, "DPI 覆盖为负数报错");

        // --portable 与 --data-dir 都写数据目录，同时给会让后者静默覆盖前者（顺序无关，两种顺序都要报）。
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--portable", "--data-dir", "C:\\wg" }, out var conflictA, out _);
        Check(conflictA.Count > 0, "--portable 与 --data-dir 同时给报错（portable 在前）");
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--data-dir", "C:\\wg", "--portable" }, out var conflictB, out _);
        Check(conflictB.Count > 0, "--portable 与 --data-dir 同时给报错（data-dir 在前）");
        WallpaperGuard.App.CommandLineOptions.Parse(new[] { "--portable" }, out var portableOnly, out _);
        Equal(0, portableOnly.Count, "只给 --portable 不报错");

        // 路径里的引号会被拿去拼 explorer / 开机启动项，必须剥掉（阶段二 #6）。
        Equal("\"C:\\a b\"", PathUtil.QuotedArgument("C:\\a b"), "普通路径加引号");
        Equal("\"C:\\a\"", PathUtil.QuotedArgument("C:\\a\""), "路径里的引号被剥掉");
        Equal("\"\"", PathUtil.QuotedArgument("  "), "空白路径不至于拼出裸参数");
        var injected = PathUtil.QuotedArgument("C:\\a\" --evil");
        Equal(2, injected.Count(c => c == '"'), "注入串里的引号不残留（整串始终只有一对引号）");

        // v1.1.24：盘符根不能在 TrimEnd 里丢掉分隔符——"C:" 在命令行里指"该盘当前目录"。
        Equal("\"C:\\\"", PathUtil.QuotedArgument("C:\\"), "盘符根保留结尾反斜杠");
        Equal("\"C:\\a\"", PathUtil.QuotedArgument("C:\\a\\"), "普通目录仍去掉结尾反斜杠");
    }

    /// <summary>
    /// v1.1.21 第八步：单实例锁从 Local\ 换到 Global\，并把唤醒事件绑到同一 scope。
    /// 这里断言的是纯拼装与回退分支——真去抢 Global\ 会跟正在跑的实例打架，自检不能碰系统全局命名对象。
    /// </summary>
    private static void RunP15()
    {
        Section("P15 单实例作用域（第八步 Global\\）");

        Equal(@"Global\WallpaperGuard.SingleInstance",
            WallpaperGuard.App.SingleInstanceGuard.MutexName(WallpaperGuard.App.SingleInstanceGuard.GlobalScope),
            "Global 作用域拼出全局互斥量名");
        Equal(@"Local\WallpaperGuard.SingleInstance",
            WallpaperGuard.App.SingleInstanceGuard.MutexName(WallpaperGuard.App.SingleInstanceGuard.LocalScope),
            "Local 作用域拼出会话内互斥量名");
        Equal(@"Global\WallpaperGuard.ShowDashboard",
            WallpaperGuard.App.SingleInstanceGuard.EventName(WallpaperGuard.App.SingleInstanceGuard.GlobalScope),
            "Global 作用域拼出全局唤醒事件名");
        Equal(@"Local\WallpaperGuard.ShowDashboard",
            WallpaperGuard.App.SingleInstanceGuard.EventName(WallpaperGuard.App.SingleInstanceGuard.LocalScope),
            "Local 作用域拼出会话内唤醒事件名");
        Check(WallpaperGuard.App.SingleInstanceGuard.MutexName(WallpaperGuard.App.SingleInstanceGuard.GlobalScope) !=
              WallpaperGuard.App.SingleInstanceGuard.MutexName(WallpaperGuard.App.SingleInstanceGuard.LocalScope),
            "两个作用域的互斥量名不同（否则跨会话会互相误判为同一实例）");
        Check(WallpaperGuard.App.SingleInstanceGuard.EventName(WallpaperGuard.App.SingleInstanceGuard.GlobalScope) !=
              WallpaperGuard.App.SingleInstanceGuard.EventName(WallpaperGuard.App.SingleInstanceGuard.LocalScope),
            "两个作用域的唤醒事件名不同");

        // 正常路径：拿得到 Global\ 就不回退。
        var globalCalls = 0;
        var scope = WallpaperGuard.App.SingleInstanceGuard.Acquire(
            (string s, out bool created) => { globalCalls++; created = true; return new Mutex(); },
            out var mutex1, out var created1, out var warning1);
        using (mutex1)
        {
            Equal(WallpaperGuard.App.SingleInstanceGuard.GlobalScope, scope, "Global 可用时使用 Global 作用域");
            Check(created1, "首个实例拿到的是新建标记");
            Equal<string?>(null, warning1, "未回退时没有告警");
            Equal(1, globalCalls, "只在 Global 作用域尝试一次");
        }

        // 回退路径：Global\ 抛异常时必须落到 Local\，并且文案里点名两个名字。
        scope = WallpaperGuard.App.SingleInstanceGuard.Acquire(
            (string s, out bool created) =>
            {
                if (s == WallpaperGuard.App.SingleInstanceGuard.GlobalScope)
                    throw new UnauthorizedAccessException("拒绝访问");
                created = false;
                return new Mutex();
            },
            out var mutex2, out var created2, out var warning2);
        using (mutex2)
        {
            Equal(WallpaperGuard.App.SingleInstanceGuard.LocalScope, scope, "Global 不可用时退回 Local 作用域");
            Check(!created2, "回退分支沿用工厂给出的 createdNew");
            Check(warning2 != null, "回退时送出告警文案");
            Check(warning2!.Contains(@"Global\WallpaperGuard.SingleInstance"), "告警点名拿不到的全局名");
            Check(warning2.Contains(@"Local\WallpaperGuard.SingleInstance"), "告警点名退回的会话内名");
            Check(warning2.Contains("UnauthorizedAccessException"), "告警带异常类型，便于事后 grep");
        }

        // 真去抢一次命名互斥量：只验证构造函数可用，不跨进程（用 Guid 后缀避免和正在跑的实例撞名）。
        var probeName = @"Local\WallpaperGuard.SelfTest." + Guid.NewGuid().ToString("N");
        using (var first = new Mutex(true, probeName, out var firstCreated))
        using (var second = new Mutex(true, probeName, out var secondCreated))
        {
            Check(firstCreated, "首个句柄是新建");
            Check(!secondCreated, "同名第二个句柄拿到已存在标记（单实例判定的底层语义）");
        }
    }

/// <summary>
    /// v1.1.22：自动对账策略（新订阅壁纸不必再手动点「立即对账」）+ 内置使用说明的解析与入口文案。
    /// </summary>
    private static void RunP16()
    {
        Section("P16 自动对账与内置使用说明");

        // ---- 间隔夹紧：0 = 关闭；太小没意义，太等于关闭 ----
        Equal(0, AutoReconcilePolicy.Clamp(0), "0 表示关闭自动对账");
        Equal(0, AutoReconcilePolicy.Clamp(-5), "负数一律视为关闭");
        Equal(AutoReconcilePolicy.MinimumSeconds, AutoReconcilePolicy.Clamp(1), "过小的间隔抬到下限");
        Equal(AutoReconcilePolicy.MinimumSeconds, AutoReconcilePolicy.Clamp(5), "正好下限时保持不变");
        Equal(120, AutoReconcilePolicy.Clamp(120), "默认间隔 120 秒原样保留");
        Equal(AutoReconcilePolicy.MaximumSeconds, AutoReconcilePolicy.Clamp(999999), "过大的间隔压到上限");
        Equal(120, AutoReconcilePolicy.DefaultSeconds, "默认间隔就是两分钟");

        // ---- 到点判定 ----
        var now = new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc);
        Check(AutoReconcilePolicy.IsDue(now, null, 120), "从未扫描过时立刻到点");
        Check(!AutoReconcilePolicy.IsDue(now, now.AddSeconds(-119), 120), "没到间隔时不到点");
        Check(AutoReconcilePolicy.IsDue(now, now.AddSeconds(-120), 120), "正好到间隔时到点");
        Check(AutoReconcilePolicy.IsDue(now, now.AddSeconds(-600), 120), "超过间隔时到点");
        Check(!AutoReconcilePolicy.IsDue(now, now.AddSeconds(-600), 0), "关闭时永远不到点");
        Check(!AutoReconcilePolicy.IsDue(now, null, 0), "关闭时即使从未扫描也不到点");
        // 系统时间被往回调（last 在未来）时 (now - last) 是负数，旧实现永远不到点、自动对账静默停摆。
        Check(AutoReconcilePolicy.IsDue(now, now.AddSeconds(3600), 120), "系统时间回拨后仍按到点处理");

        // ---- 该补哪些影子：内容有、影子没有、且不在忽略表 ----
        var content = new uint[] { 1, 2, 3, 4, 5 };
        var shadows = new uint[] { 2, 3 };
        var ignore = new uint[] { 4 };
        var missing = AutoReconcilePolicy.MissingShadows(content, shadows, ignore);
        Equal("1,5", string.Join(",", missing), "只列出「内容有、影子没有、且没被忽略」的 id（升序）");
        Equal(0, AutoReconcilePolicy.MissingShadows(content, content, ignore).Count, "全都有影子时不需要补建");
        Equal(0, AutoReconcilePolicy.MissingShadows(new List<uint>(), shadows, ignore).Count,
            "内容目录临时读不到（空集合）时不触发任何动作（避免误判下架）");
        Equal("7", AutoReconcilePolicy.Describe(new List<uint> { 7 }), "少量时直接点名 id");
        Equal("没有需要补建影子的壁纸", AutoReconcilePolicy.Describe(new List<uint>()), "空列表有明确文案");
        Check(AutoReconcilePolicy.Describe(Enumerable.Range(1, 12).Select(i => (uint)i).ToList()).Contains("等 12 张"),
            "超过 10 张时只点前 10 个并说总数");

        // ---- 配置默认值与旧配置兼容（缺键时不能变成关闭）----
        Equal(120, new AppConfig().AutoReconcileSeconds, "新建配置默认开启自动对账（120 秒）");
        var legacyRoot = NewTemp();
        try
        {
            // 旧版 config.json 里根本没有 AutoReconcileSeconds 这个键：
            // 反序列化必须保留字段初始值 120，否则老用户升级后自动对账会静默关闭。
            var legacyPath = Path.Combine(legacyRoot, "config.json");
            var legacyJson = string.Join(Environment.NewLine, new[]
            {
                "{",
                "  \"SteamPath\": \"" + legacyRoot.Replace("\\", "\\\\") + "\",",
                "  \"ShadowRoot\": \"" + legacyRoot.Replace("\\", "\\\\") + "\",",
                "  \"BackupRoot\": \"" + legacyRoot.Replace("\\", "\\\\") + "\",",
                "  \"PollSeconds\": 2",
                "}"
            });
            File.WriteAllText(legacyPath, legacyJson);
            var legacy = AppConfig.LoadOrCreateAt(legacyPath, new Logger(Path.Combine(legacyRoot, "logs")));
            Equal(120, legacy.AutoReconcileSeconds, "旧 config.json 没有该键时仍是 120，不会静默关闭");
        }
        finally
        {
            Cleanup(legacyRoot);
        }
        var clamped = new AppConfig { AutoReconcileSeconds = 1 };
        clamped.Normalize();
        Equal(AutoReconcilePolicy.MinimumSeconds, clamped.AutoReconcileSeconds, "Normalize 把过小的间隔抬到下限");
        var off = new AppConfig { AutoReconcileSeconds = 0, SteamPath = ".", ShadowRoot = ".", BackupRoot = "." };
        off.Normalize();
        Equal(0, off.AutoReconcileSeconds, "Normalize 保留 0（用户明确关闭）");

        // ---- 使用说明：解析、切节、搜索、入口文案 ----
        var fence = new string((char)96, 3);
        var manual = string.Join("\n", new[]
        {
            "# 使用说明",
            "",
            "引言行。",
            "",
            "## 一、三步上手",
            "",
            "- 第一条",
            "- 第二条 **加粗**",
            "",
            "### 子标题",
            "",
            "1. 第一步",
            "2. 第二步",
            "",
            "## 二、常见问题",
            "",
            "| 问题 | 做法 |",
            "|---|---|",
            "| 打不开 | 看托盘 |",
            "",
            fence,
            "WallpaperGuard.exe --portable",
            fence
        });

        var sections = ManualText.Parse(manual);
        Equal(2, sections.Count, "按 ## 切成两节（文首 # 标题不单独成节）");
        Equal("一、三步上手", sections[0].Title, "第一节标题去掉井号");
        Equal("二、常见问题", sections[1].Title, "第二节标题去掉井号");
        Check(sections[0].Lines.Any(l => l.Kind == ManualLineKind.Bullet && l.Text.StartsWith("• ")), "无序列表换成圆点");
        Check(sections[0].Lines.Any(l => l.Kind == ManualLineKind.Bullet && !l.Text.Contains("**")), "行内加粗标记被去掉");
        Check(sections[0].Lines.Any(l => l.Kind == ManualLineKind.SubHeading && l.Text == "子标题"), "### 识别为三级标题");
        Check(sections[0].Lines.Any(l => l.Kind == ManualLineKind.Numbered && l.Text.StartsWith("1.")), "有序列表保留编号");
        Check(sections[1].Lines.Any(l => l.Kind == ManualLineKind.Normal && l.Text.Contains(" ｜ ")), "表格行拼成一行");
        Check(!sections[1].Lines.Any(l => l.Kind == ManualLineKind.Normal && l.Text.Contains("---", StringComparison.Ordinal)),
            "表格分隔行不显示");
        Check(sections[1].Lines.Any(l => l.Kind == ManualLineKind.Code && l.Text.Contains("--portable")),
            "代码块逐行保留（围栏本身不显示）");
        Check(ManualText.Matches(sections[0], "上手"), "按标题命中");
        Check(ManualText.Matches(sections[1], "托盘"), "按正文命中");
        Check(!ManualText.Matches(sections[1], "不存在的关键字"), "没命中就是不命中");
        Check(ManualText.Matches(sections[1], "  "), "空关键字一律命中");

        var flat = ManualText.Flatten(sections);
        Equal(ManualLineKind.Title, flat[0].Kind, "合并视图从标题开始");
        Equal(2, flat.Count(l => l.Kind == ManualLineKind.Title), "合并视图每节一个标题");

        Equal("使用说明（https://example.com）", ManualText.Inline("[使用说明](https://example.com)"), "链接变成「文字（地址）」");
        Equal("纯文本", ManualText.Inline("**纯**`文本`"), "行内强调与反引号都被剥掉");

        Check(DashboardText.HelpMenuText.Contains("使用说明"), "托盘菜单项文案");
        Check(DashboardText.HelpButtonText.Contains("使用说明"), "主界面按钮文案");
        Check(DashboardText.HelpWindowTitle.Contains("使用说明"), "窗口标题文案");
        Check(DashboardText.HelpSource(true) != DashboardText.HelpSource(false), "内嵌与外部两种来源的说明不同");
        Check(DashboardText.HelpNoMatch("xyz").Contains("xyz"), "搜不到时把关键字回显给用户");
        Check(DashboardText.AutoProtectBody(3).Contains("3"), "自动保护气泡带上张数");
        // v1.1.23：新手从安装器摸到向导，中间曾经没有任何一句「说明在哪儿」——只靠托盘与主界面按钮，
        // 装完直接看到向导的人根本不知道该点哪里。
        Check(DashboardText.SetupIntro.Contains(DashboardText.HelpButtonText, StringComparison.Ordinal),
            "首次运行向导的说明行指到了主界面「使用说明」");
        Check(!DashboardText.SetupTip.Contains(DashboardText.HelpButtonText, StringComparison.Ordinal),
            "向导底部提示仍只讲路径，不重复说明书入口（两处文案别撞车）");

        // ---- 内嵌资源确实打进了 App 程序集（缺了就只能退回安装目录的 .md）----
        // 自检是控制台项目，不能引用 App（WinExe），因此直接看编译好的 dll：
        // 托管资源的名字与原始文件字节都以 UTF-8 存在清单里，搜字符串就能证明「打进去了」。
        var appDll = Path.Combine(Directory.GetCurrentDirectory(),
            "src", "WallpaperGuard.App", "bin", "Release", "net8.0-windows", "WallpaperGuard.dll");
        Check(File.Exists(appDll), "App 程序集已构建：" + appDll);
        if (File.Exists(appDll))
        {
            var bytes = File.ReadAllBytes(appDll);
            var text = System.Text.Encoding.UTF8.GetString(bytes);
            Check(text.Contains(ManualText.ResourceName, StringComparison.Ordinal),
                "使用说明已内嵌进 App 程序集（资源名 " + ManualText.ResourceName + "）");
            Check(text.Contains("三步就能用起来", StringComparison.Ordinal), "内嵌的是新人版说明（含「三步就能用起来」）");
            Check(text.Contains("AutoReconcileSeconds", StringComparison.Ordinal), "内嵌说明写明了自动对账配置项");
        }

        // ---- 端到端：引擎真的会「自己」把新订阅的壁纸接管回来 ----
        // 这是用户 m00004 的第 1 条诉求：「订阅新壁纸后必须手动点立即对账」。上面那些都是纯函数，
        // 证明不了启动后真的会到点扫描、发现缺影子、补建、发通知——所以这里跑真实引擎：
        //   1. 一张订阅（111）走启动对账；2. 再「订阅」一张（222，只建内容目录，工坊日志一行不写，
        //      复刻 Steam 新订阅的真实行为）；3. 等自动对账（间隔压到下限 5 秒）把它接管。
        // 若哪天有人在循环里删掉 AutoReconcileIfDueAsync，或者忘了把 _lastAutoScanUtc 初始化，
        // 这里会超时失败，而不是等用户来报「还得手动点」。
        var autoRoot = NewTemp();
        try
        {
            var steam = Path.Combine(autoRoot, "steam");
            var autoConfig = new AppConfig
            {
                SteamPath = steam,
                ShadowRoot = Path.Combine(autoRoot, "shadow"),
                BackupRoot = Path.Combine(autoRoot, "backup"),
                PollSeconds = 1,
                UpdateRefreshDelaySeconds = 1,
                Notify = true,
                AutoReconcileSeconds = AutoReconcilePolicy.MinimumSeconds
            };
            Directory.CreateDirectory(steam);
            WriteAcf(steam, new uint[] { 111 });
            CreateContent(steam, 111);

            // 工坊日志留空：新订阅不写事件，这条路径只能靠自动对账兜底。
            var logPath = Path.Combine(steam, "logs", "workshop_log.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
            File.WriteAllText(logPath, "");

            var autoNotifier = new TestNotifier();
            var logDir = Path.Combine(autoRoot, "logs");
            var autoEngine = new GuardEngine(autoConfig, new Logger(logDir), autoNotifier, Path.Combine(autoRoot, "state.json"));
            autoEngine.Start();
            try
            {
                Check(WaitUntil(() => Directory.Exists(Path.Combine(autoConfig.ShadowRoot, "111")), 15000),
                    "自动对账端到端：启动对账先接管已有的一张");

                // 模拟「用户刚订阅一张新壁纸」：内容目录出现，ACF 与工坊日志都不动。
                CreateContent(steam, 222);
                Check(WaitUntil(() => Directory.Exists(Path.Combine(autoConfig.ShadowRoot, "222")), 30000),
                    "自动对账端到端：新订阅的壁纸在间隔内被自动接管（不用手动点立即对账）");
                Equal(2, autoEngine.Status.ProtectedCount, "自动对账端到端：保护张数涨到 2");
                Check(File.Exists(Path.Combine(autoConfig.ShadowRoot, "222", "wallpaper.png")),
                    "自动对账端到端：新影子内容是真实文件而不是空目录");

                // 气泡与日志都在影子落盘之后才写：影子一出现就断言会抢跑，所以等它们出现。
                // 气泡：用户不必再去点一次对账确认生效。
                Check(WaitUntil(() => autoNotifier.Messages.Any(m =>
                        m.Contains(DashboardText.AutoProtectTitle, StringComparison.Ordinal) &&
                        m.Contains(DashboardText.AutoProtectBody(1), StringComparison.Ordinal)), 15000),
                    "自动对账端到端：补建成功后弹「已自动保护新壁纸」");

                // 日志里要留痕，用户/支持人员日后能凭日志确认这件事发生过。
                var guardLog = Path.Combine(logDir, $"guard-{DateTime.Now:yyyyMMdd}.log");
                Check(WaitUntil(() => File.Exists(guardLog) &&
                        File.ReadAllText(guardLog).Contains("自动对账：发现", StringComparison.Ordinal), 15000),
                    "自动对账端到端：日志写明「发现 N 张新壁纸还没建影子」");
                Check(WaitUntil(() => File.ReadAllText(guardLog).Contains("自动对账完成", StringComparison.Ordinal), 15000),
                    "自动对账端到端：日志写明补建结果");
            }
            finally
            {
                autoEngine.StopAsync().GetAwaiter().GetResult();
            }
        }
        finally
        {
            Cleanup(autoRoot);
        }

        // ---- 回归：自动对账绝不能因为「枚举漏读一个库」就把还活着的影子搬进备份 ----
        // 复刻的真实场景：影子目录里已经有 333、444 两张（它们分别是两个 Steam 库里的壁纸），
        // 然后「其中一个库这次没被枚举到」——FindContentDir 返回 null 时 ScanItems 直接跳过它，
        // 连 WARN 都不留。此时整轮对账会看到两个孤儿，把它们 Move 进备份；而源内容其实还在。
        // v1.1.22 的自动对账确实会这么干（它调的是 ReconcileAsync）。本用例锁死修复后的行为：
        // 只补建能看见的那张（555），两张「看不见」的影子必须原地不动。
        var libRoot = NewTemp();
        try
        {
            var mainLibrary = Path.Combine(libRoot, "lib1");
            var secondLibrary = Path.Combine(libRoot, "lib2");
            Directory.CreateDirectory(mainLibrary);
            Directory.CreateDirectory(secondLibrary);
            var libConfig = new AppConfig
            {
                SteamPath = mainLibrary,
                ShadowRoot = Path.Combine(libRoot, "shadow"),
                BackupRoot = Path.Combine(libRoot, "backup"),
                PollSeconds = 1,
                UpdateRefreshDelaySeconds = 1,
                Notify = true,
                AutoReconcileSeconds = AutoReconcilePolicy.MinimumSeconds
            };

            // 两个库都在时，先把 333（lib1）、444（lib2）两张正常接管下来。
            CreateContent(mainLibrary, 333);
            CreateContent(secondLibrary, 444);
            WriteAcf(mainLibrary, new uint[] { 333, 444 });
            WriteLibraries(mainLibrary, mainLibrary, secondLibrary);
            var libLogPath = Path.Combine(mainLibrary, "logs", "workshop_log.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(libLogPath)!);
            File.WriteAllText(libLogPath, "");

            var libNotifier = new TestNotifier();
            var libLogDir = Path.Combine(libRoot, "logs");
            var libEngine = new GuardEngine(libConfig, new Logger(libLogDir), libNotifier, Path.Combine(libRoot, "state.json"));
            libEngine.Start();
            try
            {
                Check(WaitUntil(() => Directory.Exists(Path.Combine(libConfig.ShadowRoot, "333")) &&
                        Directory.Exists(Path.Combine(libConfig.ShadowRoot, "444")), 15000),
                    "自动对账回归：两张库内壁纸都已建影子");

                // 让 lib2 这次「读不到」：库目录还在（所以不会从库列表里掉出去），
                // 但工坊内容目录被挪走，FindContentDir 返回 null → ScanItems 静默跳过整个库。
                Directory.Move(Path.Combine(secondLibrary, "steamapps", "workshop", "content", "431960"),
                    Path.Combine(secondLibrary, "content-away"));
                CreateContent(mainLibrary, 555);

                Check(WaitUntil(() => Directory.Exists(Path.Combine(libConfig.ShadowRoot, "555")), 30000),
                    "自动对账回归：还能看见的那张新壁纸照样被补建");
                Check(Directory.Exists(Path.Combine(libConfig.ShadowRoot, "444")),
                    "自动对账回归：库这次没被枚举到，它里面的影子绝不能被搬走");
                Check(Directory.Exists(Path.Combine(libConfig.ShadowRoot, "333")),
                    "自动对账回归：主库的影子不受影响");
                Check(!Directory.Exists(Path.Combine(libConfig.BackupRoot, "444")),
                    "自动对账回归：没有产生误备份目录 444");
                Check(!Directory.Exists(Path.Combine(libConfig.BackupRoot, "333")),
                    "自动对账回归：没有产生误备份目录 333");

                // 库回来以后，那两张影子仍在原位，说明整个过程中一次都没被动过。
                Directory.Move(Path.Combine(secondLibrary, "content-away"),
                    Path.Combine(secondLibrary, "steamapps", "workshop", "content", "431960"));
                var afterRevert = libEngine.ReconcileAsync().GetAwaiter().GetResult();
                Equal(0, afterRevert.Backups, "自动对账回归：库恢复后整轮对账没有多出备份");
                Check(Directory.Exists(Path.Combine(libConfig.ShadowRoot, "444")),
                    "自动对账回归：库恢复后 444 的影子仍在原地");
            }
            finally
            {
                libEngine.StopAsync().GetAwaiter().GetResult();
            }
        }
        finally
        {
            Cleanup(libRoot);
        }
    }

    /// <summary>
    /// v1.1.24 审计修复的断言：归属标记、临时目录清理、严格完整性、日志清理归属、
    /// 配置钳位、向导拒绝危险路径、扫描完整性，以及「扫描不完整就不回收孤儿影子」的整轮门控。
    /// </summary>
    private static void RunP17()
    {
        Section("P17 审计修复（v1.1.24）");

        var root = NewTemp();
        try
        {
            var log = new Logger(Path.Combine(root, "logs"));

            // ---- 影子根归属标记：能证明「这个目录是本程序的」，才敢往里搬/删 ----
            var freshConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "steam"),
                ShadowRoot = Path.Combine(root, "shadow-fresh"),
                BackupRoot = Path.Combine(root, "backup")
            };
            Directory.CreateDirectory(freshConfig.SteamPath);
            var freshStore = new ShadowStore(freshConfig, log);
            Check(freshStore.RootOwned, "新建的影子根被认领");
            Check(File.Exists(ShadowStore.ShadowMarkerPath(freshConfig.ShadowRoot)), "新建的影子根写了归属标记");

            var emptyConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "steam"),
                ShadowRoot = Path.Combine(root, "shadow-empty"),
                BackupRoot = Path.Combine(root, "backup")
            };
            Directory.CreateDirectory(emptyConfig.ShadowRoot);
            var emptyStore = new ShadowStore(emptyConfig, log);
            Check(emptyStore.RootOwned, "用户手工建的空目录被认领（向导放行过就必须一致）");
            Check(File.Exists(ShadowStore.ShadowMarkerPath(emptyConfig.ShadowRoot)), "认领空目录后补写标记");

            var foreignConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "steam"),
                ShadowRoot = Path.Combine(root, "shadow-foreign"),
                BackupRoot = Path.Combine(root, "backup")
            };
            Directory.CreateDirectory(foreignConfig.ShadowRoot);
            File.WriteAllText(Path.Combine(foreignConfig.ShadowRoot, "我的笔记.txt"), "keep");
            var foreignStore = new ShadowStore(foreignConfig, log);
            Check(!foreignStore.RootOwned, "已有其他内容的目录不被认领");
            Check(!File.Exists(ShadowStore.ShadowMarkerPath(foreignConfig.ShadowRoot)), "不属于本程序时分毫不动（不写标记）");
            Equal(0, foreignStore.ShadowIds().Count, "陌生目录里的内容不会被当成影子");
            Check(File.Exists(Path.Combine(foreignConfig.ShadowRoot, "我的笔记.txt")), "陌生目录里的用户文件保持原样");

            // 老版本影子根（v1.1.23 及之前不写标记）必须继续认领，否则升级等于放弃保护。
            var legacyConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "steam"),
                ShadowRoot = Path.Combine(root, "shadow-legacy"),
                BackupRoot = Path.Combine(root, "backup")
            };
            Directory.CreateDirectory(Path.Combine(legacyConfig.ShadowRoot, "12345"));
            var legacyStore = new ShadowStore(legacyConfig, log);
            Check(legacyStore.RootOwned, "老版本影子根（有数字子目录、无标记）自动认领");
            Check(File.Exists(ShadowStore.ShadowMarkerPath(legacyConfig.ShadowRoot)), "认领老影子根后补写标记");
            Equal(1, legacyStore.ShadowIds().Count, "老影子根里的影子仍然可见");

            // ---- 运行期标记丢失要能补回来（v1.2.2）----
            // 2026-12-12：影子根被外部整根删掉后重建，标记只在构造时写过，于是永久缺失，
            // 卸载清理会以「没有归属标记」为由跳过删除。RestoreMarker 负责把它补回去。
            var restoreConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "steam"),
                ShadowRoot = Path.Combine(root, "shadow-restore"),
                BackupRoot = Path.Combine(root, "backup")
            };
            Directory.CreateDirectory(Path.Combine(restoreConfig.ShadowRoot, "4321"));
            var restoreStore = new ShadowStore(restoreConfig, log);
            var restoreMarker = ShadowStore.ShadowMarkerPath(restoreConfig.ShadowRoot);
            Check(File.Exists(restoreMarker), "新影子根建好后有标记");
            Check(!restoreStore.RestoreMarker(), "标记还在时不重复写");
            File.Delete(restoreMarker);
            Check(restoreStore.RestoreMarker(), "标记丢了能补写");
            Check(File.Exists(restoreMarker), "补写后标记确实在盘上");

            // ---- 崩溃残留的临时目录要在启动对账时清掉 ----
            var staleBuilding = Path.Combine(freshConfig.ShadowRoot, ".999.building-0123456789abcdef");
            Directory.CreateDirectory(staleBuilding);
            File.WriteAllText(Path.Combine(staleBuilding, "half.txt"), "x");
            var staleCopying = Path.Combine(freshConfig.BackupRoot, ".888.copying-0123456789abcdef");
            Directory.CreateDirectory(staleCopying);
            var realShadow = Path.Combine(freshConfig.ShadowRoot, "123");
            Directory.CreateDirectory(realShadow);
            freshStore.CleanupStaleTemporaries();
            freshStore.CleanupStaleTemporaries(freshConfig.BackupRoot, ".copying-", CancellationToken.None);
            Check(!Directory.Exists(staleBuilding), "建影子途中崩溃留下的 .building-* 被清理");
            Check(!Directory.Exists(staleCopying), "复制备份途中崩溃留下的 .copying-* 被清理");
            Check(Directory.Exists(realShadow), "正常影子目录不会被当成临时目录删掉");

            // ---- 备份完整性必须「相等」，不能是「不少于」----
            var cmpConfig = new AppConfig
            {
                SteamPath = Path.Combine(root, "cmp-steam"),
                ShadowRoot = Path.Combine(root, "cmp-shadow"),
                BackupRoot = Path.Combine(root, "cmp-backup")
            };
            Directory.CreateDirectory(cmpConfig.SteamPath);
            var cmpStore = new ShadowStore(cmpConfig, log);
            var cmpSource = Path.Combine(root, "cmp-src", "5");
            CreateShadowSource(cmpSource);
            Check(cmpStore.Build(5, cmpSource, "1", CancellationToken.None).Success, "完整性对比用的影子建立");
            var destSame = Path.Combine(cmpConfig.BackupRoot, "5");
            Directory.CreateDirectory(Path.Combine(destSame, "中文 目录"));
            File.WriteAllText(Path.Combine(destSame, "中文 目录", "壁纸.txt"), "hello");
            Directory.CreateDirectory(Path.Combine(destSame, "sub"));
            File.WriteAllBytes(Path.Combine(destSame, "sub", "data.bin"), new byte[] { 1, 2, 3 });
            File.WriteAllBytes(Path.Combine(destSame, "empty.txt"), Array.Empty<byte>());
            Check(cmpStore.IsDestinationComplete(5, destSame), "文件数与字节数完全一致时判为完整");
            File.WriteAllText(Path.Combine(destSame, "extra.txt"), "x");
            Check(!cmpStore.IsDestinationComplete(5, destSame), "目标多出一个文件就不算完整（旧实现的 >= 会误判）");

            // ---- 日志清理只动自己命名域里的文件 ----
            var sharedLogs = Path.Combine(root, "shared-logs");
            Directory.CreateDirectory(sharedLogs);
            var ownLog = Path.Combine(sharedLogs, "guard-20200101.log");
            var foreignLog = Path.Combine(sharedLogs, "guard-backup-old.log");
            var otherLog = Path.Combine(sharedLogs, "other-20200101.log");
            File.WriteAllText(ownLog, "old");
            File.WriteAllText(foreignLog, "old");
            File.WriteAllText(otherLog, "old");
            var old = DateTime.Now.AddDays(-40);
            File.SetLastWriteTime(ownLog, old);
            File.SetLastWriteTime(foreignLog, old);
            File.SetLastWriteTime(otherLog, old);
            using (var sharedLogger = new Logger(sharedLogs))
            {
                Check(!File.Exists(ownLog), "30 天前、符合自己命名格式的日志被清理");
                Check(File.Exists(foreignLog), "同前缀但不是 guard-yyyyMMdd 的文件不删");
                Check(File.Exists(otherLog), "别的程序的日志不删");
            }

            // ---- 加载链必须把运行期参数抬到安全下限（否则 Task.Delay 抛异常、保护静默停摆）----
            var cfgPath = Path.Combine(root, "cfg", "config.json");
            Directory.CreateDirectory(Path.GetDirectoryName(cfgPath)!);
            var cfgSteam = Path.Combine(root, "cfg-steam");
            var cfgShadow = Path.Combine(root, "cfg-shadow");
            var cfgBackup = Path.Combine(root, "cfg-backup");
            Directory.CreateDirectory(cfgSteam);
            var cfgJson = "{" +
                "\"SteamPath\": \"" + cfgSteam.Replace("\\", "\\\\") + "\", " +
                "\"ShadowRoot\": \"" + cfgShadow.Replace("\\", "\\\\") + "\", " +
                "\"BackupRoot\": \"" + cfgBackup.Replace("\\", "\\\\") + "\", " +
                "\"PollSeconds\": 0, \"UpdateRefreshDelaySeconds\": -5, \"AutoReconcileSeconds\": 2}";
            File.WriteAllText(cfgPath, cfgJson);
            var loaded = AppConfig.LoadOrCreateAt(cfgPath, log);
            Equal(1, loaded.PollSeconds, "轮询间隔 0 被抬到 1");
            Equal(1, loaded.UpdateRefreshDelaySeconds, "刷新延迟负数被抬到 1");
            Equal(AutoReconcilePolicy.MinimumSeconds, loaded.AutoReconcileSeconds, "自动对账间隔夹到下限");
            var clamped = new AppConfig { PollSeconds = 0, UpdateRefreshDelaySeconds = 0, AutoReconcileSeconds = 0 };
            clamped.ApplyRuntimeLimits();
            Equal(1, clamped.PollSeconds, "ApplyRuntimeLimits：轮询间隔下限");
            Equal(1, clamped.UpdateRefreshDelaySeconds, "ApplyRuntimeLimits：刷新延迟下限");
            Equal(0, clamped.AutoReconcileSeconds, "ApplyRuntimeLimits：0 表示关闭自动对账，不被夹成 5");

            // v1.1.25：上限也要夹住。手写超大值等于静默停摆——轮询几乎不跑、界面还显示「监控中」；
            // 刷新延迟过大还会让 DateTime.UtcNow.AddSeconds 溢出抛异常，反复进「错误」。
            var huge = new AppConfig { PollSeconds = 4000000, UpdateRefreshDelaySeconds = 2000000000 };
            huge.ApplyRuntimeLimits();
            Equal(300, huge.PollSeconds, "ApplyRuntimeLimits：轮询间隔上限");
            Equal(3600, huge.UpdateRefreshDelaySeconds, "ApplyRuntimeLimits：刷新延迟上限");

            // ---- 备份目录与影子目录重合是致命配置：会把唯一副本当成"备份已存在"删掉 ----
            var overlapRoot = Path.Combine(root, "overlap");
            var overlapShadow = Path.Combine(overlapRoot, "shadow");
            var overlapLog = new Logger(Path.Combine(overlapRoot, "logs"));
            var overlapConfig = new AppConfig
            {
                SteamPath = overlapRoot,
                ShadowRoot = overlapShadow,
                BackupRoot = overlapShadow,
                Notify = false
            };
            overlapConfig.Validate(overlapLog);
            Equal(Path.Combine(overlapRoot, "WallpaperGuardBackup"), overlapConfig.BackupRoot,
                "备份目录与影子目录相同时被改到影子目录的兄弟位置");

            var nestedConfig = new AppConfig
            {
                SteamPath = overlapRoot,
                ShadowRoot = overlapShadow,
                BackupRoot = Path.Combine(overlapShadow, "backup"),
                Notify = false
            };
            nestedConfig.Validate(overlapLog);
            Equal(Path.Combine(overlapRoot, "WallpaperGuardBackup"), nestedConfig.BackupRoot,
                "备份目录嵌在影子目录里时同样被改掉");

            var fineConfig = new AppConfig
            {
                SteamPath = overlapRoot,
                ShadowRoot = overlapShadow,
                BackupRoot = Path.Combine(overlapRoot, "backup"),
                Notify = false
            };
            fineConfig.Validate(overlapLog);
            Equal(Path.Combine(overlapRoot, "backup"), fineConfig.BackupRoot,
                "两个目录互不包含时保持原值");

            // ---- 向导必须拒绝「磁盘根」与「已有别人内容又没有标记」的目录 ----
            var probeSteam = Path.Combine(root, "probe-steam");
            Directory.CreateDirectory(Path.Combine(probeSteam, "steamapps", "workshop", "content", "431960"));
            var probeShadow = Path.Combine(root, "probe-shadow");
            var probeBackup = Path.Combine(root, "probe-backup");
            var driveRoot = Path.GetPathRoot(Path.GetFullPath(root))!;
            Equal(SetupIssue.DriveRoot, SetupProbe.Inspect(probeSteam, driveRoot, probeBackup).ShadowIssue,
                "影子目录指到磁盘根被拒绝");
            Equal(SetupIssue.DriveRoot, SetupProbe.Inspect(probeSteam, probeShadow, driveRoot).BackupIssue,
                "备份目录指到磁盘根被拒绝");

            var foreignShadow = Path.Combine(root, "probe-foreign");
            Directory.CreateDirectory(foreignShadow);
            File.WriteAllText(Path.Combine(foreignShadow, "我的文档.txt"), "x");
            Equal(SetupIssue.ForeignDirectory, SetupProbe.Inspect(probeSteam, foreignShadow, probeBackup).ShadowIssue,
                "已有其他内容又没有标记的目录被判为可能填错");

            var emptyProbeShadow = Path.Combine(root, "probe-empty");
            Directory.CreateDirectory(emptyProbeShadow);
            Equal(SetupIssue.None, SetupProbe.Inspect(probeSteam, emptyProbeShadow, probeBackup).ShadowIssue,
                "空目录仍然可以直接用（本程序会认领）");

            var markedShadow = Path.Combine(root, "probe-marked");
            Directory.CreateDirectory(markedShadow);
            File.WriteAllText(Path.Combine(markedShadow, "12345.tmp"), "x");
            ShadowStore.WriteMarkerFile(ShadowStore.ShadowMarkerPath(markedShadow), "test");
            Equal(SetupIssue.None, SetupProbe.Inspect(probeSteam, markedShadow, probeBackup).ShadowIssue,
                "有归属标记的目录不再被判为填错（也绝不覆盖已有标记）");

            // v1.1.24 补：老版本影子根（无标记）必须与引擎的认领判据说同样的话，
            // 否则老用户一升级就弹一次没有根据的「路径修复」。
            var legacyShadow = Path.Combine(root, "probe-legacy-shadow");
            Directory.CreateDirectory(Path.Combine(legacyShadow, "12345"));
            Equal(SetupIssue.None, SetupProbe.Inspect(probeSteam, legacyShadow, probeBackup).ShadowIssue,
                "有数字子目录、无标记的老影子根不被判为陌生（升级不弹假警报）");

            var legacyIndexShadow = Path.Combine(root, "probe-legacy-index");
            Directory.CreateDirectory(legacyIndexShadow);
            File.WriteAllText(Path.Combine(legacyIndexShadow, "index.json"), "{}");
            Equal(SetupIssue.None, SetupProbe.Inspect(probeSteam, legacyIndexShadow, probeBackup).ShadowIssue,
                "只留了 index.json 的老影子根也不被判为陌生");

            var otherDirsShadow = Path.Combine(root, "probe-other-dirs");
            Directory.CreateDirectory(Path.Combine(otherDirsShadow, "我的照片"));
            Equal(SetupIssue.ForeignDirectory, SetupProbe.Inspect(probeSteam, otherDirsShadow, probeBackup).ShadowIssue,
                "只有普通名字子目录的目录仍判陌生（不是影子根也不许往里搬）");

            Equal("不能直接用磁盘根目录，请另建一个子目录", DashboardText.SetupIssueText(SetupIssue.DriveRoot),
                "问题码 DriveRoot 文案");
            Equal("目录里已有其他内容且没有本程序的标记，可能填错了路径", DashboardText.SetupIssueText(SetupIssue.ForeignDirectory),
                "问题码 ForeignDirectory 文案");

            // ---- ACF 两节按 id 合并：WorkshopItemsInstalled 只列一部分时，另一半要从 WorkshopItemDetails 补齐 ----
            var acfRoot = Path.Combine(root, "acf-merge");
            var acfWorkshop = Path.Combine(acfRoot, "steamapps", "workshop");
            Directory.CreateDirectory(acfWorkshop);
            File.WriteAllText(Path.Combine(acfWorkshop, "appworkshop_431960.acf"),
                "\"AppWorkshop\"\n{\n" +
                "  \"WorkshopItemsInstalled\"\n  {\n" +
                "    \"11\" { \"size\" \"100\" \"timeupdated\" \"111\" }\n" +
                "  }\n" +
                "  \"WorkshopItemDetails\"\n  {\n" +
                "    \"11\" { \"timeupdated\" \"999\" }\n" +
                "    \"22\" { \"timeupdated\" \"222\" }\n" +
                "  }\n}\n");
            var merged = SteamWorkshop.ReadInstalledItems(Path.Combine(acfWorkshop, "appworkshop_431960.acf"));
            Equal(2, merged.Count, "ACF 两节的 id 合并后共两张");
            Equal<string?>("111", merged[11], "前一节的时间戳不被后一节覆盖");
            Equal<string?>("222", merged[22], "只出现在后一节的 id 也被读到（旧实现会漏）");

            // ---- 扫描完整性：读不到的库必须如实报告，而不是静默跳过 ----
            var scanRoot = Path.Combine(root, "scan");
            var scanLib1 = Path.Combine(scanRoot, "lib1");
            var scanLib2 = Path.Combine(scanRoot, "lib2");
            Directory.CreateDirectory(scanLib1);
            Directory.CreateDirectory(scanLib2);
            WriteLibraries(scanLib1, scanLib1, scanLib2);
            CreateContent(scanLib1, 51);
            CreateContent(scanLib2, 52);
            var complete = SteamWorkshop.Scan(431960, scanLib1, log);
            Check(complete.Complete, "两库都读得到时报告扫描完整");
            Equal(2, complete.Items.Count, "完整扫描读到两张");
            Equal(0, complete.SkippedLibraries.Count, "完整扫描没有跳过的库");

            var scanContent2 = Path.Combine(scanLib2, "steamapps", "workshop", "content", "431960");
            var scanAway = Path.Combine(scanLib2, "content-away");
            Directory.Move(scanContent2, scanAway);
            var incomplete = SteamWorkshop.Scan(431960, scanLib1, log);
            Check(!incomplete.Complete, "有一个库的内容目录读不到时报告扫描不完整");
            Equal(1, incomplete.Items.Count, "只读到还能读的那一库");
            Equal(1, incomplete.SkippedLibraries.Count, "不完整时点名跳过了一个库");
            Check(incomplete.SkippedLibraries[0].Contains(scanLib2, StringComparison.OrdinalIgnoreCase),
                "跳过的原因里带着那个库的路径");

            Directory.CreateDirectory(scanContent2);
            var emptyContent = SteamWorkshop.Scan(431960, scanLib1, log);
            Check(emptyContent.Complete, "内容目录还在但为空仍算完整（用户清空订阅是正常状态，影子要能被回收）");
            Directory.Delete(scanContent2, false);
            Directory.Move(scanAway, scanContent2);

            // v1.1.25：ACF 里还列着作品、内容目录却没了 → 必须仍判不完整（底线：宁可不回收，不能误备份）。
            var scanAcf2 = Path.Combine(scanLib2, "steamapps", "workshop", "appworkshop_431960.acf");
            Directory.Move(scanContent2, scanAway);
            WriteAcf(scanLib2, new uint[] { 52 });
            var acfOnly = SteamWorkshop.Scan(431960, scanLib1, log);
            Check(!acfOnly.Complete, "有 ACF 却没有内容目录时仍判扫描不完整");
            Check(acfOnly.SkippedLibraries.Any(s => s.Contains(scanLib2, StringComparison.OrdinalIgnoreCase)),
                "跳过的原因里点名那个有 ACF 的库");

            // 内容目录为空、ACF 里却还列着作品：ACF 的条目滞后于内容删除（Steam 删完内容时往往还留着 id），
            // 拿它当"内容被吞了"的证据会让每次正常删除都永久关掉孤儿回收，所以仍判完整。
            Directory.CreateDirectory(scanContent2);
            var emptyWithAcf = SteamWorkshop.Scan(431960, scanLib1, log);
            Check(emptyWithAcf.Complete, "内容目录为空但 ACF 还有条目时仍算完整（ACF 滞后不等于内容被吞）");

            // 收拾干净：删掉 ACF 与空内容目录，把真内容放回去，后面的用例仍是"两库完整"。
            File.Delete(scanAcf2);
            Directory.Delete(scanContent2, false);
            Directory.Move(scanAway, scanContent2);

            var goneLib = Path.Combine(scanRoot, "lib-gone");
            WriteLibraries(scanLib1, scanLib1, goneLib);
            var resolved = SteamWorkshop.ResolveLibraries(scanLib1, log);
            Equal(1, resolved.Missing.Count, "库配置里声明了但不存在的库被单独记下");
            Check(SteamWorkshop.Scan(431960, scanLib1, log).SkippedLibraries.Count > 0,
                "声明的库读不到时扫描也不完整");

            // ---- 整轮门控：扫描不完整就只补建、绝不回收孤儿影子；扫描完整才回收 ----
            var gateRoot = Path.Combine(root, "gate");
            var gateSteam = Path.Combine(gateRoot, "lib1");
            Directory.CreateDirectory(gateSteam);
            CreateContent(gateSteam, 333);
            WriteAcf(gateSteam, new uint[] { 333 });
            WriteLibraries(gateSteam, gateSteam);
            var gateLogPath = Path.Combine(gateSteam, "logs", "workshop_log.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(gateLogPath)!);
            File.WriteAllText(gateLogPath, "");

            var gateConfig = new AppConfig
            {
                SteamPath = gateSteam,
                ShadowRoot = Path.Combine(gateRoot, "shadow"),
                BackupRoot = Path.Combine(gateRoot, "backup"),
                PollSeconds = 1,
                Notify = false
            };
            // 预置一个「内容已经不在了、也没有日志记录」的孤儿影子 999。
            var orphan = Path.Combine(gateConfig.ShadowRoot, "999");
            Directory.CreateDirectory(orphan);
            File.WriteAllText(Path.Combine(orphan, "wallpaper.png"), "precious");

            var gateEngine = new GuardEngine(gateConfig, new Logger(Path.Combine(gateRoot, "logs")), new TestNotifier(),
                Path.Combine(gateRoot, "state.json"));
            try
            {
                var gateContent = Path.Combine(gateSteam, "steamapps", "workshop", "content", "431960");
                var gateAway = Path.Combine(gateSteam, "content-away");
                Directory.Move(gateContent, gateAway);
                var skippedRound = gateEngine.ReconcileAsync().GetAwaiter().GetResult();
                Check(Directory.Exists(orphan), "扫描不完整时孤儿影子原地不动");
                Equal(0, skippedRound.Backups, "扫描不完整时一张都不备份");
                Check(!Directory.Exists(Path.Combine(gateConfig.BackupRoot, "999")), "扫描不完整时没有产生误备份目录");

                Directory.Move(gateAway, gateContent);
                var completeRound = gateEngine.ReconcileAsync().GetAwaiter().GetResult();
                Equal(1, completeRound.Backups, "扫描完整后该回收的孤儿影子照旧被搬进备份");
                Check(!Directory.Exists(orphan), "回收后影子目录已迁走");
                Check(File.Exists(Path.Combine(gateConfig.BackupRoot, "999", "wallpaper.png")),
                    "回收的内容完整落在备份目录里");
            }
            finally
            {
                gateEngine.StopAsync().GetAwaiter().GetResult();
            }

            // ---- v1.2.1：刷屏告警降噪（刷新失败退避 + 同一组提示去重） ----
            Section("P17 v1.2.1 刷新失败退避与告警去重");

            // 刷新失败后的重排延迟：指数退避，上限 5 分钟。旧实现固定 10 秒，永远重排。
            Equal(10, GuardEngine.RefreshBackoffSeconds(10, 1), "退避：第一次失败按基础延迟重排");
            Equal(20, GuardEngine.RefreshBackoffSeconds(10, 2), "退避：第二次失败延迟翻倍");
            Equal(40, GuardEngine.RefreshBackoffSeconds(10, 3), "退避：第三次失败再翻倍");
            Equal(300, GuardEngine.RefreshBackoffSeconds(10, 10), "退避：有上限，不会无限翻倍");
            Equal(300, GuardEngine.RefreshBackoffSeconds(3600, 1), "退避：基础延迟本身超上限时也压到上限");
            Equal(1, GuardEngine.RefreshBackoffSeconds(0, 1), "退避：基础延迟为 0 时抬到 1 秒");
            Equal(1, GuardEngine.RefreshBackoffSeconds(-5, 1), "退避：基础延迟为负也抬到 1 秒");

            // 同一组提示的闸门：同内容 30 分钟内只写一次，内容变了立刻写，超过 30 分钟重提醒一次。
            var gate = new ScanWarningGate();
            var t0 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            Check(gate.ShouldLog("A", t0), "闸门：第一次提示照常写");
            Check(!gate.ShouldLog("A", t0.AddMinutes(1)), "闸门：同样的提示 30 分钟内不再写");
            Check(gate.ShouldLog("B", t0.AddMinutes(1)), "闸门：提示内容变了立刻写（换了一个读不到的库）");
            Check(!gate.ShouldLog("B", t0.AddMinutes(29)), "闸门：新提示同样去重");
            Check(gate.ShouldLog("B", t0.AddMinutes(31)), "闸门：同样的提示超过 30 分钟再提醒一次");
            gate.Reset();
            Check(gate.ShouldLog("B", t0.AddMinutes(32)), "闸门：Reset 后立刻重新提示");

            // 端到端：内容目录不存在的刷新失败只记一条 WARN。
            // 旧实现每轮轮询（默认 2 秒）都把失败条目重排成「10 秒后重试」，于是每 10 秒刷一条，
            // 12-12 当天实测 71 条；真实日志里 3087036699 就是这么刷出来的。
            var noiseSteam = Path.Combine(root, "noise-steam");
            var noiseConfig = new AppConfig
            {
                SteamPath = noiseSteam,
                ShadowRoot = Path.Combine(root, "noise-shadow"),
                BackupRoot = Path.Combine(root, "noise-backup")
            };
            Directory.CreateDirectory(noiseSteam);
            WriteAcf(noiseSteam, new uint[] { 909 });
            CreateContent(noiseSteam, 909);

            var noiseLog = new Logger(Path.Combine(root, "noise-logs"));
            var noiseEngine = new GuardEngine(noiseConfig, noiseLog, new TestNotifier(),
                Path.Combine(root, "noise-state.json"));
            try
            {
                Directory.Delete(Path.Combine(noiseSteam, "steamapps", "workshop", "content", "431960", "909"), true);
                noiseEngine.HandleEventAsync(
                    new WorkshopLogEvent(LogEventKind.ChangedCached, 909, null, "", 1, null)).GetAwaiter().GetResult();
                for (var round = 0; round < 3; round++)
                    Equal(1, noiseEngine.ProcessPendingUpdatesAsync(force: true).GetAwaiter().GetResult(),
                        "刷新失败时待办留着，每一轮仍被处理一次");
                var noiseText = File.ReadAllText(noiseLog.CurrentLogPath);
                Equal(1, noiseText.Split('\n').Count(l => l.Contains("工坊更新无法刷新：909", StringComparison.Ordinal)),
                    "同一张刷新失败只记一条 WARN（不再每 10 秒刷屏）");
            }
            finally
            {
                noiseEngine.StopAsync().GetAwaiter().GetResult();
            }

            // ---- v1.1.25 审计修复（引擎侧） ----
            Section("P17 v1.1.25 审计修复（引擎侧）");

            var a1 = new WorkshopLogEvent(LogEventKind.ChangedCached, 1, null, "", 1, null) { LineEnd = 40 };
            var a2 = new WorkshopLogEvent(LogEventKind.ChangedCached, 2, null, "", 2, null) { LineEnd = 90 };
            var a3 = new WorkshopLogEvent(LogEventKind.ChangedCached, 3, null, "", 3, null) { LineEnd = 120 };
            var listed = new[] { a1, a2, a3 };

            // 取消时「已处理到哪」：一条没处理就原地不动，全处理完用读取结果给的偏移，
            // 处理了一部分只用最后一条已处理事件的行尾——重启后既不会重放已备份的，也不会跳过没处理的。
            Equal(7L, GuardEngine.AdvanceOffsetByEvents(listed, 7, 150, 0), "取消时一条没处理：偏移保持原样");
            Equal(150L, GuardEngine.AdvanceOffsetByEvents(listed, 7, 150, 3), "取消时全部处理完：用读取结果给的偏移");
            Equal(90L, GuardEngine.AdvanceOffsetByEvents(listed, 7, 150, 2), "取消时处理了两条：偏移停在第 2 条行尾");
            // LineEnd 为 0（理论上不会发生）时退回原偏移：宁可重放也不跳事件。
            var noLineEnd = new[]
            {
                new WorkshopLogEvent(LogEventKind.ChangedCached, 4, null, "", 4, null),
                new WorkshopLogEvent(LogEventKind.ChangedCached, 5, null, "", 5, null) { LineEnd = 200 }
            };
            Equal(7L, GuardEngine.AdvanceOffsetByEvents(noLineEnd, 7, 250, 1),
                "取消时拿不到行结束偏移：宁可重放也不跳事件");

            // 暂停期间排队的对账不该动影子（v1.1.25 审计 P2 #9）；用户亲手点的对账例外。
            var pauseSteam = Path.Combine(root, "pause-steam");
            var pauseConfig = new AppConfig
            {
                SteamPath = pauseSteam,
                ShadowRoot = Path.Combine(root, "pause-shadow"),
                BackupRoot = Path.Combine(root, "pause-backup")
            };
            Directory.CreateDirectory(pauseSteam);
            WriteAcf(pauseSteam, new uint[] { 808 });
            CreateContent(pauseSteam, 808);

            var pauseEngine = new GuardEngine(pauseConfig, new Logger(Path.Combine(root, "pause-logs")),
                new TestNotifier(), Path.Combine(root, "pause-state.json"));
            try
            {
                pauseEngine.Pause(TimeSpan.FromMinutes(5));
                var skippedReconcile = pauseEngine.ReconcileAsync().GetAwaiter().GetResult();
                Equal(0, skippedReconcile.ShadowsBuilt, "暂停期间排队的对账被跳过（一张都不建）");
                Check(!Directory.Exists(Path.Combine(pauseConfig.ShadowRoot, "808")), "暂停期间没有建出影子");

                var manualReconcile = pauseEngine.ReconcileAsync(ignorePause: true).GetAwaiter().GetResult();
                Equal(1, manualReconcile.ShadowsBuilt, "用户亲手点的对账在暂停期间照常执行");
                Check(Directory.Exists(Path.Combine(pauseConfig.ShadowRoot, "808")), "手动对账建出了影子");

                pauseEngine.Resume("自检恢复");

                // 刷新失败不能把待办摘掉（v1.1.25 审计 P2 #3）：内容目录暂时读不到时，
                // 旧实现先 TryRemove 再刷新，这条待办永久消失、影子永远停在旧版本。
                Directory.Delete(Path.Combine(pauseSteam, "steamapps", "workshop", "content", "431960", "808"), true);
                pauseEngine.HandleEventAsync(
                    new WorkshopLogEvent(LogEventKind.ChangedCached, 808, null, "", 1, null)).GetAwaiter().GetResult();
                Equal(1, pauseEngine.ProcessPendingUpdatesAsync(force: true).GetAwaiter().GetResult(), "刷新失败时这一条仍被处理一次");
                Equal(1, pauseEngine.ProcessPendingUpdatesAsync(force: true).GetAwaiter().GetResult(), "刷新失败后待办留着，下一轮还会重试");
            }
            finally
            {
                pauseEngine.StopAsync().GetAwaiter().GetResult();
            }
        }
        finally
        {
            Cleanup(root);
        }
    }

    private static string NewTemp()
    {
        var path = Path.Combine(Directory.GetCurrentDirectory(), ".test-temp", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void Cleanup(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // 测试清理失败不改变测试结果。
        }
    }

    private static void Section(string name) => Console.WriteLine($"== {name} ==");

    private static void Check(bool condition, string message)
    {
        _checks++;
        if (condition)
        {
            Console.WriteLine($"  OK   {message}");
            return;
        }

        _failures++;
        Console.WriteLine($"  FAIL {message}");
    }

    private static void Equal<T>(T expected, T actual, string message)
    {
        Check(EqualityComparer<T>.Default.Equals(expected, actual), $"{message}（期望 {expected}，实际 {actual}）");
    }
}
