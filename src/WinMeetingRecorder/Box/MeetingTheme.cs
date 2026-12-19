using System.Text.Json.Serialization;

namespace WinMeetingRecorder.Box;

/// <summary>
/// config.json に定義される会議テーマ設定モデル
/// </summary>
public class MeetingTheme
{
    public const string PersonalBoxIdKeyword = "personal";

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("box_folder_id")]
    public string BoxFolderId { get; set; } = "";

    /// <summary>
    /// 明示的に個人専用フォルダテーマとして指定するフラグ (任意)
    /// </summary>
    [JsonPropertyName("is_personal")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? IsPersonalFlag { get; set; }

    /// <summary>
    /// config.json で "box_id" または "folder_id" と記載されても読み書きできるようにするエイリアス
    /// </summary>
    [JsonPropertyName("box_id")]
    public string? BoxId
    {
        get => BoxFolderId;
        set
        {
            if (!string.IsNullOrEmpty(value))
                BoxFolderId = value;
        }
    }

    [JsonPropertyName("folder_id")]
    public string? FolderId
    {
        get => BoxFolderId;
        set
        {
            if (!string.IsNullOrEmpty(value))
                BoxFolderId = value;
        }
    }

    /// <summary>
    /// ログイン中ユーザー自身のBox個人領域に専用フォルダを自動作成して保存する「個人限」テーマかどうか
    /// </summary>
    [JsonIgnore]
    public bool IsPersonal =>
        IsPersonalFlag == true ||
        string.Equals(Id, "personal", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(BoxFolderId, PersonalBoxIdKeyword, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(BoxFolderId, "auto_personal", StringComparison.OrdinalIgnoreCase);
}
