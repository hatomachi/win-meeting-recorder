using System.Text.Json.Serialization;

namespace WinMeetingRecorder.Config;

/// <summary>
/// 後段の社内文字起こし・議事録生成サーバへのPUSH通知および未処理ZIP自動再キック設定
/// (※パブリックリポジトリ保護のため、社内URLや認証情報は初期値を空とし外部 config.json で注入する)
/// </summary>
public class BackendConfig
{
    /// <summary>
    /// アップロード完了後に処理をキックする後段社内サーバのPUSH通知先URL
    /// (例: "https://internal-minutes.corp.local/api/kick" / 空の場合はPUSH通知をスキップ)
    /// </summary>
    public string PushUrl { get; set; } = "";

    /// <summary>
    /// 後段サーバ認証用トークン / APIキー (任意)
    /// </summary>
    public string AuthToken { get; set; } = "";

    /// <summary>
    /// AuthToken を付与するHTTPヘッダ名 (既定: "Authorization" -> Bearer 付与、"X-Api-Key" 等の場合はそのまま設定)
    /// </summary>
    public string AuthHeaderName { get; set; } = "Authorization";

    /// <summary>
    /// 社内サーバ宛て通信時にOS/環境変数のプロキシ設定をバイパスして直接接続するか (デフォルト: true)
    /// </summary>
    public bool BypassProxy { get; set; } = true;

    /// <summary>
    /// 社内プライベートCA・自己署名SSL証明書エラーを無視するか (デフォルト: false)
    /// </summary>
    public bool IgnoreSslErrors { get; set; } = false;

    /// <summary>
    /// PUSH通知リクエストのタイムアウト秒数 (デフォルト: 30秒)
    /// </summary>
    public int TimeoutSec { get; set; } = 30;

    /// <summary>
    /// Box Token Exchange (Downscope) により対象フォルダのみに権限を絞った一時トークンを渡すか (デフォルト: true)
    /// false の場合は本人の通常AccessToken (約1時間失効・RefreshTokenは含まない) を渡す
    /// </summary>
    public bool UseDownscopedToken { get; set; } = true;

    /// <summary>
    /// ダウンスコープ時に付与するBoxスコープ一覧 (スペース区切り)
    /// </summary>
    public string DownscopeScopes { get; set; } = "base_explorer item_download item_upload item_rename item_delete";

    /// <summary>
    /// Box親フォルダ直下に未処理のまま一定時間残っているZIPを検知して自動再キックするか (デフォルト: true)
    /// </summary>
    public bool EnableAutoRekick { get; set; } = true;

    /// <summary>
    /// 未処理取りこぼしと判定するまでの経過分数 (デフォルト: 30分)
    /// ※現在文字起こし処理中のZIPを二重キックしないための猶予時間
    /// </summary>
    public int RekickStaleMinutes { get; set; } = 30;

    /// <summary>
    /// 未処理ZIPを定期チェックするバックグラウンド周期 (分, デフォルト: 30分, 0以下で定期タイマー無効)
    /// </summary>
    public int RekickCheckIntervalMinutes { get; set; } = 30;

    /// <summary>
    /// 共有フォルダ (社員限定・全体共有) の再キック対象を「自分がアップロードしたZIPのみ」に限定するか (デフォルト: true)
    /// ※社員全員のクライアントからの一斉多重再キック (Thundering Herd) を防止
    /// </summary>
    public bool RekickSharedOwnFilesOnly { get; set; } = true;

    /// <summary>
    /// 同梱 config.json からの自動同期トラッキング用 (管理者が配布 config.json の PushUrl を更新した際に検知)
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LastSyncedBundledPushUrl { get; set; }

    /// <summary>
    /// PUSH通知が有効（URL設定済み）かどうか
    /// </summary>
    [JsonIgnore]
    public bool IsConfigured => !string.IsNullOrWhiteSpace(PushUrl);
}
