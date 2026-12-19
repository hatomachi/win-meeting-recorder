using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NAudio.Wave;
using WinMeetingRecorder.Ai;
using WinMeetingRecorder.Audio;
using WinMeetingRecorder.Box;
using WinMeetingRecorder.Config;
using WinMeetingRecorder.GitLab;
using WinMeetingRecorder.Logging;
using WinMeetingRecorder.Screen;
using WinMeetingRecorder.Spool;
using WinMeetingRecorder.Tray;
using WinMeetingRecorder.Ui;
using WinMeetingRecorder.Whisper;
using WinMeetingRecorder.Workflow;

namespace WinMeetingRecorder;

public static class Program
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AttachConsole(uint dwProcessId);
    private const uint ATTACH_PARENT_PROCESS = 0xFFFFFFFF;

    [STAThread]
    public static async Task Main(string[] args)
    {
        // ブラウザ自動オープン抑制フラグ判定
        bool noBrowser = args.Any(a => a.Equals("--no-browser", StringComparison.OrdinalIgnoreCase) || a.Equals("-nb", StringComparison.OrdinalIgnoreCase));
        var nonFlagArgs = args.Where(a => !a.Equals("--no-browser", StringComparison.OrdinalIgnoreCase) && !a.Equals("-nb", StringComparison.OrdinalIgnoreCase)).ToArray();

        // CLIモード判定
        if (nonFlagArgs.Length > 0)
        {
            if (AttachConsole(ATTACH_PARENT_PROCESS))
            {
                var stdOut = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
                Console.SetOut(stdOut);
                var stdErr = new StreamWriter(Console.OpenStandardError()) { AutoFlush = true };
                Console.SetError(stdErr);
            }

            var command = nonFlagArgs[0].ToLowerInvariant();

            if (command == "--list-devices" || command == "-l")
            {
                Console.WriteLine("========================================");
                Console.WriteLine(" 🎙️ 利用可能なオーディオデバイス一覧");
                Console.WriteLine("========================================");
                
                Console.WriteLine("\n[再生デバイス (スピーカー / Loopback対象)]");
                var playbacks = DeviceService.GetPlaybackDevices();
                for (int i = 0; i < playbacks.Count; i++)
                {
                    var d = playbacks[i];
                    Console.WriteLine($"  [{i + 1}] {d.Name} {(d.IsDefault ? "(★既定)" : "")}");
                    Console.WriteLine($"      ID: {d.Id}");
                }

                Console.WriteLine("\n[録音デバイス (マイク入力)]");
                var captures = DeviceService.GetCaptureDevices();
                for (int i = 0; i < captures.Count; i++)
                {
                    var d = captures[i];
                    Console.WriteLine($"  [{i + 1}] {d.Name} {(d.IsDefault ? "(★既定)" : "")}");
                    Console.WriteLine($"      ID: {d.Id}");
                }

                Console.WriteLine("\n========================================");
                return;
            }

            if (command == "--list-screens" || command == "-ls")
            {
                Console.WriteLine("========================================");
                Console.WriteLine(" 🖥️ 利用可能なディスプレイ一覧 (Phase 2)");
                Console.WriteLine("========================================");
                
                var screens = ScreenService.GetScreens();
                for (int i = 0; i < screens.Count; i++)
                {
                    var s = screens[i];
                    Console.WriteLine($"  [{s.Index}] {s.Name} {(s.IsPrimary ? "(★既定/プライマリ)" : "")}");
                    Console.WriteLine($"      解像度: {s.Bounds.Width}x{s.Bounds.Height} at ({s.Bounds.X}, {s.Bounds.Y})");
                }

                var virtualDesk = ScreenService.GetVirtualDesktop();
                Console.WriteLine($"\n  [-1] {virtualDesk.Name}");
                Console.WriteLine($"      解像度: {virtualDesk.Bounds.Width}x{virtualDesk.Bounds.Height} at ({virtualDesk.Bounds.X}, {virtualDesk.Bounds.Y})");

                Console.WriteLine("\n========================================");
                return;
            }

            if (command == "--test-audio" || command == "-t")
            {
                int durationSec = 10;
                if (args.Length > 1 && int.TryParse(args[1], out var parsedSec))
                {
                    durationSec = parsedSec;
                }

                string outputFile = args.Length > 2 ? args[2] : "test_mixed.wav";
                outputFile = Path.GetFullPath(outputFile);

                Console.WriteLine("========================================");
                Console.WriteLine(" 🎙️ 音声合成テスト録音モード (Phase 1)");
                Console.WriteLine("========================================");
                Console.WriteLine($"録音時間目標: {durationSec} 秒");
                Console.WriteLine($"出力ファイル: {outputFile}");
                Console.WriteLine("スピーカーから音楽や動画を流しつつ、マイクで話してください...");
                Console.WriteLine("----------------------------------------");

                using var engine = new AudioEngine();
                try
                {
                    engine.StartRecording(outputFile);
                    Console.WriteLine("🔴 録音開始中...");

                    for (int i = durationSec; i > 0; i--)
                    {
                        Console.Write($"\r残り時間: {i} 秒   ");
                        Thread.Sleep(1000);
                    }
                    Console.WriteLine();

                    Console.WriteLine("⏹️ 録音停止中 & ファイル確定中...");
                    engine.StopRecordingAsync().GetAwaiter().GetResult();

                    var fileInfo = new FileInfo(outputFile);
                    Console.WriteLine($"✅ 録音完了！");
                    Console.WriteLine($"   ファイルサイズ: {fileInfo.Length / 1024.0:F1} KB");
                    Console.WriteLine($"   パス: {outputFile}");

                    try
                    {
                        using var reader = new AudioFileReader(outputFile);
                        Console.WriteLine($"   実録音時間: {reader.TotalTime.TotalSeconds:F2} 秒 (目標: {durationSec} 秒)");
                    }
                    catch { /* ignore */ }

                    Console.WriteLine("手元Windows機でこのWAVファイルを再生し、音割れやピッチ異常がないか確認してください。");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ エラーが発生しました: {ex.Message}");
                    Console.WriteLine(ex.StackTrace);
                }

                return;
            }

            if (command == "--test-mp3")
            {
                string inputWav = args.Length > 1 ? args[1] : "test_mixed.wav";
                string outputMp3 = args.Length > 2 ? args[2] : Path.ChangeExtension(inputWav, ".mp3");
                inputWav = Path.GetFullPath(inputWav);
                outputMp3 = Path.GetFullPath(outputMp3);

                Console.WriteLine("========================================");
                Console.WriteLine(" 🎵 音声MP3軽量化テスト (Phase 6A)");
                Console.WriteLine("========================================");
                Console.WriteLine($"入力WAV: {inputWav}");
                Console.WriteLine($"出力MP3: {outputMp3}");
                Console.WriteLine("変換仕様: 24000Hz, Mono (1ch), 64kbps");
                Console.WriteLine("----------------------------------------");

                if (!File.Exists(inputWav))
                {
                    Console.WriteLine($"❌ 入力WAVファイルが存在しません: {inputWav}");
                    return;
                }

                var sw = Stopwatch.StartNew();
                var result = AudioConverter.ConvertWavToMp3(inputWav, outputMp3, targetSampleRate: 24000, targetChannels: 1, desiredBitRate: 64000);
                sw.Stop();

                if (result.Success)
                {
                    Console.WriteLine("✅ MP3変換成功！");
                    Console.WriteLine($"   元サイズ:     {result.OriginalSizeBytes / 1024.0:F1} KB");
                    Console.WriteLine($"   変換後サイズ: {result.CompressedSizeBytes / 1024.0:F1} KB");
                    Console.WriteLine($"   削減率:       {result.CompressionRatioPercent:F1} %");
                    Console.WriteLine($"   所要時間:     {sw.ElapsedMilliseconds} ms");
                    Console.WriteLine($"   パス:         {outputMp3}");
                }
                else
                {
                    Console.WriteLine($"❌ MP3変換失敗: {result.ErrorMessage}");
                }
                Console.WriteLine("========================================");
                return;
            }

            if (command == "--test-screen" || command == "-ts")
            {
                int durationSec = 10;
                int monitorIdx = 0;
                string outputDir = "test_screen_out";

                if (args.Length > 1 && int.TryParse(args[1], out var p1)) durationSec = p1;
                if (args.Length > 2 && int.TryParse(args[2], out var p2)) monitorIdx = p2;
                if (args.Length > 3) outputDir = args[3];

                outputDir = Path.GetFullPath(outputDir);

                Console.WriteLine("========================================");
                Console.WriteLine(" 🖥️ 画面キャプチャ＆変化検知テスト (Phase 2)");
                Console.WriteLine("========================================");
                Console.WriteLine($"監視時間: {durationSec} 秒");
                Console.WriteLine($"対象モニタ: {monitorIdx}");
                Console.WriteLine($"出力ディレクトリ: {outputDir}");
                Console.WriteLine("スライドをめくったり、ウィンドウを動かしてみてください...");
                Console.WriteLine("----------------------------------------");

                using var engine = new ScreenCaptureEngine();
                try
                {
                    engine.OnCaptured += (evt) =>
                    {
                        string diffText = evt.Reason == "phash" ? $"ハミング距離: {evt.Diff:F0}" : $"差分: {evt.Diff * 100:F1}%";
                        Console.WriteLine($"📸 撮影検知! [{evt.Timestamp:HH:mm:ss}] 原因: {evt.Reason} ({diffText}) -> {Path.GetFileName(evt.FilePath)}");
                    };

                    var options = new ScreenCaptureOptions
                    {
                        MonitorIndex = monitorIdx,
                        CheckIntervalMs = 5000,
                        MinIntervalSec = 2,
                        MaxIntervalSec = 0,
                        DiffAlgorithm = "phash",
                        PhashThreshold = 5,
                        JpegQuality = 80L
                    };

                    engine.StartCapture(outputDir, options);
                    Console.WriteLine("🟢 画面監視中...");

                    for (int i = durationSec; i > 0; i--)
                    {
                        Console.Write($"\r残り時間: {i} 秒 (撮影済み: {engine.CapturedCount} 枚)   ");
                        Thread.Sleep(1000);
                    }
                    Console.WriteLine();

                    Console.WriteLine("⏹️ 監視停止中...");
                    engine.StopCaptureAsync().GetAwaiter().GetResult();

                    Console.WriteLine("========================================");
                    Console.WriteLine("✅ 画面キャプチャテスト完了！");
                    Console.WriteLine($"   撮影枚数: {engine.CapturedCount} 枚");
                    Console.WriteLine($"   保存先ディレクトリ: {Path.Combine(outputDir, "images")}");
                    Console.WriteLine("========================================");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ エラーが発生しました: {ex.Message}");
                    Console.WriteLine(ex.StackTrace);
                }

                return;
            }

            if (command == "--test-gitlab")
            {
                var configService = new ConfigService();
                var gitLabService = new GitLabService();
                var config = configService.LoadConfig().GitLab;

                if (args.Length > 3)
                {
                    config.ServerUrl = args[1];
                    config.ProjectId = args[2];
                    config.PersonalAccessToken = args[3];
                }

                Console.WriteLine("========================================");
                Console.WriteLine(" 🦊 GitLab API 接続テスト (Phase 4)");
                Console.WriteLine("========================================");
                Console.WriteLine($"URL: {config.ServerUrl}");
                Console.WriteLine($"Project: {config.ProjectId}");
                Console.WriteLine($"Token: {(string.IsNullOrEmpty(config.PersonalAccessToken) ? "(未設定)" : "******")}");
                Console.WriteLine("----------------------------------------");

                var testResult = gitLabService.TestConnectionAsync(config).GetAwaiter().GetResult();
                if (testResult.Success)
                {
                    Console.WriteLine($"✅ {testResult.Message}");
                    Console.WriteLine($"   プロジェクト名: {testResult.ProjectName}");
                    Console.WriteLine($"   デフォルトブランチ: {testResult.DefaultBranch}");
                    Console.WriteLine($"   WebURL: {testResult.WebUrl}");
                }
                else
                {
                    Console.WriteLine($"❌ {testResult.Message}");
                }
                Console.WriteLine("========================================");
                return;
            }

            if (command == "--test-whisper")
            {
                var configService = new ConfigService();
                var whisperService = new WhisperService();
                var config = configService.LoadConfig().Whisper;

                if (args.Length > 1) config.BaseUrl = args[1];
                string audioFile = args.Length > 2 ? args[2] : "test_3s.mp3";
                if (args.Length > 3) config.ApiKey = args[3];

                audioFile = Path.GetFullPath(audioFile);

                Console.WriteLine("========================================");
                Console.WriteLine(" 🎙️ OpenAI Whisper API 文字起こしテスト (Phase 6B)");
                Console.WriteLine("========================================");
                Console.WriteLine($"Base URL: {config.BaseUrl}");
                Console.WriteLine($"音声ファイル: {audioFile}");
                Console.WriteLine($"モデル: {config.Model}");
                Console.WriteLine($"言語: {config.Language}");
                Console.WriteLine("----------------------------------------");

                Console.WriteLine("1. サーバー疎通テスト実行中...");
                var testResult = whisperService.TestConnectionAsync(config).GetAwaiter().GetResult();
                if (testResult.Success)
                {
                    Console.WriteLine($"✅ {testResult.Message}");
                }
                else
                {
                    Console.WriteLine($"⚠️ 疎通警告: {testResult.Message}");
                }

                if (File.Exists(audioFile))
                {
                    Console.WriteLine("\n2. 音声文字起こし (POST /v1/audio/transcriptions) 送信中...");
                    var trResult = whisperService.TranscribeAudioAsync(audioFile, config).GetAwaiter().GetResult();
                    if (trResult.Success)
                    {
                        Console.WriteLine($"✅ 文字起こし成功！");
                        Console.WriteLine($"   セグメント数: {trResult.SegmentCount}");
                        Console.WriteLine($"   所要時間:     {trResult.ElapsedMilliseconds} ms");
                        Console.WriteLine($"   保存先:       {trResult.TranscriptFilePath}");
                        Console.WriteLine("\n[認識テキスト全文]");
                        Console.WriteLine(trResult.Text);

                        if (trResult.Response?.Segments.Count > 0)
                        {
                            Console.WriteLine("\n[各セグメント]");
                            foreach (var s in trResult.Response.Segments)
                            {
                                Console.WriteLine($"  [{s.Start:F1}s - {s.End:F1}s] {s.Text}");
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine($"❌ 文字起こし失敗: {trResult.Message}");
                    }
                }
                else
                {
                    Console.WriteLine($"⚠️ 指定された音声ファイルが見つからないため、文字起こし実行はスキップしました: {audioFile}");
                }

                Console.WriteLine("========================================");
                return;
            }

            if (command == "--pending-spool")
            {
                var spool = new SpoolService();
                var pendings = spool.GetPendingSessions();
                Console.WriteLine("========================================");
                Console.WriteLine($" 📁 保管中の未送信スプール一覧 ({pendings.Count} 件)");
                Console.WriteLine("========================================");
                foreach (var p in pendings)
                {
                    Console.WriteLine($"  [{p.SessionId}] {p.CreatedAt:yyyy-MM-dd HH:mm:ss} | スクショ: {p.ScreenshotCount}枚 | 音声: {(p.HasAudio ? "あり" : "なし")} | MP3: {(p.HasMp3 ? "あり" : "なし")} | 文字起こし: {(p.HasTranscript ? "済" : "未")} | サイズ: {p.TotalSizeBytes / (1024.0 * 1024.0):F1} MB");
                    Console.WriteLine($"      パス: {p.DirectoryPath}");
                }
                Console.WriteLine("========================================");
                return;
            }

            if (command == "--test-ai")
            {
                var configService = new ConfigService();
                var promptService = new PromptService();
                var aiService = new AiService(promptService);
                var config = configService.LoadConfig().Ai;
                if (nonFlagArgs.Length > 1) config.Engine = nonFlagArgs[1];

                Console.WriteLine("========================================");
                Console.WriteLine(" 🤖 AI CLI 接続テスト (Phase 7A)");
                Console.WriteLine("========================================");
                Console.WriteLine($"Engine:     {config.Engine}");
                Console.WriteLine($"Model:      {(string.IsNullOrEmpty(config.Model) ? "(既定)" : config.Model)}");
                Console.WriteLine($"PromptFile: {promptService.ActivePromptFilePath}");
                Console.WriteLine("----------------------------------------");

                var status = aiService.CheckStatusAsync(config).GetAwaiter().GetResult();
                if (status.Available)
                {
                    Console.WriteLine($"✅ {config.Engine} CLI 利用可能！");
                    Console.WriteLine($"   パス:       {status.CommandPath}");
                    Console.WriteLine($"   バージョン: {status.Version}");
                }
                else
                {
                    Console.WriteLine($"❌ {config.Engine} CLI 利用不可: {status.Error}");
                }
                Console.WriteLine("========================================");
                return;
            }

            if (command == "--help" || command == "-h")
            {
                Console.WriteLine("========================================");
                Console.WriteLine(" 🎙️ WinMeetingRecorder ヘルプ");
                Console.WriteLine("========================================");
                Console.WriteLine("引数なしで実行すると、タスクトレイに常駐し Web UI (http://0.0.0.0:5000) が起動します。\n");
                Console.WriteLine("CLIコマンド一覧:");
                Console.WriteLine("  --list-devices, -l             : オーディオ入出力デバイス一覧を表示");
                Console.WriteLine("  --list-screens, -ls            : ディスプレイ一覧を表示");
                Console.WriteLine("  --test-audio, -t [秒数] [出力パス] : 音声合成（相手の声＋マイク）テスト録音");
                Console.WriteLine("  --test-mp3 [WAVパス] [MP3パス] : 音声MP3軽量化 (24kHz Mono 64kbps) テスト");
                Console.WriteLine("  --test-screen, -ts [秒数] [モニタIndex] [出力先] : 画面変化検知スクショテスト");
                Console.WriteLine("  --test-gitlab [URL] [Project] [PAT] : GitLab REST API 接続テスト");
                Console.WriteLine("  --test-whisper [BaseUrl] [Audio] [Key] : Whisper API 文字起こしテスト");
                Console.WriteLine("  --test-ai [Engine(copilot/claude)] : AI CLI 接続テスト");
                Console.WriteLine("  --pending-spool                : ローカルスプールに残っている未送信一覧");
                Console.WriteLine("  --no-browser, -nb              : 起動時に既定ブラウザを自動で開かない");
                Console.WriteLine("  --help, -h                     : このヘルプを表示");
                Console.WriteLine("========================================");
                return;
            }
        }

        // ==========================================
        // 通常起動: ASP.NET Core + タスクトレイ常駐
        // ==========================================
        var builder = WebApplication.CreateBuilder(args);

        // DI コンテナ登録
        builder.Services.AddSingleton<ConfigService>();
        builder.Services.AddSingleton<BoxService>();
        builder.Services.AddSingleton<BackendPushService>();
        builder.Services.AddSingleton<PromptService>();
        builder.Services.AddSingleton<AiService>();
        builder.Services.AddSingleton<SpoolService>();
        builder.Services.AddSingleton<GitLabService>();
        builder.Services.AddSingleton<WhisperService>();
        builder.Services.AddSingleton<AudioEngine>();
        builder.Services.AddSingleton<ScreenCaptureEngine>();
        builder.Services.AddSingleton<RecordingWorkflowService>();

        var app = builder.Build();

        // 静的ファイル配信 (フォールバック用)
        app.UseDefaultFiles();
        app.UseStaticFiles();

        // Web UI: 単一exe内蔵HTML配信
        app.MapGet("/", () => Results.Content(IndexHtml.Content, "text/html; charset=utf-8"));
        app.MapGet("/index.html", () => Results.Content(IndexHtml.Content, "text/html; charset=utf-8"));

        // API: 設定の取得
        app.MapGet("/api/config", (ConfigService configService) =>
        {
            return Results.Ok(configService.LoadConfig());
        });

        // API: 設定の保存
        app.MapPost("/api/config", (ConfigService configService, AppConfig newConfig) =>
        {
            configService.SaveConfig(newConfig);
            return Results.Ok(new { message = "設定を保存しました。" });
        });

        // API: Box設定の保存
        app.MapPost("/api/config/box", (ConfigService configService, RecordingWorkflowService workflow, BoxConfigSaveRequest req) =>
        {
            var config = configService.LoadConfig();
            config.Box ??= new BoxConfig();

            if (req.ClientId != null) config.Box.ClientId = req.ClientId.Trim();
            if (req.ClientSecret != null) config.Box.ClientSecret = req.ClientSecret.Trim();
            if (req.SharedFolderId != null) config.Box.SharedFolderId = req.SharedFolderId.Trim();
            if (req.Domain != null) config.Box.Domain = req.Domain.Trim();
            if (req.PersonalFolderName != null)
            {
                var trimmedName = req.PersonalFolderName.Trim();
                if (!string.IsNullOrWhiteSpace(trimmedName) &&
                    !string.Equals(config.Box.PersonalFolderName, trimmedName, StringComparison.Ordinal))
                {
                    config.Box.PersonalFolderName = trimmedName;
                    // フォルダ名設定が変更された場合は次回送信時に再解決させる
                    config.Box.PersonalFolderId = null;
                }
            }
            if (req.DeveloperToken != null) config.Box.DeveloperToken = string.IsNullOrWhiteSpace(req.DeveloperToken) ? null : req.DeveloperToken.Trim();
            if (req.AutoUploadOnStop.HasValue) config.Box.AutoUploadOnStop = req.AutoUploadOnStop.Value;
            if (req.BypassProxy.HasValue) config.Box.BypassProxy = req.BypassProxy.Value;
            if (req.EnablePersonalTheme.HasValue) config.Box.EnablePersonalTheme = req.EnablePersonalTheme.Value;
            if (req.ApiBaseUrl != null) config.Box.ApiBaseUrl = string.IsNullOrWhiteSpace(req.ApiBaseUrl) ? null : req.ApiBaseUrl.Trim();
            if (req.UploadBaseUrl != null) config.Box.UploadBaseUrl = string.IsNullOrWhiteSpace(req.UploadBaseUrl) ? null : req.UploadBaseUrl.Trim();
            if (req.OAuthTokenUrl != null) config.Box.OAuthTokenUrl = string.IsNullOrWhiteSpace(req.OAuthTokenUrl) ? null : req.OAuthTokenUrl.Trim();

            configService.SaveConfig(config);
            if (req.AutoUploadOnStop.HasValue && !workflow.IsRecording)
            {
                workflow.ResetSessionAutoUploadOverride();
            }
            return Results.Ok(new { success = true, message = "Box設定を保存しました。" });
        });

        // API: 後段社内サーバ連携 (PUSH通知 ＆ 自動再キック) 設定の保存
        app.MapPost("/api/config/backend", (ConfigService configService, BackendConfigSaveRequest req) =>
        {
            var config = configService.LoadConfig();
            config.Backend ??= new BackendConfig();

            if (req.PushUrl != null) config.Backend.PushUrl = req.PushUrl.Trim();
            if (req.AuthToken != null) config.Backend.AuthToken = req.AuthToken.Trim();
            if (req.AuthHeaderName != null)
            {
                config.Backend.AuthHeaderName = string.IsNullOrWhiteSpace(req.AuthHeaderName)
                    ? "Authorization"
                    : req.AuthHeaderName.Trim();
            }
            if (req.BypassProxy.HasValue) config.Backend.BypassProxy = req.BypassProxy.Value;
            if (req.IgnoreSslErrors.HasValue) config.Backend.IgnoreSslErrors = req.IgnoreSslErrors.Value;
            if (req.TimeoutSec.HasValue) config.Backend.TimeoutSec = Math.Clamp(req.TimeoutSec.Value, 5, 300);
            if (req.UseDownscopedToken.HasValue) config.Backend.UseDownscopedToken = req.UseDownscopedToken.Value;
            if (req.DownscopeScopes != null)
            {
                config.Backend.DownscopeScopes = string.IsNullOrWhiteSpace(req.DownscopeScopes)
                    ? "base_explorer item_download item_upload item_rename item_delete"
                    : req.DownscopeScopes.Trim();
            }
            if (req.EnableAutoRekick.HasValue) config.Backend.EnableAutoRekick = req.EnableAutoRekick.Value;
            if (req.RekickStaleMinutes.HasValue) config.Backend.RekickStaleMinutes = Math.Max(0, req.RekickStaleMinutes.Value);
            if (req.RekickCheckIntervalMinutes.HasValue) config.Backend.RekickCheckIntervalMinutes = Math.Max(0, req.RekickCheckIntervalMinutes.Value);
            if (req.RekickSharedOwnFilesOnly.HasValue) config.Backend.RekickSharedOwnFilesOnly = req.RekickSharedOwnFilesOnly.Value;

            configService.SaveConfig(config);
            return Results.Ok(new { success = true, message = "後段サーバ連携設定を保存しました。" });
        });

        // API: 後段社内サーバへの疎通テスト
        app.MapPost("/api/backend/test", async (
            ConfigService configService,
            BackendPushService backendPushService,
            BackendConfigSaveRequest? req) =>
        {
            var baseCfg = configService.LoadConfig().Backend;
            var testCfg = new BackendConfig
            {
                PushUrl = req?.PushUrl != null ? req.PushUrl.Trim() : baseCfg.PushUrl,
                AuthToken = req?.AuthToken != null ? req.AuthToken.Trim() : baseCfg.AuthToken,
                AuthHeaderName = !string.IsNullOrWhiteSpace(req?.AuthHeaderName) ? req!.AuthHeaderName.Trim() : baseCfg.AuthHeaderName,
                BypassProxy = req?.BypassProxy ?? baseCfg.BypassProxy,
                IgnoreSslErrors = req?.IgnoreSslErrors ?? baseCfg.IgnoreSslErrors,
                TimeoutSec = req?.TimeoutSec ?? baseCfg.TimeoutSec
            };

            var res = await backendPushService.TestConnectionAsync(testCfg);
            return Results.Ok(res);
        });

        // API: Box親直下に滞留している未処理ZIPの手動検知・再キック実行
        app.MapPost("/api/backend/rekick", async (
            BackendPushService backendPushService,
            BackendRekickRequest? req) =>
        {
            var res = await backendPushService.ScanAndRekickStaleZipsAsync(
                manualTrigger: true,
                ignoreStaleAge: req?.IgnoreStaleAge ?? false,
                triggerReason: "api_manual");
            return Results.Ok(res);
        });

        // API: 画面キャプチャ設定の保存
        app.MapPost("/api/config/screen", (ConfigService configService, ScreenConfigSaveRequest req) =>
        {
            var config = configService.LoadConfig();
            config.Screen ??= new ScreenConfig();

            if (req.CheckIntervalSec.HasValue)
            {
                config.Screen.CheckIntervalMs = Math.Max(1000, req.CheckIntervalSec.Value * 1000);
            }
            else if (req.CheckIntervalMs.HasValue)
            {
                config.Screen.CheckIntervalMs = Math.Max(1000, req.CheckIntervalMs.Value);
            }

            if (req.MaxIntervalSec.HasValue) config.Screen.MaxIntervalSec = Math.Max(0, req.MaxIntervalSec.Value);
            if (!string.IsNullOrWhiteSpace(req.DiffAlgorithm)) config.Screen.DiffAlgorithm = req.DiffAlgorithm;
            if (req.PhashThreshold.HasValue) config.Screen.PhashThreshold = Math.Max(1, req.PhashThreshold.Value);
            if (req.MinIntervalSec.HasValue) config.Screen.MinIntervalSec = Math.Max(1, req.MinIntervalSec.Value);
            if (req.JpegQuality.HasValue) config.Screen.JpegQuality = Math.Clamp(req.JpegQuality.Value, 10, 100);
            if (req.DebounceStabilityMs.HasValue) config.Screen.DebounceStabilityMs = Math.Max(0, req.DebounceStabilityMs.Value);

            configService.SaveConfig(config);
            return Results.Ok(new { success = true, message = "画面キャプチャ設定を保存しました。" });
        });

        // API: Box 認証状態・テーマ情報取得
        app.MapGet("/api/box/status", (BoxService boxService) =>
        {
            return Results.Ok(boxService.GetAuthStatus());
        });

        // API: Box OAuth 2.0 ログイン開始 (ブラウザオープン)
        app.MapPost("/api/box/login", async (BoxService boxService) =>
        {
            try
            {
                var status = await boxService.StartOAuthLoginAsync();
                return Results.Ok(new { success = true, message = "Box認証に成功しました。", status });
            }
            catch (Exception ex)
            {
                return Results.BadRequest(new { success = false, message = ex.Message });
            }
        });

        // API: Box 会議テーマ一覧取得
        app.MapGet("/api/box/themes", async (BoxService boxService) =>
        {
            var themes = await boxService.GetThemesAsync();
            return Results.Ok(themes);
        });

        // API: Box 会議テーマの強制再取得
        app.MapPost("/api/box/themes/refresh", async (BoxService boxService) =>
        {
            var themes = await boxService.GetThemesAsync(forceRefresh: true);
            return Results.Ok(new { success = true, themes, count = themes.Count });
        });

        // API: Box 会議テーマ選択変更
        app.MapPost("/api/box/theme/select", (BoxService boxService, BoxSelectThemeRequest req) =>
        {
            boxService.SelectTheme(req.ThemeId);
            return Results.Ok(boxService.GetAuthStatus());
        });

        // API: 指定セッションを手動で Box へアップロード
        app.MapPost("/api/box/upload", async (
            BoxUploadSessionRequest req,
            SpoolService spool,
            BoxService boxService,
            RecordingWorkflowService workflow) =>
        {
            if (string.IsNullOrWhiteSpace(req.SessionId))
            {
                return Results.BadRequest(new { error = "セッションIDが指定されていません。" });
            }

            var sessionDir = Path.Combine(spool.SpoolBaseDir, req.SessionId);
            if (!Directory.Exists(sessionDir))
            {
                return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {req.SessionId}" });
            }

            var metadata = spool.GetSessionMetadata(sessionDir);
            if (metadata == null)
            {
                return Results.BadRequest(new { error = "セッションメタデータの読み込みに失敗しました。" });
            }

            workflow.UpdateProgress("uploading", $"BoxへZIP圧縮・アップロード準備中: {req.SessionId}", 25);
            var result = await boxService.UploadSessionAsync(
                sessionDir, 
                metadata, 
                req.ThemeId,
                onProgress: (pct, msg, badge) =>
                {
                    int scaledPct = 25 + (int)(Math.Clamp(pct, 0, 100) * 0.70);
                    string phase = pct >= 90 ? "verifying" : "uploading";
                    workflow.UpdateProgress(phase, msg, scaledPct, badge);
                });

            if (result.Success)
            {
                workflow.UpdateProgress("completed", "✅ BoxへのZIPアップロード完了！", 100);
            }
            else
            {
                workflow.UpdateProgress("error", $"❌ アップロード失敗: {result.Message}", 0);
            }

            return Results.Ok(result);
        });

        // API: GitLab 接続テスト
        app.MapPost("/api/gitlab/test", async (GitLabService gitLabService, GitLabConfig config) =>
        {
            var result = await gitLabService.TestConnectionAsync(config);
            return Results.Ok(result);
        });

        // API: Whisper 接続テスト
        app.MapPost("/api/whisper/test", async (WhisperService whisperService, WhisperConfig config) =>
        {
            var result = await whisperService.TestConnectionAsync(config);
            return Results.Ok(result);
        });

        // API: 指定セッションを手動で Whisper 文字起こし実行
        app.MapPost("/api/whisper/transcribe", async (
            SessionTranscribeRequest req,
            SpoolService spool,
            WhisperService whisperService,
            ConfigService configService) =>
        {
            if (string.IsNullOrWhiteSpace(req.SessionId))
            {
                return Results.BadRequest(new { error = "セッションIDが指定されていません。" });
            }

            var config = configService.LoadConfig().Whisper;
            if (!config.IsConfigured)
            {
                return Results.BadRequest(new { error = "Whisperの設定が未完了です。先にBase URLを設定してください。" });
            }

            var sessionDir = Path.Combine(spool.SpoolBaseDir, req.SessionId);
            if (!Directory.Exists(sessionDir))
            {
                return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {req.SessionId}" });
            }

            var metadata = spool.GetSessionMetadata(sessionDir);
            var mp3Path = Path.Combine(sessionDir, "meeting_audio.mp3");
            var wavPath = Path.Combine(sessionDir, "meeting_audio.wav");

            string targetAudio;
            if (File.Exists(mp3Path))
            {
                targetAudio = mp3Path;
            }
            else if (File.Exists(wavPath))
            {
                var conv = AudioConverter.ConvertWavToMp3(wavPath, mp3Path);
                targetAudio = conv.Success ? mp3Path : wavPath;
            }
            else
            {
                return Results.BadRequest(new { error = "セッション内に音声ファイルが存在しません。" });
            }

            var result = await whisperService.TranscribeAudioAsync(targetAudio, config);
            if (result.Success && metadata != null)
            {
                spool.UpdateMetadata(metadata);
            }

            return Results.Ok(result);
        });

        // API: AI CLI 接続テスト
        app.MapPost("/api/ai/test", async (AiService aiService, AiConfig config) =>
        {
            var result = await aiService.CheckStatusAsync(config);
            return Results.Ok(result);
        });

        // API: 議事録プロンプト取得
        app.MapGet("/api/ai/prompt", (PromptService promptService) =>
        {
            return Results.Ok(new
            {
                prompt = promptService.LoadPrompt(),
                filePath = promptService.ActivePromptFilePath
            });
        });

        // API: 議事録プロンプト保存
        app.MapPost("/api/ai/prompt", (PromptService promptService, PromptSaveRequest req) =>
        {
            if (string.IsNullOrWhiteSpace(req.Prompt))
            {
                return Results.BadRequest(new { error = "プロンプト内容が空です。" });
            }
            promptService.SavePrompt(req.Prompt);
            return Results.Ok(new { message = "プロンプトを保存しました。", filePath = promptService.ActivePromptFilePath });
        });

        // API: 指定セッションの議事録手動生成
        app.MapPost("/api/ai/minutes", async (
            SessionMinutesRequest req,
            SpoolService spool,
            AiService aiService,
            ConfigService configService) =>
        {
            if (string.IsNullOrWhiteSpace(req.SessionId))
            {
                return Results.BadRequest(new { error = "セッションIDが指定されていません。" });
            }

            var sessionDir = Path.Combine(spool.SpoolBaseDir, req.SessionId);
            if (!Directory.Exists(sessionDir))
            {
                return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {req.SessionId}" });
            }

            var metadata = spool.GetSessionMetadata(sessionDir);
            if (metadata == null)
            {
                return Results.NotFound(new { error = "メタデータが見つかりません。" });
            }

            var config = configService.LoadConfig().Ai;
            var result = await aiService.GenerateMinutesAsync(metadata, config);
            if (result.Success)
            {
                spool.UpdateMetadata(metadata);
            }

            return Results.Ok(result);
        });

        // API: 議事録チャット修正依頼 (--resume)
        app.MapPost("/api/ai/chat", async (
            AiChatRequest req,
            SpoolService spool,
            AiService aiService,
            ConfigService configService) =>
        {
            if (string.IsNullOrWhiteSpace(req.SessionId))
            {
                return Results.BadRequest(new { error = "セッションIDが指定されていません。" });
            }
            if (string.IsNullOrWhiteSpace(req.Message))
            {
                return Results.BadRequest(new { error = "修正依頼メッセージが空です。" });
            }

            var sessionDir = Path.Combine(spool.SpoolBaseDir, req.SessionId);
            if (!Directory.Exists(sessionDir))
            {
                return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {req.SessionId}" });
            }

            var metadata = spool.GetSessionMetadata(sessionDir);
            if (metadata == null)
            {
                return Results.NotFound(new { error = "メタデータが見つかりません。" });
            }

            var config = configService.LoadConfig().Ai;
            var result = await aiService.ChatReviseAsync(metadata, req.Message, config);
            if (result.Success)
            {
                spool.UpdateMetadata(metadata);
            }

            return Results.Ok(result);
        });

        // API: 議事録 Markdown テキスト取得
        app.MapGet("/api/spool/{sessionId}/minutes", (string sessionId, SpoolService spool) =>
        {
            var sessionDir = Path.Combine(spool.SpoolBaseDir, sessionId);
            var minutesPath = Path.Combine(sessionDir, "MINUTES.md");
            if (!File.Exists(minutesPath))
            {
                return Results.NotFound(new { error = "議事録が存在しません。" });
            }

            var content = File.ReadAllText(minutesPath);
            return Results.Content(content, "text/plain; charset=utf-8");
        });

        // API: パイプラインステップ単独実行/再開
        app.MapPost("/api/pipeline/run-step", async (
            PipelineStepRequest req,
            SpoolService spool,
            WhisperService whisperService,
            AiService aiService,
            GitLabService gitLabService,
            ConfigService configService) =>
        {
            if (string.IsNullOrWhiteSpace(req.SessionId))
            {
                return Results.BadRequest(new { error = "セッションIDが指定されていません。" });
            }

            var sessionDir = Path.Combine(spool.SpoolBaseDir, req.SessionId);
            if (!Directory.Exists(sessionDir))
            {
                return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {req.SessionId}" });
            }

            var metadata = spool.GetSessionMetadata(sessionDir);
            if (metadata == null)
            {
                return Results.NotFound(new { error = "メタデータが見つかりません。" });
            }

            var appConfig = configService.LoadConfig();

            if (req.Step == "transcribe")
            {
                metadata.Pipeline.Transcribe = "running";
                spool.UpdateMetadata(metadata);

                var mp3Path = Path.Combine(sessionDir, "meeting_audio.mp3");
                var wavPath = Path.Combine(sessionDir, "meeting_audio.wav");
                string targetAudio = File.Exists(mp3Path) ? mp3Path : wavPath;

                var trResult = await whisperService.TranscribeAudioAsync(targetAudio, appConfig.Whisper);
                if (trResult.Success)
                {
                    metadata.Pipeline.Transcribe = "success";
                    spool.UpdateMetadata(metadata);

                    if (req.AutoFollow && appConfig.Ai.AutoGenerateMinutes)
                    {
                        metadata.Pipeline.Minutes = "running";
                        spool.UpdateMetadata(metadata);
                        var aiResult = await aiService.GenerateMinutesAsync(metadata, appConfig.Ai, trResult.Response);
                        if (aiResult.Success)
                        {
                            metadata.Pipeline.Minutes = "success";
                            spool.UpdateMetadata(metadata);

                            if (appConfig.GitLab.AutoUploadOnStop && appConfig.GitLab.IsConfigured)
                            {
                                metadata.Pipeline.Upload = "running";
                                spool.UpdateMetadata(metadata);
                                var upResult = await gitLabService.UploadSessionAsync(sessionDir, appConfig.GitLab, metadata, true);
                                if (!upResult.Success)
                                {
                                    metadata.Pipeline.Upload = "error";
                                    metadata.Pipeline.ErrorMessage = upResult.Message;
                                    spool.UpdateMetadata(metadata);
                                }
                            }
                        }
                        else
                        {
                            metadata.Pipeline.Minutes = "error";
                            metadata.Pipeline.ErrorMessage = aiResult.Message;
                            spool.UpdateMetadata(metadata);
                        }
                    }

                    return Results.Ok(new { success = true, step = "transcribe", message = "文字起こしが完了しました。" });
                }
                else
                {
                    metadata.Pipeline.Transcribe = "error";
                    metadata.Pipeline.ErrorMessage = trResult.Message;
                    spool.UpdateMetadata(metadata);
                    return Results.Ok(new { success = false, step = "transcribe", message = trResult.Message });
                }
            }
            else if (req.Step == "minutes")
            {
                metadata.Pipeline.Minutes = "running";
                spool.UpdateMetadata(metadata);

                var aiResult = await aiService.GenerateMinutesAsync(metadata, appConfig.Ai);
                if (aiResult.Success)
                {
                    metadata.Pipeline.Minutes = "success";
                    spool.UpdateMetadata(metadata);

                    if (req.AutoFollow && appConfig.GitLab.AutoUploadOnStop && appConfig.GitLab.IsConfigured)
                    {
                        metadata.Pipeline.Upload = "running";
                        spool.UpdateMetadata(metadata);
                        var upResult = await gitLabService.UploadSessionAsync(sessionDir, appConfig.GitLab, metadata, true);
                        if (!upResult.Success)
                        {
                            metadata.Pipeline.Upload = "error";
                            metadata.Pipeline.ErrorMessage = upResult.Message;
                            spool.UpdateMetadata(metadata);
                        }
                    }

                    return Results.Ok(new { success = true, step = "minutes", message = "議事録を生成しました。", minutes = aiResult.MinutesMarkdown });
                }
                else
                {
                    metadata.Pipeline.Minutes = "error";
                    metadata.Pipeline.ErrorMessage = aiResult.Message;
                    spool.UpdateMetadata(metadata);
                    return Results.Ok(new { success = false, step = "minutes", message = aiResult.Message });
                }
            }
            else if (req.Step == "upload")
            {
                metadata.Pipeline.Upload = "running";
                spool.UpdateMetadata(metadata);

                var upResult = await gitLabService.UploadSessionAsync(sessionDir, appConfig.GitLab, metadata, true);
                if (upResult.Success)
                {
                    return Results.Ok(new { success = true, step = "upload", message = "GitLabへアップロードしました。" });
                }
                else
                {
                    metadata.Pipeline.Upload = "error";
                    metadata.Pipeline.ErrorMessage = upResult.Message;
                    spool.UpdateMetadata(metadata);
                    return Results.Ok(new { success = false, step = "upload", message = upResult.Message });
                }
            }

            return Results.BadRequest(new { error = $"未知のステップです: {req.Step}" });
        });

        // API: デバイス一覧取得
        app.MapGet("/api/devices", () =>
        {
            return Results.Ok(new
            {
                playback = DeviceService.GetPlaybackDevices(),
                capture = DeviceService.GetCaptureDevices()
            });
        });

        // API: ディスプレイ一覧取得
        app.MapGet("/api/screens", () =>
        {
            return Results.Ok(new
            {
                screens = ScreenService.GetScreens(),
                virtualDesktop = ScreenService.GetVirtualDesktop()
            });
        });

        static object BuildSessionImagesResponse(string sessionId, SpoolService spool)
        {
            var images = spool.GetSessionImages(sessionId)
                .Select(img => new
                {
                    fileName = img.FileName,
                    elapsedSeconds = img.ElapsedSeconds,
                    reason = img.Reason,
                    diff = img.Diff,
                    timestamp = img.Timestamp,
                    url = $"/api/sessions/{Uri.EscapeDataString(sessionId)}/images/{Uri.EscapeDataString(img.FileName)}"
                })
                .ToList();

            return new
            {
                sessionId,
                count = images.Count,
                images
            };
        }

        static IResult ServeSessionImage(string sessionId, string fileName, SpoolService spool, HttpContext httpContext)
        {
            var filePath = spool.GetSessionImageFilePath(sessionId, fileName);
            if (filePath == null)
            {
                return Results.NotFound(new { error = "画像が見つかりません。" });
            }

            var ext = Path.GetExtension(filePath);
            var contentType = ext.Equals(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";
            httpContext.Response.Headers.CacheControl = "public, max-age=3600";

            try
            {
                var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                return Results.Stream(stream, contentType);
            }
            catch (Exception ex)
            {
                return Results.Problem($"画像読み込みエラー: {ex.Message}", statusCode: 500);
            }
        }

        // API: 状態取得 (ワークフロー統合)
        app.MapGet("/api/status", (
            RecordingWorkflowService workflow, 
            AudioEngine audioEngine, 
            ScreenCaptureEngine screenEngine) =>
        {
            var activeSession = workflow.ActiveSession;
            var latestImg = workflow.LatestCapturedImage;
            object? latestImageDto = (activeSession != null && latestImg != null)
                ? new
                {
                    fileName = latestImg.FileName,
                    elapsedSeconds = latestImg.ElapsedSeconds,
                    reason = latestImg.Reason,
                    timestamp = latestImg.Timestamp,
                    url = $"/api/sessions/{Uri.EscapeDataString(activeSession.SessionId)}/images/{Uri.EscapeDataString(latestImg.FileName)}"
                }
                : null;

            return Results.Ok(new
            {
                isRecording = workflow.IsRecording,
                sessionId = activeSession?.SessionId,
                elapsedSeconds = (int)workflow.ElapsedTime.TotalSeconds,
                memo = workflow.CurrentMemo,
                autoUploadOnStop = workflow.EffectiveAutoUploadOnStop,
                currentFile = audioEngine.CurrentOutputFile,
                isCapturing = screenEngine.IsCapturing,
                capturedCount = screenEngine.CapturedCount,
                latestImage = latestImageDto,
                targetScreen = screenEngine.TargetScreen,
                audioLevel = audioEngine.CurrentAudioLevel,
                loopbackLevel = audioEngine.CurrentLoopbackLevel,
                micLevel = audioEngine.CurrentMicLevel,
                health = workflow.GetHealthStatus(),
                pipeline = workflow.CurrentProgress
            });
        });

        // API: 録音中セッションの撮影済みスクショ一覧取得
        app.MapGet("/api/record/images", (RecordingWorkflowService workflow, SpoolService spool) =>
        {
            var session = workflow.ActiveSession;
            if (session == null)
            {
                return Results.Ok(new
                {
                    sessionId = (string?)null,
                    count = 0,
                    images = Array.Empty<object>()
                });
            }

            return Results.Ok(BuildSessionImagesResponse(session.SessionId, spool));
        });

        // API: 録音中セッションの個別スクショ画像配信
        app.MapGet("/api/record/images/{fileName}", (string fileName, RecordingWorkflowService workflow, SpoolService spool, HttpContext httpContext) =>
        {
            var session = workflow.ActiveSession;
            if (session == null)
            {
                return Results.NotFound(new { error = "記録中のセッションがありません。" });
            }

            return ServeSessionImage(session.SessionId, fileName, spool, httpContext);
        });

        // API: 録音・画面キャプチャ開始 (ワークフロー統合)
        app.MapPost("/api/record/start", async (
            RecordingWorkflowService workflow, 
            RecordStartRequest? req) =>
        {
            var opt = new RecordStartOptions(
                req?.PlaybackDeviceId,
                req?.CaptureDeviceId,
                req?.MonitorIndex,
                req?.EnableScreenCapture,
                req?.ThemeId,
                req?.Memo,
                req?.AutoUploadOnStop);

            var res = await workflow.StartRecordingAsync(opt);
            if (!res.Success)
            {
                return Results.BadRequest(new { error = res.Message });
            }

            return Results.Ok(new
            {
                message = res.Message,
                sessionId = res.SessionId,
                sessionDir = res.SessionDir,
                audioPath = res.AudioPath,
                screenCaptureEnabled = res.ScreenCaptureEnabled
            });
        });

        // API: 手動スクショ撮影 (ワークフロー統合)
        app.MapPost("/api/record/screenshot", (RecordingWorkflowService workflow) =>
        {
            var evt = workflow.CaptureManual();
            if (evt == null)
            {
                return Results.BadRequest(new { error = "画面キャプチャ中ではありません。" });
            }

            var sessionId = workflow.ActiveSession?.SessionId;
            return Results.Ok(new
            {
                message = "手動スクショを撮影しました。",
                capture = evt,
                url = sessionId != null
                    ? $"/api/sessions/{Uri.EscapeDataString(sessionId)}/images/{Uri.EscapeDataString(evt.FileName)}"
                    : null
            });
        });

        // API: 録音中のオーディオデバイス強制再接続 (Bluetooth切替・ヘッドセット挿抜時の手動/テストリカバリ)
        app.MapPost("/api/record/reconnect", (AudioEngine audioEngine, RecordingWorkflowService workflow) =>
        {
            if (!workflow.IsRecording)
            {
                return Results.BadRequest(new { error = "記録中ではありません。" });
            }

            audioEngine.RequestDeviceRefresh();
            return Results.Ok(new
            {
                message = "オーディオデバイスの再接続を要求しました。"
            });
        });

        // API: 録音中のスピーカー・マイク無停止ホットスワップ切り替え
        app.MapPost("/api/record/devices", (RecordingWorkflowService workflow, RecordDeviceSwitchRequest req) =>
        {
            var res = workflow.SwitchAudioDevices(
                req.PlaybackDeviceId,
                req.CaptureDeviceId,
                req.SwitchPlayback,
                req.SwitchCapture);

            if (!res.Success)
            {
                return Results.BadRequest(new { error = res.Message });
            }

            return Results.Ok(new
            {
                message = res.Message,
                health = workflow.GetHealthStatus()
            });
        });

        // API: 録音中メモのリアルタイム更新
        app.MapPost("/api/record/memo", (RecordingWorkflowService workflow, SessionMemoRequest req) =>
        {
            workflow.UpdateCurrentMemo(req.Memo);
            return Results.Ok(new { message = "メモを更新しました。", memo = req.Memo });
        });

        // API: 今回セッションのBox自動アップロード有無を切り替え（停止後は既定値へ自動復帰）
        app.MapPost("/api/record/auto-upload", (RecordingWorkflowService workflow, SessionAutoUploadRequest req) =>
        {
            bool current = workflow.SetSessionAutoUpload(req.AutoUpload);
            return Results.Ok(new
            {
                message = current
                    ? "停止時にBoxへ自動アップロードします。"
                    : "今回はBoxへ自動アップロードせず、ローカルに保留します。",
                autoUploadOnStop = current
            });
        });

        // API: 録音停止 ＆ パイプライン自動化 (ワークフロー統合)
        app.MapPost("/api/record/stop", async (
            RecordingWorkflowService workflow, 
            RecordStopRequest? req) =>
        {
            var res = await workflow.StopRecordingAsync(req?.AutoUpload, req?.ThemeId, req?.Memo);
            if (!res.Success)
            {
                return Results.BadRequest(new { error = res.Message });
            }

            return Results.Ok(new
            {
                message = res.Message,
                sessionId = res.SessionId,
                audioFile = res.AudioFile,
                capturedCount = res.CapturedCount,
                mp3Conversion = res.Mp3Conversion,
                whisperTranscription = res.WhisperTranscription,
                aiMinutes = res.AiMinutes,
                gitLabUpload = res.GitLabUpload,
                boxUpload = res.BoxUpload,
                pipeline = res.Pipeline
            });
        });

        // API: 保管中の未送信スプール一覧取得
        app.MapGet("/api/sessions/pending", (SpoolService spool) =>
        {
            return Results.Ok(spool.GetPendingSessions());
        });

        // API: 指定セッションを手動で GitLab へアップロード
        app.MapPost("/api/sessions/upload", async (
            SessionUploadRequest req,
            SpoolService spool,
            GitLabService gitLabService,
            ConfigService configService) =>
        {
            if (string.IsNullOrWhiteSpace(req.SessionId))
            {
                return Results.BadRequest(new { error = "セッションIDが指定されていません。" });
            }

            var config = configService.LoadConfig().GitLab;
            if (!config.IsConfigured)
            {
                return Results.BadRequest(new { error = "GitLabの設定が未完了です。先に設定を入力・保存してください。" });
            }

            var sessionDir = Path.Combine(spool.SpoolBaseDir, req.SessionId);
            if (!Directory.Exists(sessionDir))
            {
                return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {req.SessionId}" });
            }

            var metadata = spool.GetSessionMetadata(sessionDir);
            var result = await gitLabService.UploadSessionAsync(sessionDir, config, metadata, deleteOnSuccess: true);

            return Results.Ok(result);
        });

        // API: 保管中の未送信スプールを削除
        app.MapDelete("/api/sessions/{sessionId}", (string sessionId, SpoolService spool) =>
        {
            bool deleted = spool.DeleteSession(sessionId);
            if (deleted)
            {
                return Results.Ok(new { message = $"セッション {sessionId} を削除しました。" });
            }
            return Results.NotFound(new { error = $"指定されたセッションが見つからないか削除できませんでした: {sessionId}" });
        });

        // API: 保管中の未送信スプールのメモを更新
        app.MapPut("/api/sessions/{sessionId}/memo", (string sessionId, SpoolService spool, SessionMemoRequest req) =>
        {
            bool updated = spool.UpdateSessionMemo(sessionId, req.Memo);
            if (updated)
            {
                return Results.Ok(new { message = "メモを更新しました。", sessionId, memo = req.Memo });
            }
            return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {sessionId}" });
        });

        // API: 指定セッションのスクリーンショット一覧取得
        app.MapGet("/api/sessions/{sessionId}/images", (string sessionId, SpoolService spool) =>
        {
            if (!spool.SessionExists(sessionId))
            {
                return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {sessionId}" });
            }

            return Results.Ok(BuildSessionImagesResponse(sessionId, spool));
        });

        // API: 指定セッションの個別スクリーンショット画像配信
        app.MapGet("/api/sessions/{sessionId}/images/{fileName}", (string sessionId, string fileName, SpoolService spool, HttpContext httpContext) =>
        {
            return ServeSessionImage(sessionId, fileName, spool, httpContext);
        });

        // API: 保管中の未送信スプールのテーマを更新
        app.MapPut("/api/sessions/{sessionId}/theme", (string sessionId, SpoolService spool, ConfigService configService, SessionThemeRequest req) =>
        {
            var boxConfig = configService.LoadConfig().Box;
            var themeName = boxConfig.Themes.FirstOrDefault(t => t.Id == req.ThemeId)?.Name;
            bool updated = spool.UpdateSessionTheme(sessionId, req.ThemeId, themeName);
            if (updated)
            {
                return Results.Ok(new { message = "テーマを更新しました。", sessionId, themeId = req.ThemeId, themeName });
            }
            return Results.NotFound(new { error = $"指定されたセッションが見つかりません: {sessionId}" });
        });

        // API: 直近の動作ログ一覧取得
        app.MapGet("/api/logs", (int? limit) =>
        {
            var logs = AppLogger.GetRecentLogs(limit ?? 150);
            return Results.Ok(logs);
        });

        // API: ログのクリア
        app.MapDelete("/api/logs", () =>
        {
            AppLogger.ClearMemoryLogs();
            return Results.Ok(new { message = "ログをクリアしました。" });
        });

        // API: アプリケーションの安全なシャットダウン (トレイ連携)
        app.MapPost("/api/app/shutdown", async (RecordingWorkflowService workflow) =>
        {
            if (workflow.IsRecording)
            {
                await workflow.StopRecordingAsync();
            }

            _ = Task.Run(async () =>
            {
                await Task.Delay(300);
                Application.Exit();
            });

            return Results.Ok(new { message = "アプリケーションを終了します。" });
        });

        // 全ての非APIリクエストを内蔵UIにフォールバック
        app.MapFallback(() => Results.Content(IndexHtml.Content, "text/html; charset=utf-8"));

        // LAN IP の取得とバインド情報表示
        var hostName = Dns.GetHostName();
        var localIps = Dns.GetHostAddresses(hostName)
            .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
            .Select(ip => ip.ToString())
            .ToList();

        Console.WriteLine("========================================");
        Console.WriteLine(" 🎙️ WinMeetingRecorder タスクトレイ常駐起動");
        Console.WriteLine("========================================");
        Console.WriteLine(" ローカルPCからアクセス:");
        Console.WriteLine("   http://localhost:5000");
        if (localIps.Count > 0)
        {
            Console.WriteLine(" LAN内・外部PC (Mac等) からアクセス:");
            foreach (var ip in localIps)
            {
                Console.WriteLine($"   http://{ip}:5000");
            }
        }
        Console.WriteLine("========================================");

        // Kestrel サーバー開始前に BackendPushService を実体化し、Boxアップロード後PUSHフックおよび未処理ZIP自動再キックワーカーを起動
        var workflowService = app.Services.GetRequiredService<RecordingWorkflowService>();
        var audioEngine = app.Services.GetRequiredService<AudioEngine>();
        var boxService = app.Services.GetRequiredService<BoxService>();
        var backendPushService = app.Services.GetRequiredService<BackendPushService>();
        backendPushService.StartBackgroundWorker();

        // Kestrel サーバーを非同期で開始
        var serverTask = app.RunAsync("http://0.0.0.0:5000");

        // Windows Forms 初期化
        ApplicationConfiguration.Initialize();

        // 起動時にBoxテーマ台帳を非同期で事前ロード
        _ = Task.Run(async () =>
        {
            try
            {
                await boxService.GetThemesAsync();
            }
            catch { /* ignore */ }
        });

        var trayContext = new TrayApplicationContext(workflowService, audioEngine, boxService, async () =>
        {
            if (workflowService.IsRecording)
            {
                await workflowService.StopRecordingAsync();
            }
            await app.StopAsync();
        });

        // 起動時に専用アプリウィンドウ (Edge/Chrome --app モード) を自動オープン
        if (!noBrowser)
        {
            AppWindowLauncher.Open("http://localhost:5000");
        }

        // STA メッセージループの開始 (タスクトレイ常駐)
        Application.Run(trayContext);

        // 終了待ち
        try
        {
            await serverTask;
        }
        catch { /* ignore */ }
    }
}

public record RecordStartRequest(
    string? PlaybackDeviceId, 
    string? CaptureDeviceId, 
    int? MonitorIndex, 
    bool? EnableScreenCapture,
    string? ThemeId = null,
    string? Memo = null,
    bool? AutoUploadOnStop = null);

public record RecordStopRequest(
    bool? AutoUpload = null, 
    string? ThemeId = null,
    string? Memo = null);

public record RecordDeviceSwitchRequest(
    string? PlaybackDeviceId = null,
    string? CaptureDeviceId = null,
    bool SwitchPlayback = false,
    bool SwitchCapture = false);

public record SessionMemoRequest(string? Memo);

public record SessionAutoUploadRequest(bool AutoUpload);

public record SessionThemeRequest(string ThemeId);

public record BoxSelectThemeRequest(string ThemeId);

public record BoxUploadSessionRequest(string SessionId, string? ThemeId = null);

public record SessionUploadRequest(string SessionId);

public record SessionTranscribeRequest(string SessionId);

public record SessionMinutesRequest(string SessionId);

public record AiChatRequest(string SessionId, string Message);

public record PipelineStepRequest(string SessionId, string Step, bool AutoFollow = true);

public record PromptSaveRequest(string Prompt);

public record BoxConfigSaveRequest(
    string? ClientId = null,
    string? ClientSecret = null,
    string? SharedFolderId = null,
    string? Domain = null,
    string? PersonalFolderName = null,
    string? DeveloperToken = null,
    bool? AutoUploadOnStop = null,
    bool? BypassProxy = null,
    bool? EnablePersonalTheme = null,
    string? ApiBaseUrl = null,
    string? UploadBaseUrl = null,
    string? OAuthTokenUrl = null);

public record BackendConfigSaveRequest(
    string? PushUrl = null,
    string? AuthToken = null,
    string? AuthHeaderName = null,
    bool? BypassProxy = null,
    bool? IgnoreSslErrors = null,
    int? TimeoutSec = null,
    bool? UseDownscopedToken = null,
    string? DownscopeScopes = null,
    bool? EnableAutoRekick = null,
    int? RekickStaleMinutes = null,
    int? RekickCheckIntervalMinutes = null,
    bool? RekickSharedOwnFilesOnly = null);

public record BackendRekickRequest(bool IgnoreStaleAge = false);

public record ScreenConfigSaveRequest(
    int? CheckIntervalSec = null,
    int? CheckIntervalMs = null,
    int? MaxIntervalSec = null,
    string? DiffAlgorithm = null,
    int? PhashThreshold = null,
    int? MinIntervalSec = null,
    int? JpegQuality = null,
    int? DebounceStabilityMs = null);
