using System.Diagnostics;
using WinMeetingRecorder.Ai;
using WinMeetingRecorder.Audio;
using WinMeetingRecorder.Box;
using WinMeetingRecorder.Config;
using WinMeetingRecorder.GitLab;
using WinMeetingRecorder.Logging;
using WinMeetingRecorder.Screen;
using WinMeetingRecorder.Spool;
using WinMeetingRecorder.Whisper;

namespace WinMeetingRecorder.Workflow;

public record RecordingStartResult(
    bool Success, 
    string Message, 
    string? SessionId = null, 
    string? SessionDir = null, 
    string? AudioPath = null, 
    bool ScreenCaptureEnabled = true);

public record RecordingStopResult(
    bool Success, 
    string Message, 
    string? SessionId = null, 
    string? AudioFile = null, 
    int CapturedCount = 0, 
    AudioConversionResult? Mp3Conversion = null, 
    WhisperTranscribeResult? WhisperTranscription = null, 
    AiExecutionResult? AiMinutes = null, 
    GitLabUploadResult? GitLabUpload = null, 
    BoxUploadResult? BoxUpload = null,
    PipelineStatus? Pipeline = null);

public record ActiveSessionState(string SessionId, string SpoolDirectory);

public record RecordStartOptions(
    string? PlaybackDeviceId = null, 
    string? CaptureDeviceId = null, 
    int? MonitorIndex = null, 
    bool? EnableScreenCapture = null,
    string? ThemeId = null,
    string? Memo = null,
    bool? AutoUploadOnStop = null);

public record RecordingHealthStatus(
    string OverallStatus,
    bool SleepPrevented,
    int AudioReconnectCount,
    int ScreenFallbackCount,
    int SilenceSeconds,
    string ScreenState,
    string ActivePlaybackDevice,
    string ActiveMicDevice,
    string? WarningMessage,
    int LoopbackSilenceSeconds = 0,
    int MicSilenceSeconds = 0,
    bool HasDetectedLoopbackAudio = false,
    bool HasDetectedMicAudio = false,
    string? AudioNoticeMessage = null);

public record CurrentPipelineProgress(
    string Phase, // "idle", "recording", "converting", "uploading", "verifying", "completed", "error"
    string Message,
    int ProgressPercent,
    string? CurrentFile = null);

public class RecordingWorkflowService
{
    private readonly AudioEngine _audioEngine;
    private readonly ScreenCaptureEngine _screenEngine;
    private readonly SpoolService _spoolService;
    private readonly BoxService _boxService;
    private readonly GitLabService _gitLabService;
    private readonly WhisperService _whisperService;
    private readonly AiService _aiService;
    private readonly ConfigService _configService;

    private readonly object _lock = new();
    private ActiveSessionState? _activeSession;
    private DateTime? _recordStartTime;
    private string? _selectedThemeId;
    private string? _currentMemo;
    private bool? _sessionAutoUploadOverride;
    private SessionImageItem? _latestCapturedImage;

    private const int DeviceSilenceNoticeThresholdSec = 10;

    private CancellationTokenSource? _watchdogCts;
    private CurrentPipelineProgress _currentProgress = new("idle", "待機中", 0);

    public CurrentPipelineProgress CurrentProgress
    {
        get
        {
            lock (_lock)
            {
                return _currentProgress;
            }
        }
    }

    public void UpdateProgress(string phase, string message, int progressPercent, string? currentFile = null)
    {
        lock (_lock)
        {
            _currentProgress = new CurrentPipelineProgress(phase, message, progressPercent, currentFile);
        }
    }

    public bool IsRecording
    {
        get
        {
            lock (_lock)
            {
                return _audioEngine.IsRecording || _screenEngine.IsCapturing;
            }
        }
    }

    public ActiveSessionState? ActiveSession
    {
        get
        {
            lock (_lock)
            {
                return _activeSession;
            }
        }
    }

    public SessionImageItem? LatestCapturedImage
    {
        get
        {
            lock (_lock)
            {
                return _latestCapturedImage;
            }
        }
    }

    public string? SelectedThemeId
    {
        get
        {
            lock (_lock)
            {
                return _selectedThemeId;
            }
        }
    }

    public void UpdateSelectedTheme(string themeId)
    {
        lock (_lock)
        {
            _selectedThemeId = themeId;
            var boxConfig = _configService.LoadConfig().Box;
            var themeName = boxConfig.Themes.FirstOrDefault(t => t.Id == themeId)?.Name;
            if (_activeSession != null)
            {
                _spoolService.UpdateSessionTheme(_activeSession.SpoolDirectory, themeId, themeName);
            }
            Console.WriteLine($"[Workflow] 録音セッションの選択テーマを更新しました: {themeId} ({themeName})");
        }
    }

    public string? CurrentMemo
    {
        get
        {
            lock (_lock)
            {
                return _currentMemo;
            }
        }
    }

    public void UpdateCurrentMemo(string? memo)
    {
        lock (_lock)
        {
            _currentMemo = string.IsNullOrWhiteSpace(memo) ? null : memo.Trim();
            if (_activeSession != null)
            {
                _spoolService.UpdateSessionMemo(_activeSession.SessionId, _currentMemo);
            }
            Console.WriteLine($"[Workflow] 録音セッションのメモを更新しました: {_currentMemo ?? "(空)"}");
        }
    }

    /// <summary>
    /// 現在有効な「停止時のBox自動アップロード」予定状態（セッション一時切替 ＞ 既定設定）
    /// </summary>
    public bool EffectiveAutoUploadOnStop
    {
        get
        {
            bool? overrideVal;
            lock (_lock)
            {
                overrideVal = _sessionAutoUploadOverride;
            }
            return overrideVal ?? _configService.LoadConfig().Box.AutoUploadOnStop;
        }
    }

    /// <summary>
    /// 今回の録音セッションに限定して停止時のBox自動アップロード有無を切り替える（停止後に既定へ自動リセット）
    /// </summary>
    public bool SetSessionAutoUpload(bool autoUpload)
    {
        lock (_lock)
        {
            _sessionAutoUploadOverride = autoUpload;
            string stateLabel = autoUpload ? "ON (停止時にBox自動送信)" : "OFF (今回はローカル保留)";
            AppLogger.Info($"📤 今回のBox自動アップロードを変更しました: {stateLabel}");
            return autoUpload;
        }
    }

    /// <summary>
    /// セッション限定の自動アップロード上書きを解除し、既定設定へ戻す
    /// </summary>
    public void ResetSessionAutoUploadOverride()
    {
        lock (_lock)
        {
            _sessionAutoUploadOverride = null;
        }
    }

    public TimeSpan ElapsedTime
    {
        get
        {
            lock (_lock)
            {
                if (_recordStartTime.HasValue && IsRecording)
                {
                    return DateTime.Now - _recordStartTime.Value;
                }
                return TimeSpan.Zero;
            }
        }
    }

    /// <summary>
    /// 録音中に注意・警告状態（長時間無音、画面ロック中など）にあるかどうか
    /// </summary>
    public bool HasActiveWarning
    {
        get
        {
            if (!IsRecording) return false;
            var health = GetHealthStatus();
            return health.OverallStatus == "warning";
        }
    }

    // イベント通知
    public event Action<string>? RecordingStarted;
    public event Action<string>? RecordingStopped;
    public event Action<string, string>? PipelineProgress;
    public event Action<string>? PipelineCompleted;
    public event Action<string, string>? PipelineFailed;
    public event Action<string>? HealthNotice;
    public event Action<string>? HealthWarning;

    public RecordingWorkflowService(
        AudioEngine audioEngine,
        ScreenCaptureEngine screenEngine,
        SpoolService spoolService,
        BoxService boxService,
        GitLabService gitLabService,
        WhisperService whisperService,
        AiService aiService,
        ConfigService configService)
    {
        _audioEngine = audioEngine;
        _screenEngine = screenEngine;
        _spoolService = spoolService;
        _boxService = boxService;
        _gitLabService = gitLabService;
        _whisperService = whisperService;
        _aiService = aiService;
        _configService = configService;

        // 会議テーマ切り替えイベントの連携
        _boxService.ThemeSelected += themeId =>
        {
            UpdateSelectedTheme(themeId);
        };

        // 画面キャプチャイベントの連携
        _screenEngine.OnCaptured += evt =>
        {
            lock (_lock)
            {
                if (_activeSession != null)
                {
                    _spoolService.RecordImageCaptured(_activeSession.SessionId, evt);
                    _latestCapturedImage = new SessionImageItem
                    {
                        FileName = evt.FileName,
                        RelativePath = evt.RelativePath,
                        ElapsedSeconds = evt.ElapsedSeconds,
                        Reason = evt.Reason,
                        Diff = evt.Diff,
                        Timestamp = evt.Timestamp
                    };
                }
            }
        };

        // 自己修復・自動フォールバック通知の連携
        _audioEngine.OnDeviceReconnected += msg =>
        {
            HealthNotice?.Invoke(msg);
        };

        _audioEngine.OnAudioWarning += msg =>
        {
            HealthWarning?.Invoke(msg);
        };

        _screenEngine.OnScreenStatusMessage += msg =>
        {
            HealthNotice?.Invoke(msg);
        };
    }

    /// <summary>
    /// 現在の健全性・死活監視ステータスを取得する
    /// </summary>
    public RecordingHealthStatus GetHealthStatus()
    {
        if (!IsRecording)
        {
            return new RecordingHealthStatus(
                "idle",
                PowerManagementService.IsSleepPrevented,
                _audioEngine.ReconnectCount,
                _screenEngine.FallbackCount,
                0,
                "idle",
                _audioEngine.ActivePlaybackDeviceName,
                _audioEngine.ActiveMicDeviceName,
                null);
        }

        var nowUtc = DateTime.UtcNow;
        int silenceSec = _audioEngine.LastNonSilentUtc > DateTime.MinValue
            ? Math.Max(0, (int)(nowUtc - _audioEngine.LastNonSilentUtc).TotalSeconds)
            : 0;
        int loopbackSilenceSec = _audioEngine.LastLoopbackNonSilentUtc > DateTime.MinValue
            ? Math.Max(0, (int)(nowUtc - _audioEngine.LastLoopbackNonSilentUtc).TotalSeconds)
            : 0;
        int micSilenceSec = _audioEngine.LastMicNonSilentUtc > DateTime.MinValue
            ? Math.Max(0, (int)(nowUtc - _audioEngine.LastMicNonSilentUtc).TotalSeconds)
            : 0;

        bool loopbackSilent = loopbackSilenceSec >= DeviceSilenceNoticeThresholdSec;
        bool micSilent = micSilenceSec >= DeviceSilenceNoticeThresholdSec;

        string? audioNoticeMsg = null;
        if (loopbackSilent && micSilent)
        {
            audioNoticeMsg = $"スピーカーとマイクの両方で音を拾っていません（スピーカー {loopbackSilenceSec}秒 / マイク {micSilenceSec}秒 無音）— 再生デバイス・マイク設定を確認してください";
        }
        else if (loopbackSilent)
        {
            audioNoticeMsg = !_audioEngine.HasDetectedLoopbackAudio
                ? $"スピーカーで音を拾っていません（{loopbackSilenceSec}秒間無音）— 再生デバイスの切り替え忘れを確認してください"
                : $"スピーカーで音を拾っていません（{loopbackSilenceSec}秒間無音）— 相手の無音または再生デバイス設定を確認してください";
        }
        else if (micSilent)
        {
            audioNoticeMsg = !_audioEngine.HasDetectedMicAudio
                ? $"マイクで音を拾っていません（{micSilenceSec}秒間無音）— マイクの選択やミュートを確認してください"
                : $"マイクで音を拾っていません（{micSilenceSec}秒間無音）— 発話中であればミュートやマイク設定を確認してください";
        }

        string? warningMsg = null;
        string overall = "healthy";

        if (_screenEngine.HealthStatus == "screen_locked")
        {
            overall = "warning";
            warningMsg = _screenEngine.LastWarningMessage ?? "画面ロック中 (解除後に自動再開します)";
        }
        else if (!string.IsNullOrEmpty(_audioEngine.LastWarningMessage))
        {
            overall = "warning";
            warningMsg = _audioEngine.LastWarningMessage;
        }

        return new RecordingHealthStatus(
            overall,
            PowerManagementService.IsSleepPrevented,
            _audioEngine.ReconnectCount,
            _screenEngine.FallbackCount,
            silenceSec,
            _screenEngine.HealthStatus,
            _audioEngine.ActivePlaybackDeviceName,
            _audioEngine.ActiveMicDeviceName,
            warningMsg,
            loopbackSilenceSec,
            micSilenceSec,
            _audioEngine.HasDetectedLoopbackAudio,
            _audioEngine.HasDetectedMicAudio,
            audioNoticeMsg);
    }

    /// <summary>
    /// 録音中にスピーカーまたはマイクのデバイスを無停止で切り替える
    /// </summary>
    public (bool Success, string Message) SwitchAudioDevices(
        string? playbackDeviceId,
        string? captureDeviceId,
        bool switchPlayback,
        bool switchCapture)
    {
        lock (_lock)
        {
            if (!_audioEngine.IsRecording)
            {
                return (false, "記録中ではありません。");
            }

            _audioEngine.SwitchDevices(playbackDeviceId, captureDeviceId, switchPlayback, switchCapture);

            if (switchPlayback && switchCapture)
            {
                AppLogger.Info($"🔄 録音中の音声デバイスを切り替えました (🔊 {_audioEngine.ActivePlaybackDeviceName} / 🎤 {_audioEngine.ActiveMicDeviceName})");
            }
            else if (switchPlayback)
            {
                AppLogger.Info($"🔄 録音中の再生デバイス(スピーカー)を切り替えました: 🔊 {_audioEngine.ActivePlaybackDeviceName}");
            }
            else if (switchCapture)
            {
                AppLogger.Info($"🔄 録音中のマイクデバイスを切り替えました: 🎤 {_audioEngine.ActiveMicDeviceName}");
            }

            return (true, "音声デバイスを切り替えました。");
        }
    }

    /// <summary>
    /// 記録を開始する (Web API および タスクトレイ共通)
    /// </summary>
    public Task<RecordingStartResult> StartRecordingAsync(RecordStartOptions? options = null)
    {
        lock (_lock)
        {
            if (_audioEngine.IsRecording || _screenEngine.IsCapturing)
            {
                return Task.FromResult(new RecordingStartResult(false, "既に記録中です。"));
            }

            int monitorIdx = options?.MonitorIndex ?? 0;
            var screenInfo = ScreenService.ResolveScreen(monitorIdx);

            var boxConfig = _configService.LoadConfig().Box;
            _selectedThemeId = options?.ThemeId ?? boxConfig.SelectedThemeId;
            var themeName = boxConfig.Themes.FirstOrDefault(t => t.Id == _selectedThemeId)?.Name;
            _currentMemo = string.IsNullOrWhiteSpace(options?.Memo) ? null : options.Memo.Trim();
            if (options?.AutoUploadOnStop.HasValue == true)
            {
                _sessionAutoUploadOverride = options.AutoUploadOnStop.Value;
            }
            bool plannedAutoUpload = _sessionAutoUploadOverride ?? boxConfig.AutoUploadOnStop;

            // スプールディレクトリとメタデータの初期化 (テーマも永続化)
            var session = _spoolService.CreateSession(monitorIdx, screenInfo.Name, _currentMemo, _selectedThemeId, themeName);
            _activeSession = new ActiveSessionState(session.SessionId, session.SpoolDirectory);
            _latestCapturedImage = null;
            _recordStartTime = DateTime.Now;

            var outputPath = Path.Combine(session.SpoolDirectory, "meeting_audio.wav");

            try
            {
                // 0. OSスリープ・画面消灯の完全抑止
                PowerManagementService.PreventSleepAndDisplayOff();

                // 1. 音声録音開始
                _audioEngine.StartRecording(outputPath, options?.PlaybackDeviceId, options?.CaptureDeviceId);

                // 2. 画面キャプチャ開始 (デフォルト有効)
                bool enableScreen = options?.EnableScreenCapture ?? true;
                if (enableScreen)
                {
                    var screenCfg = _configService.LoadConfig().Screen ?? new ScreenConfig();
                    var opt = new ScreenCaptureOptions
                    {
                        MonitorIndex = monitorIdx,
                        CheckIntervalMs = screenCfg.CheckIntervalMs,
                        MaxIntervalSec = screenCfg.MaxIntervalSec,
                        DiffAlgorithm = screenCfg.DiffAlgorithm,
                        PhashThreshold = screenCfg.PhashThreshold,
                        DiffThreshold = screenCfg.DiffThreshold,
                        MinIntervalSec = screenCfg.MinIntervalSec,
                        DebounceStabilityMs = screenCfg.DebounceStabilityMs,
                        JpegQuality = screenCfg.JpegQuality
                    };
                    _screenEngine.StartCapture(session.SpoolDirectory, opt);
                }

                // 3. 死活監視 Watchdog 開始
                StartWatchdogLoop();

                UpdateProgress("recording", "記録中", 0);

                string displayThemeName = themeName ?? _selectedThemeId ?? "既定";
                var memoInfo = !string.IsNullOrWhiteSpace(_currentMemo) ? $" [メモ: {_currentMemo}]" : "";
                var uploadInfo = plannedAutoUpload ? "" : " [自動UP: OFF(ローカル保留)]";
                AppLogger.Info($"🎙️ 会議記録を開始しました (テーマ: {displayThemeName}{memoInfo}{uploadInfo} / セッション: {session.SessionId})");
                RecordingStarted?.Invoke(session.SessionId);

                return Task.FromResult(new RecordingStartResult(
                    true, 
                    "記録を開始しました。", 
                    session.SessionId, 
                    session.SpoolDirectory, 
                    outputPath, 
                    enableScreen));
            }
            catch (Exception ex)
            {
                // ロールバック
                StopWatchdogLoop();
                PowerManagementService.RestorePowerSettings();

                if (_audioEngine.IsRecording)
                {
                    _ = _audioEngine.StopRecordingAsync();
                }
                if (_screenEngine.IsCapturing)
                {
                    _ = _screenEngine.StopCaptureAsync();
                }
                _activeSession = null;
                _latestCapturedImage = null;
                _recordStartTime = null;
                return Task.FromResult(new RecordingStartResult(false, $"記録開始に失敗しました: {ex.Message}"));
            }
        }
    }

    /// <summary>
    /// 録音中の死活監視 (Watchdog) ループを開始する
    /// </summary>
    private void StartWatchdogLoop()
    {
        StopWatchdogLoop();
        _watchdogCts = new CancellationTokenSource();
        var token = _watchdogCts.Token;

        Task.Run(async () =>
        {
            int tick = 0;
            while (!token.IsCancellationRequested && IsRecording)
            {
                try
                {
                    await Task.Delay(3000, token);
                    if (!IsRecording) break;
                    tick++;

                    // 1. 30秒ごとにOSのスリープ・画面OFF抑止タイマーを再パルス
                    if (tick % 10 == 0)
                    {
                        PowerManagementService.PulseKeepAlive();
                    }

                    var nowUtc = DateTime.UtcNow;

                    // 2. AudioEngine の書き込みストール監視 (6秒以上書き込みが止まっていたらデバイス再初期化を要求)
                    if (_audioEngine.IsRecording && _audioEngine.LastAudioWriteUtc > DateTime.MinValue)
                    {
                        double stalledSec = (nowUtc - _audioEngine.LastAudioWriteUtc).TotalSeconds;
                        if (stalledSec > 6.0)
                        {
                            Console.WriteLine($"[Watchdog] ⚠️ 音声書き込みの遅延({stalledSec:F1}秒)を検知しました。デバイス再接続を要求します。");
                            _audioEngine.RequestDeviceRefresh();
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Watchdog] 監視ループ例外: {ex.Message}");
                }
            }
        }, token);
    }

    private void StopWatchdogLoop()
    {
        try
        {
            _watchdogCts?.Cancel();
            _watchdogCts?.Dispose();
        }
        catch { /* ignore */ }
        finally
        {
            _watchdogCts = null;
        }
    }

    /// <summary>
    /// 手動スクリーンショットを撮影する
    /// </summary>
    public ScreenCaptureEvent? CaptureManual()
    {
        lock (_lock)
        {
            if (!_screenEngine.IsCapturing)
            {
                return null;
            }
            var ev = _screenEngine.CaptureManual();
            if (ev != null)
            {
                AppLogger.Info($"📸 手動スクリーンショットを撮影しました (通算 {_screenEngine.CapturedCount} 枚目)");
            }
            return ev;
        }
    }

    /// <summary>
    /// 記録を停止し、自動パイプライン (MP3化 -> Boxアップロード) を実行する
    /// </summary>
    public async Task<RecordingStopResult> StopRecordingAsync(bool? autoUpload = null, string? overrideThemeId = null, string? memo = null)
    {
        string? stoppingSessionId;
        string? stoppingSessionDir;
        string? stoppingMemo;
        bool? sessionAutoUploadOverride;

        lock (_lock)
        {
            if (!_audioEngine.IsRecording && !_screenEngine.IsCapturing && _activeSession == null)
            {
                return new RecordingStopResult(false, "記録中ではありません。");
            }

            stoppingSessionId = _activeSession?.SessionId;
            stoppingSessionDir = _activeSession?.SpoolDirectory;
            stoppingMemo = !string.IsNullOrWhiteSpace(memo) ? memo.Trim() : _currentMemo;
            sessionAutoUploadOverride = _sessionAutoUploadOverride;
            _activeSession = null;
            _latestCapturedImage = null;
            _recordStartTime = null;
            _currentMemo = null;
            // 次回の録音時は既定設定（通常ON）へ自動リセットして送り忘れを防止する
            _sessionAutoUploadOverride = null;
        }

        StopWatchdogLoop();
        PowerManagementService.RestorePowerSettings();

        try
        {
            if (_screenEngine.IsCapturing)
            {
                await _screenEngine.StopCaptureAsync();
            }

            if (_audioEngine.IsRecording)
            {
                await _audioEngine.StopRecordingAsync();
            }

            if (stoppingSessionId != null)
            {
                var memoInfo = !string.IsNullOrWhiteSpace(stoppingMemo) ? $" [メモ: {stoppingMemo}]" : "";
                AppLogger.Info($"⏹️ 会議記録を停止しました (セッション: {stoppingSessionId}{memoInfo} / スクショ: {_screenEngine.CapturedCount}枚)");
                RecordingStopped?.Invoke(stoppingSessionId);
            }

            AudioConversionResult? mp3Result = null;
            string? targetAudioPath = null;

            // 1. WAV -> MP3 自動軽量化 (24kHz Mono 64kbps)
            if (!string.IsNullOrEmpty(stoppingSessionDir))
            {
                var wavPath = Path.Combine(stoppingSessionDir, "meeting_audio.wav");
                var mp3Path = Path.Combine(stoppingSessionDir, "meeting_audio.mp3");

                if (File.Exists(wavPath))
                {
                    UpdateProgress("converting", "WAV音声をMP3へ高圧縮中...", 20);
                    PipelineProgress?.Invoke("audio", "WAV音声をMP3へ高圧縮中...");
                    mp3Result = AudioConverter.ConvertWavToMp3(wavPath, mp3Path, targetSampleRate: 24000, targetChannels: 1, desiredBitRate: 64000);
                    targetAudioPath = mp3Result.Success ? mp3Path : wavPath;
                    if (mp3Result.Success)
                    {
                        AppLogger.Info($"🎵 WAV音声をMP3へ高圧縮完了: {mp3Result.CompressedSizeBytes / 1024.0:F1} KB (圧縮率 {mp3Result.CompressionRatioPercent:F1}%)");
                    }
                }
            }

            // 2. メタデータの確定
            MeetingSessionMetadata? metadata = null;
            if (!string.IsNullOrEmpty(stoppingSessionDir))
            {
                metadata = _spoolService.FinishSession(stoppingSessionDir);
                if (metadata != null)
                {
                    if (!string.IsNullOrWhiteSpace(stoppingMemo))
                    {
                        metadata.Memo = stoppingMemo;
                    }
                    metadata.Pipeline.Audio = "success";
                    metadata.Pipeline.LastStep = "audio";
                    _spoolService.UpdateMetadata(metadata);
                }
            }

            var appConfig = _configService.LoadConfig();

            // 3. テーマの解決 (明示指定 > メタデータ永続化テーマ > セッション最新選択 > 設定ファイルの既定)
            string? effectiveThemeId = !string.IsNullOrWhiteSpace(overrideThemeId) 
                ? overrideThemeId 
                : (metadata?.ThemeId ?? _selectedThemeId ?? appConfig.Box.SelectedThemeId);

            // 4. Box アップロード判定 (明示引数 > セッション一時切替 > 既定設定)
            bool shouldUpload = autoUpload ?? sessionAutoUploadOverride ?? appConfig.Box.AutoUploadOnStop;
            BoxUploadResult? boxResult = null;

            if (shouldUpload && appConfig.Box.IsAuthenticated && !string.IsNullOrEmpty(stoppingSessionDir))
            {
                if (metadata != null)
                {
                    metadata.Pipeline.Upload = "running";
                    metadata.Pipeline.LastStep = "upload";
                    _spoolService.UpdateMetadata(metadata);
                }

                UpdateProgress("uploading", "BoxへZIP圧縮・アップロード準備中...", 40);
                PipelineProgress?.Invoke("upload", "Boxへ会議記録(ZIP)のアップロードを開始します...");
                boxResult = await _boxService.UploadSessionAsync(
                    stoppingSessionDir, 
                    metadata!, 
                    effectiveThemeId, 
                    onProgress: (pct, msg, badge) =>
                    {
                        int scaledPct = 40 + (int)(Math.Clamp(pct, 0, 100) * 0.55);
                        string phase = pct >= 90 ? "verifying" : "uploading";
                        UpdateProgress(phase, msg, scaledPct, badge);
                        PipelineProgress?.Invoke("upload", msg);
                    });

                if (boxResult.Success && metadata != null)
                {
                    metadata.Pipeline.Upload = "success";
                    string doneMsg = boxResult.PushSent == false
                        ? "✅ BoxへのZIP格納完了（⚠️ 後段サーバ通知は後で自動再キック）"
                        : "✅ BoxへのZIPアップロード完了！";
                    UpdateProgress("completed", doneMsg, 100);
                    PipelineCompleted?.Invoke(doneMsg);
                }
                else if (metadata != null)
                {
                    metadata.Pipeline.Upload = "error";
                    metadata.Pipeline.ErrorMessage = boxResult.Message;
                    _spoolService.UpdateMetadata(metadata);
                    UpdateProgress("error", $"⚠️ Boxアップロードエラー: {boxResult.Message} (スプールに安全保持)", 0);
                    PipelineFailed?.Invoke("upload", boxResult.Message);
                    AppLogger.Warn($"⚠️ Boxアップロードに失敗したため、会議記録はローカルスプールに安全保持されました (セッション: {stoppingSessionId})");
                }
            }
            else if (metadata != null)
            {
                metadata.Pipeline.Upload = "skipped";
                _spoolService.UpdateMetadata(metadata);
                string reason = !appConfig.Box.IsAuthenticated
                    ? "Box未認証のため自動アップロード保留"
                    : (!shouldUpload ? "自動アップロードOFFのためローカル保留" : "アップロード保留");
                UpdateProgress("completed", $"会議記録をローカルに保管しました（{reason}）。", 100);
                PipelineCompleted?.Invoke("会議記録のローカル保存が完了しました。");
                AppLogger.Info($"📁 会議記録をローカルに保管しました ({reason} / セッション: {stoppingSessionId})");
            }

            return new RecordingStopResult(
                true,
                "記録を停止・保存しました。",
                stoppingSessionId,
                _audioEngine.CurrentOutputFile,
                _screenEngine.CapturedCount,
                mp3Result,
                null,
                null,
                null,
                boxResult,
                metadata?.Pipeline);
        }
        catch (Exception ex)
        {
            UpdateProgress("error", $"❌ 停止処理エラー: {ex.Message}", 0);
            PipelineFailed?.Invoke("error", ex.Message);
            return new RecordingStopResult(false, $"停止処理に失敗しました: {ex.Message}");
        }
    }
}
