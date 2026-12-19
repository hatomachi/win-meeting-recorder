using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WinMeetingRecorder.Config;
using WinMeetingRecorder.Logging;

namespace WinMeetingRecorder.Box;

public class BackendPushPayload
{
    [JsonPropertyName("event")]
    public string Event { get; set; } = "recording_uploaded";

    [JsonPropertyName("is_rekick")]
    public bool IsRekick { get; set; }

    [JsonPropertyName("session_id")]
    public string SessionId { get; set; } = "";

    [JsonPropertyName("memo")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Memo { get; set; }

    [JsonPropertyName("theme_id")]
    public string ThemeId { get; set; } = "";

    [JsonPropertyName("theme_name")]
    public string ThemeName { get; set; } = "";

    [JsonPropertyName("is_personal")]
    public bool IsPersonal { get; set; }

    [JsonPropertyName("box_folder_id")]
    public string BoxFolderId { get; set; } = "";

    [JsonPropertyName("box_file_id")]
    public string BoxFileId { get; set; } = "";

    [JsonPropertyName("box_file_name")]
    public string BoxFileName { get; set; } = "";

    [JsonPropertyName("box_file_size")]
    public long BoxFileSize { get; set; }

    [JsonPropertyName("box_access_token")]
    public string BoxAccessToken { get; set; } = "";

    [JsonPropertyName("box_token_expires_in")]
    public int BoxTokenExpiresIn { get; set; }

    [JsonPropertyName("box_token_is_downscoped")]
    public bool BoxTokenIsDownscoped { get; set; }

    [JsonPropertyName("uploaded_by")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? UploadedBy { get; set; }

    [JsonPropertyName("uploaded_at")]
    public string UploadedAt { get; set; } = "";
}

public record BackendRekickScanResult(
    bool Success,
    string Message,
    int CheckedFolders = 0,
    int FoundZipCount = 0,
    int StaleCandidateCount = 0,
    int RekickedCount = 0,
    int SkippedRecentCount = 0,
    int SkippedOtherOwnerCount = 0,
    int SkippedCooldownCount = 0,
    int FailedCount = 0);

public record BackendConnectionTestResult(
    bool Success,
    string Message,
    int? StatusCode = null,
    long ElapsedMilliseconds = 0);

/// <summary>
/// 後段社内サーバへの本人一時Boxトークン付きPUSH通知、および
/// Box親直下に滞留している未処理ZIPファイルの検知・自動再キックサービス
/// </summary>
public class BackendPushService : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private readonly BoxService _boxService;
    private readonly ConfigService _configService;
    private readonly object _httpLock = new();
    private readonly SemaphoreSlim _scanLock = new(1, 1);
    private readonly ConcurrentDictionary<string, DateTime> _lastRekickedUtcByFileId = new();

    private HttpClient? _httpClient;
    private (bool BypassProxy, bool IgnoreSslErrors, int TimeoutSec)? _lastClientSettings;

    private CancellationTokenSource? _workerCts;
    private DateTime _lastPeriodicScanUtc = DateTime.MinValue;
    private bool _isDisposed;

    public BackendPushService(BoxService boxService, ConfigService configService)
    {
        _boxService = boxService;
        _configService = configService;

        // BoxService のアップロード完了フックへ自身を自動登録
        _boxService.RegisterPostUploadCallback(NotifyUploadedSessionAsync);
    }

    private HttpClient GetHttpClient(BackendConfig cfg)
    {
        int timeoutSec = Math.Clamp(cfg.TimeoutSec <= 0 ? 30 : cfg.TimeoutSec, 5, 300);
        var key = (cfg.BypassProxy, cfg.IgnoreSslErrors, timeoutSec);

        lock (_httpLock)
        {
            if (_httpClient == null || _lastClientSettings != key)
            {
                _httpClient?.Dispose();
                _httpClient = CreateHttpClient(cfg.BypassProxy, cfg.IgnoreSslErrors, timeoutSec);
                _lastClientSettings = key;
            }
            return _httpClient;
        }
    }

    private static HttpClient CreateHttpClient(bool bypassProxy, bool ignoreSslErrors, int timeoutSec)
    {
        var handler = new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
            ConnectTimeout = TimeSpan.FromSeconds(10)
        };

        if (bypassProxy)
        {
            // 社内サーバ直接通信のため OS / 環境変数プロキシ (PAC/WPAD/HTTP_PROXY) を完全バイパス
            handler.UseProxy = false;
            handler.Proxy = null;
        }
        else
        {
            handler.UseProxy = true;
            handler.Proxy = HttpClient.DefaultProxy;
            handler.DefaultProxyCredentials = CredentialCache.DefaultCredentials;
        }

        if (ignoreSslErrors)
        {
            handler.SslOptions.RemoteCertificateValidationCallback = (_, _, _, _) => true;
        }

        return new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(timeoutSec)
        };
    }

    private static void ApplyAuthHeader(HttpRequestMessage req, BackendConfig cfg)
    {
        if (string.IsNullOrWhiteSpace(cfg.AuthToken))
            return;

        var token = cfg.AuthToken.Trim();
        var headerName = string.IsNullOrWhiteSpace(cfg.AuthHeaderName)
            ? "Authorization"
            : cfg.AuthHeaderName.Trim();

        if (string.Equals(headerName, "Authorization", StringComparison.OrdinalIgnoreCase))
        {
            if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ||
                token.StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
            {
                req.Headers.TryAddWithoutValidation("Authorization", token);
            }
            else
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
        else
        {
            req.Headers.TryAddWithoutValidation(headerName, token);
        }
    }

    /// <summary>
    /// バックグラウンドの未処理ZIP定期検知・自動再キックループを開始する
    /// </summary>
    public void StartBackgroundWorker()
    {
        if (_workerCts != null) return;
        _workerCts = new CancellationTokenSource();
        var token = _workerCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                // 起動直後のUI負荷を避け、20秒後に初回チェックを実行
                await Task.Delay(TimeSpan.FromSeconds(20), token);
                await TryRunBackgroundScanSafeAsync("startup");

                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), token);
                    if (token.IsCancellationRequested) break;

                    var backend = _configService.LoadConfig().Backend;
                    if (!backend.IsConfigured || !backend.EnableAutoRekick || backend.RekickCheckIntervalMinutes <= 0)
                        continue;

                    var intervalMin = Math.Max(1, backend.RekickCheckIntervalMinutes);
                    if ((DateTime.UtcNow - _lastPeriodicScanUtc).TotalMinutes >= intervalMin)
                    {
                        await TryRunBackgroundScanSafeAsync("periodic");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 正常終了
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[BackendPushService] バックグラウンド監視ループ例外: {ex.Message}");
            }
        }, token);
    }

    private async Task TryRunBackgroundScanSafeAsync(string reason)
    {
        var appConfig = _configService.LoadConfig();
        if (!appConfig.Backend.IsConfigured || !appConfig.Backend.EnableAutoRekick || !appConfig.Box.IsAuthenticated)
        {
            return;
        }

        _lastPeriodicScanUtc = DateTime.UtcNow;
        try
        {
            await ScanAndRekickStaleZipsAsync(manualTrigger: false, triggerReason: reason);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BackendPushService] 自動再キックスキャン警告 ({reason}): {ex.Message}");
        }
    }

    /// <summary>
    /// Boxアップロード直後に呼ばれるコールバック：対象フォルダの一時トークンを取得し後段サーバへPUSH通知する
    /// </summary>
    public async Task<BoxPostUploadPushOutcome> NotifyUploadedSessionAsync(BoxUploadedSessionInfo info)
    {
        var appConfig = _configService.LoadConfig();
        var backend = appConfig.Backend;

        if (!backend.IsConfigured)
        {
            return new BoxPostUploadPushOutcome(Attempted: false, Success: false, Message: "PushUrl 未設定");
        }

        try
        {
            var scopedToken = await _boxService.AcquireScopedAccessTokenAsync(info.FolderId, backend);
            var payload = new BackendPushPayload
            {
                Event = "recording_uploaded",
                IsRekick = false,
                SessionId = info.SessionId,
                Memo = string.IsNullOrWhiteSpace(info.Memo) ? null : info.Memo,
                ThemeId = info.Theme.Id,
                ThemeName = info.Theme.Name,
                IsPersonal = info.Theme.IsPersonal,
                BoxFolderId = info.FolderId,
                BoxFileId = info.FileId,
                BoxFileName = info.FileName,
                BoxFileSize = info.FileSizeBytes,
                BoxAccessToken = scopedToken.AccessToken,
                BoxTokenExpiresIn = scopedToken.ExpiresInSeconds,
                BoxTokenIsDownscoped = scopedToken.IsDownscoped,
                UploadedBy = info.UploadedByLogin,
                UploadedAt = info.UploadedAtUtc.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:sszzz")
            };

            var (ok, statusCode, respBody) = await SendPushPayloadAsync(payload, backend);
            if (ok)
            {
                // 初回PUSH成功ファイルもクールダウン記録し、直後のバックグラウンドスキャンでの重複送信を防止
                _lastRekickedUtcByFileId[info.FileId] = DateTime.UtcNow;
                string scopeLabel = scopedToken.IsDownscoped ? "フォルダ限定Downscope" : "通常AccessToken";
                AppLogger.Info($"📣 【後段サーバPUSH完了】文字起こし・議事録化をキックしました ({info.FileName} / HTTP {statusCode} / {scopeLabel})");

                // ついでに過去の滞留ZIPがないか非同期で軽くチェック
                if (backend.EnableAutoRekick)
                {
                    _ = Task.Run(() => TryRunBackgroundScanSafeAsync("after_upload"));
                }

                return new BoxPostUploadPushOutcome(true, true, $"後段サーバへPUSH通知しました (HTTP {statusCode})", scopedToken.IsDownscoped);
            }
            else
            {
                var errSummary = SummarizeBody(respBody);
                AppLogger.Warn($"⚠️ 後段サーバPUSH通知が失敗しました (HTTP {statusCode}: {errSummary})。Box上の未処理ZIP検知により後で自動再キックされます。");
                return new BoxPostUploadPushOutcome(true, false, $"HTTP {statusCode}: {errSummary}", scopedToken.IsDownscoped);
            }
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"⚠️ 後段サーバPUSH通知中にエラーが発生しました ({ex.Message})。Box上の未処理ZIP検知により後で自動再キックされます。");
            return new BoxPostUploadPushOutcome(true, false, ex.Message);
        }
    }

    /// <summary>
    /// Box親フォルダ直下に一定時間以上未処理で残っているZIPを走査し、再キックPUSH通知を送信する
    /// </summary>
    public async Task<BackendRekickScanResult> ScanAndRekickStaleZipsAsync(
        bool manualTrigger = false,
        bool ignoreStaleAge = false,
        string triggerReason = "manual")
    {
        var appConfig = _configService.LoadConfig();
        var backend = appConfig.Backend;
        var boxConfig = appConfig.Box;

        if (!backend.IsConfigured)
        {
            return new BackendRekickScanResult(false, "後段サーバの PushUrl が設定されていません。");
        }

        if (!boxConfig.IsAuthenticated)
        {
            return new BackendRekickScanResult(false, "Box に未認証のため、未処理ZIPの確認をスキップしました。");
        }

        if (manualTrigger)
        {
            await _scanLock.WaitAsync();
        }
        else
        {
            if (!await _scanLock.WaitAsync(0))
            {
                return new BackendRekickScanResult(true, "別の再キックスキャンが実行中のためスキップしました。");
            }
        }

        try
        {
            var currentUserLogin = await _boxService.TryEnsureUserLoginAsync();
            var themes = await _boxService.GetThemesAsync();

            // 走査対象フォルダの収集（フォルダID重複排除、個人限フォルダと共有フォルダの両方をカバー）
            var targets = new List<(string FolderId, MeetingTheme Theme, bool IsPersonal)>();
            var seenFolderIds = new HashSet<string>(StringComparer.Ordinal);

            // 1. 個人限フォルダ（既存フォルダがある場合のみ対象）
            var personalTheme = themes.FirstOrDefault(t => t.IsPersonal);
            if (personalTheme != null)
            {
                var personalFolderId = await _boxService.TryFindExistingPersonalFolderIdAsync();
                if (!string.IsNullOrWhiteSpace(personalFolderId) && seenFolderIds.Add(personalFolderId))
                {
                    targets.Add((personalFolderId, personalTheme, true));
                }
            }

            // 2. 共有テーマフォルダ
            foreach (var theme in themes.Where(t => !t.IsPersonal && !string.IsNullOrWhiteSpace(t.BoxFolderId)))
            {
                var fid = theme.BoxFolderId.Trim();
                if (seenFolderIds.Add(fid))
                {
                    targets.Add((fid, theme, false));
                }
            }

            int checkedFolders = 0;
            int foundZips = 0;
            int staleCandidates = 0;
            int rekicked = 0;
            int skippedRecent = 0;
            int skippedOtherOwner = 0;
            int skippedCooldown = 0;
            int failed = 0;

            int staleMinutes = ignoreStaleAge ? 0 : Math.Max(0, backend.RekickStaleMinutes);
            int cooldownMinutes = Math.Max(5, backend.RekickStaleMinutes);
            var nowUtc = DateTime.UtcNow;

            foreach (var target in targets)
            {
                List<BoxFolderZipItem> zipItems;
                try
                {
                    zipItems = await _boxService.ListRootZipFilesAsync(target.FolderId);
                    checkedFolders++;
                }
                catch (Exception ex)
                {
                    failed++;
                    AppLogger.Warn($"[自動再キック] Boxフォルダ({target.Theme.Name}: {target.FolderId})の走査に失敗: {ex.Message}");
                    continue;
                }

                foundZips += zipItems.Count;
                if (zipItems.Count == 0)
                    continue;

                var targetZipsToKick = new List<(BoxFolderZipItem Item, double AgeMinutes)>();

                foreach (var zip in zipItems)
                {
                    // ① 共有フォルダの所有者フィルタ（社員全員からの多重キック嵐を防止）
                    if (!target.IsPersonal && backend.RekickSharedOwnFilesOnly)
                    {
                        bool isOwn = !string.IsNullOrWhiteSpace(currentUserLogin) &&
                                     (string.Equals(zip.CreatedByLogin, currentUserLogin, StringComparison.OrdinalIgnoreCase) ||
                                      string.Equals(zip.ModifiedByLogin, currentUserLogin, StringComparison.OrdinalIgnoreCase));
                        if (!isOwn)
                        {
                            skippedOtherOwner++;
                            continue;
                        }
                    }

                    // ② 経過時間フィルタ（現在文字起こし処理中のZIPを二重キックしない）
                    double ageMin = Math.Max(0, (nowUtc - zip.ModifiedAtUtc).TotalMinutes);
                    if (ageMin < staleMinutes)
                    {
                        skippedRecent++;
                        continue;
                    }

                    // ③ 同一クライアントからの連続再送クールダウン（手動実行時はバイパス）
                    if (!manualTrigger &&
                        _lastRekickedUtcByFileId.TryGetValue(zip.FileId, out var lastKickedUtc) &&
                        (nowUtc - lastKickedUtc).TotalMinutes < cooldownMinutes)
                    {
                        skippedCooldown++;
                        continue;
                    }

                    staleCandidates++;
                    targetZipsToKick.Add((zip, ageMin));
                }

                if (targetZipsToKick.Count == 0)
                    continue;

                // フォルダ単位で1回だけ一時トークン（Downscope）を取得して対象ZIP群へ再利用
                BoxScopedTokenResult scopedToken;
                try
                {
                    scopedToken = await _boxService.AcquireScopedAccessTokenAsync(target.FolderId, backend);
                }
                catch (Exception ex)
                {
                    failed += targetZipsToKick.Count;
                    AppLogger.Warn($"[自動再キック] フォルダ({target.Theme.Name})の一時トークン発行に失敗: {ex.Message}");
                    continue;
                }

                foreach (var (zip, ageMin) in targetZipsToKick)
                {
                    var sessionId = Path.GetFileNameWithoutExtension(zip.FileName);
                    var payload = new BackendPushPayload
                    {
                        Event = "recording_rekick",
                        IsRekick = true,
                        SessionId = sessionId,
                        ThemeId = target.Theme.Id,
                        ThemeName = target.Theme.Name,
                        IsPersonal = target.IsPersonal,
                        BoxFolderId = target.FolderId,
                        BoxFileId = zip.FileId,
                        BoxFileName = zip.FileName,
                        BoxFileSize = zip.Size,
                        BoxAccessToken = scopedToken.AccessToken,
                        BoxTokenExpiresIn = scopedToken.ExpiresInSeconds,
                        BoxTokenIsDownscoped = scopedToken.IsDownscoped,
                        UploadedBy = zip.CreatedByLogin ?? currentUserLogin,
                        UploadedAt = zip.ModifiedAtUtc.ToLocalTime().ToString("yyyy-MM-ddTHH:mm:sszzz")
                    };

                    try
                    {
                        var (ok, statusCode, respBody) = await SendPushPayloadAsync(payload, backend);
                        if (ok)
                        {
                            rekicked++;
                            _lastRekickedUtcByFileId[zip.FileId] = DateTime.UtcNow;
                            AppLogger.Info($"🔄 【未処理ZIP再キック完了】{zip.FileName} (滞留 {(int)ageMin}分 / テーマ: {target.Theme.Name} / HTTP {statusCode})");
                        }
                        else
                        {
                            failed++;
                            AppLogger.Warn($"⚠️ 未処理ZIP再キック失敗 ({zip.FileName}): HTTP {statusCode} - {SummarizeBody(respBody)}");
                        }
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        AppLogger.Warn($"⚠️ 未処理ZIP再キック通信エラー ({zip.FileName}): {ex.Message}");
                    }
                }
            }

            string summary = rekicked > 0
                ? $"未処理滞留ZIPを {rekicked} 件再キックしました (走査フォルダ: {checkedFolders}, 親直下ZIP: {foundZips}件)。"
                : $"再キック対象の滞留ZIPはありませんでした (走査フォルダ: {checkedFolders}, 親直下ZIP: {foundZips}件, 猶予時間内スキップ: {skippedRecent}件)。";

            if (manualTrigger)
            {
                AppLogger.Info($"🔍 [手動再キック確認] {summary}");
            }

            return new BackendRekickScanResult(
                failed == 0,
                summary,
                checkedFolders,
                foundZips,
                staleCandidates,
                rekicked,
                skippedRecent,
                skippedOtherOwner,
                skippedCooldown,
                failed);
        }
        finally
        {
            _scanLock.Release();
        }
    }

    /// <summary>
    /// 後段社内サーバへの疎通テスト (プロキシバイパス・SSL設定の検証用)
    /// </summary>
    public async Task<BackendConnectionTestResult> TestConnectionAsync(BackendConfig? overrideConfig = null)
    {
        var cfg = overrideConfig ?? _configService.LoadConfig().Backend;
        if (string.IsNullOrWhiteSpace(cfg.PushUrl))
        {
            return new BackendConnectionTestResult(false, "PushUrl が入力されていません。");
        }

        if (!Uri.TryCreate(cfg.PushUrl.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return new BackendConnectionTestResult(false, "PushUrl は http:// または https:// から始まる有効なURLを指定してください。");
        }

        var sw = Stopwatch.StartNew();
        try
        {
            var client = GetHttpClient(cfg);
            var pingJson = JsonSerializer.Serialize(new
            {
                @event = "ping",
                is_test = true,
                timestamp = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz")
            });

            using var req = new HttpRequestMessage(HttpMethod.Post, uri)
            {
                Content = new StringContent(pingJson, Encoding.UTF8, "application/json")
            };
            ApplyAuthHeader(req, cfg);

            using var res = await client.SendAsync(req);
            var body = await res.Content.ReadAsStringAsync();
            sw.Stop();

            int code = (int)res.StatusCode;
            string proxyLabel = cfg.BypassProxy ? "プロキシバイパス直接接続" : "OS標準プロキシ経由";

            if (res.IsSuccessStatusCode)
            {
                return new BackendConnectionTestResult(
                    true,
                    $"接続成功 (HTTP {code} / {sw.ElapsedMilliseconds}ms / {proxyLabel})",
                    code,
                    sw.ElapsedMilliseconds);
            }

            return new BackendConnectionTestResult(
                false,
                $"サーバ応答あり・エラーコード HTTP {code} ({sw.ElapsedMilliseconds}ms / {proxyLabel}): {SummarizeBody(body)}",
                code,
                sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new BackendConnectionTestResult(
                false,
                $"接続失敗 ({sw.ElapsedMilliseconds}ms): {ex.Message}",
                null,
                sw.ElapsedMilliseconds);
        }
    }

    private async Task<(bool Success, int StatusCode, string Body)> SendPushPayloadAsync(
        BackendPushPayload payload,
        BackendConfig cfg)
    {
        var client = GetHttpClient(cfg);
        var json = JsonSerializer.Serialize(payload, JsonOptions);

        using var req = new HttpRequestMessage(HttpMethod.Post, cfg.PushUrl.Trim())
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        ApplyAuthHeader(req, cfg);

        using var res = await client.SendAsync(req);
        var body = await res.Content.ReadAsStringAsync();
        return (res.IsSuccessStatusCode, (int)res.StatusCode, body);
    }

    private static string SummarizeBody(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return "(空レスポンス)";
        var clean = body.Replace("\r", " ").Replace("\n", " ").Trim();
        return clean.Length <= 160 ? clean : clean.Substring(0, 160) + "...";
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        try
        {
            _workerCts?.Cancel();
            _workerCts?.Dispose();
        }
        catch { }

        lock (_httpLock)
        {
            _httpClient?.Dispose();
            _httpClient = null;
        }
        _scanLock.Dispose();
    }
}
