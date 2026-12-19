namespace WinMeetingRecorder.Ui;

public static class IndexHtml
{
    public const string Content = """
<!DOCTYPE html>
<html lang="ja">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>WinMeetingRecorder - 会議記録クライアント</title>
  <script src="https://cdn.tailwindcss.com"></script>
</head>
<body class="bg-slate-900 text-slate-100 min-h-screen flex flex-col items-center justify-start py-6 px-4 font-sans select-none">
  <div class="w-full max-w-2xl bg-slate-800 rounded-2xl shadow-2xl border border-slate-700 p-5 md:p-6 space-y-4">
    
    <!-- 1. ヘッダー -->
    <div class="flex items-center justify-between pb-2 border-b border-slate-700/80">
      <div class="flex items-center space-x-2.5">
        <span class="text-2xl">🎙️</span>
        <div>
          <h1 class="text-base font-bold tracking-tight text-white flex items-center space-x-2">
            <span>WinMeetingRecorder</span>
            <span id="boxAuthBadge" class="text-[10px] font-normal px-2 py-0.5 rounded bg-slate-800 text-slate-400">確認中...</span>
          </h1>
        </div>
      </div>
      <div class="flex items-center space-x-2">
        <button id="boxLoginQuickBtn" class="hidden px-2.5 py-1 rounded text-xs font-semibold bg-blue-600 hover:bg-blue-500 text-white transition flex items-center space-x-1">
          <span>🌐</span>
          <span>Boxログイン</span>
        </button>
        <button id="openSettingsBtn" title="詳細設定を開く" class="p-1.5 rounded-lg bg-slate-700/60 hover:bg-slate-700 text-slate-300 hover:text-white transition flex items-center">
          <span class="text-sm">⚙️</span>
        </button>
        <button id="shutdownBtn" title="アプリを終了" class="p-1.5 rounded-lg bg-slate-700/60 hover:bg-rose-900/60 text-slate-400 hover:text-rose-200 transition flex items-center">
          <span class="text-sm">✕</span>
        </button>
      </div>
    </div>

    <!-- 2. 【現在の会議】カード (待機中 / 録音中) -->
    <div id="currentSessionCard" class="bg-slate-900/70 border border-slate-700/80 rounded-xl p-4 space-y-3 shadow-inner">
      
      <!-- 行1: ステータス・タイマー ＆ テーマ2連スイッチ ＆ 記録開始/停止ボタン -->
      <div class="flex items-center justify-between gap-2 flex-wrap">
        
        <!-- 左: ステータス ＆ タイマー -->
        <div class="flex items-center space-x-2">
          <div id="statusBadge" class="px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-500/20 text-emerald-400 border border-emerald-500/30 flex items-center space-x-1.5">
            <span id="recordBtnIcon" class="w-2 h-2 rounded-full bg-emerald-400"></span>
            <span id="timerText">待機中</span>
          </div>
        </div>

        <!-- 中央: 保存先テーマ 3択セグメントスイッチ (インライン: 社員限定 / 全体共有 / 個人限) -->
        <div class="flex items-center space-x-1">
          <div id="themeSegmentContainer" class="inline-flex rounded-lg bg-slate-950 p-0.5 border border-slate-700/80">
            <!-- JSで動的生成: 例 [ 👥 社員限定 ] [ 🌐 全体共有 ] [ 🔒 個人限 ] -->
            <button class="px-2.5 py-1 rounded-md text-xs font-medium text-slate-400">テーマ読込中...</button>
          </div>
          <select id="themeSelect" class="hidden"></select>
        </div>

        <!-- 右: 記録アクションボタン (開始/停止 ＆ 手動スクショ) -->
        <div class="flex items-center space-x-1.5">
          <button id="screenshotBtn" disabled title="即座に画面キャプチャ" class="hidden px-2.5 py-1.5 rounded-lg font-medium text-xs bg-slate-800 text-slate-500 transition cursor-not-allowed">
            <span>📸</span>
          </button>
          <button id="recordBtn" class="px-4 py-1.5 rounded-lg font-bold text-xs bg-rose-600 hover:bg-rose-500 text-white shadow-md shadow-rose-600/30 transition flex items-center space-x-1.5">
            <span class="w-2 h-2 rounded-full bg-white"></span>
            <span id="recordBtnText">記録開始</span>
          </button>
        </div>
      </div>

      <!-- 行2: 会議メモ (1行・任意) ＋ 今回のBox自動UPトグル -->
      <div class="flex items-center gap-2 flex-wrap sm:flex-nowrap">
        <div class="relative flex-1 min-w-[200px]">
          <div class="flex items-center space-x-2 bg-slate-950 border border-slate-700/80 rounded-lg px-2.5 py-1.5 focus-within:border-indigo-500 transition">
            <span class="text-xs text-slate-400">📝</span>
            <input 
              type="text" 
              id="meetingMemoInput" 
              placeholder="会議メモ / 件名 (例: ○○定例、△△さん1on1 等・空欄でもOK)" 
              class="flex-1 bg-transparent text-xs text-slate-200 placeholder-slate-500 focus:outline-none"
            />
            <span id="memoSaveStatus" class="text-[10px] text-emerald-400 opacity-0 transition-opacity">保存済 ✓</span>
          </div>
        </div>
        <button
          id="sessionAutoUploadBtn"
          type="button"
          role="switch"
          aria-checked="true"
          title="今回の録音停止時にBoxへ自動アップロードするか切替（予備録音時はOFFでローカル保留・次回録音時に既定へ自動復帰）"
          class="shrink-0 inline-flex items-center space-x-2 px-2.5 py-1.5 rounded-lg border text-xs font-semibold transition cursor-pointer bg-slate-950/90 border-emerald-500/40 text-emerald-300 hover:bg-slate-900"
        >
          <span id="sessionAutoUploadIcon" class="text-xs">📤</span>
          <span id="sessionAutoUploadText" class="text-[11px] whitespace-nowrap">Box自動UP</span>
          <span id="sessionAutoUploadTrack" class="relative inline-flex h-4 w-7 items-center rounded-full bg-emerald-600 transition-colors">
            <span id="sessionAutoUploadThumb" class="inline-block h-3 w-3 transform rounded-full bg-white shadow transition-transform translate-x-3.5"></span>
          </span>
        </button>
      </div>

      <!-- 行3: Zoom風インラインデバイスピル ＆ 音量メーター -->
      <div class="flex items-center justify-between text-xs pt-1 border-t border-slate-800/80 gap-2 flex-wrap">
        
        <div class="flex items-center space-x-2 flex-wrap gap-y-1">
          <!-- マイク ピル (音量メーター付き) -->
          <div id="micPill" class="relative inline-flex items-center bg-slate-950/80 hover:bg-slate-800/80 border border-slate-700/70 rounded-lg px-2 py-1 transition group">
            <span class="text-xs mr-1.5">🎤</span>
            <!-- リアルタイム音量ミニインジケーター (4本バー) -->
            <div class="flex items-end space-x-0.5 h-3 mr-1.5" title="マイク入力レベル">
              <span id="vBar1" class="w-0.5 h-1 bg-slate-700 rounded-full transition-all duration-75"></span>
              <span id="vBar2" class="w-0.5 h-2 bg-slate-700 rounded-full transition-all duration-75"></span>
              <span id="vBar3" class="w-0.5 h-2.5 bg-slate-700 rounded-full transition-all duration-75"></span>
              <span id="vBar4" class="w-0.5 h-3 bg-slate-700 rounded-full transition-all duration-75"></span>
            </div>
            <select id="captureSelect" class="bg-transparent text-[11px] text-slate-300 font-medium focus:outline-none cursor-pointer pr-4 appearance-none">
              <option value="">既定のマイク</option>
            </select>
            <span class="absolute right-1.5 text-[9px] text-slate-500 pointer-events-none">▾</span>
          </div>

          <!-- スピーカー ピル (音量メーター付き) -->
          <div id="speakerPill" class="relative inline-flex items-center bg-slate-950/80 hover:bg-slate-800/80 border border-slate-700/70 rounded-lg px-2 py-1 transition group">
            <span class="text-xs mr-1.5">🔊</span>
            <!-- リアルタイム音量ミニインジケーター (4本バー) -->
            <div class="flex items-end space-x-0.5 h-3 mr-1.5" title="スピーカー(Loopback)入力レベル">
              <span id="sBar1" class="w-0.5 h-1 bg-slate-700 rounded-full transition-all duration-75"></span>
              <span id="sBar2" class="w-0.5 h-2 bg-slate-700 rounded-full transition-all duration-75"></span>
              <span id="sBar3" class="w-0.5 h-2.5 bg-slate-700 rounded-full transition-all duration-75"></span>
              <span id="sBar4" class="w-0.5 h-3 bg-slate-700 rounded-full transition-all duration-75"></span>
            </div>
            <select id="playbackSelect" class="bg-transparent text-[11px] text-slate-300 font-medium focus:outline-none cursor-pointer pr-4 appearance-none">
              <option value="">既定の再生デバイス</option>
            </select>
            <span class="absolute right-1.5 text-[9px] text-slate-500 pointer-events-none">▾</span>
          </div>

          <!-- 画面 ピル -->
          <div class="relative inline-flex items-center bg-slate-950/80 hover:bg-slate-800/80 border border-slate-700/70 rounded-lg px-2 py-1 transition group">
            <span class="text-xs mr-1">🖥️</span>
            <select id="screenSelect" class="bg-transparent text-[11px] text-slate-300 font-medium focus:outline-none cursor-pointer pr-4 appearance-none">
              <option value="0">プライマリディスプレイ</option>
            </select>
            <span class="absolute right-1.5 text-[9px] text-slate-500 pointer-events-none">▾</span>
          </div>
        </div>

        <!-- 右端: 撮影プレビューピル (ライブサムネ ＋ 枚数) -->
        <button id="shotPreviewBtn" type="button" disabled title="撮影済みスクリーンショットをプレビュー" class="group flex items-center space-x-2 px-2.5 py-1 rounded-lg bg-slate-950/70 border border-slate-800 text-[11px] text-slate-500 transition cursor-default">
          <div id="shotThumbWrapper" class="hidden relative w-9 h-5 rounded overflow-hidden border border-slate-600/80 bg-slate-900 shrink-0 shadow-sm">
            <img id="shotLatestThumb" src="" alt="最新スクショ" class="w-full h-full object-cover" />
            <span class="absolute top-0.5 right-0.5 w-1.5 h-1.5 rounded-full bg-emerald-400 ring-1 ring-slate-950"></span>
          </div>
          <span id="shotCountIcon" class="text-xs">🖼️</span>
          <span id="shotCountText" class="font-mono">撮影: 0 枚</span>
          <span id="shotPreviewHint" class="hidden text-[10px] text-indigo-400 group-hover:text-indigo-300 font-semibold">プレビュー ↗</span>
        </button>
      </div>

      <!-- 行4: 無音検知・画面ロック等の警告表示 (警告発生時のみ表示) -->
      <div id="healthWarningBanner" class="hidden bg-amber-950/60 border border-amber-500/40 rounded-lg px-3 py-1.5 text-[11px] text-amber-300 flex items-center space-x-2">
        <span class="shrink-0">⚠️</span>
        <span id="healthWarningText" class="leading-snug"></span>
      </div>

      <!-- 隠し互換用 (既存スクリプト・ヘルスモニター用) -->
      <div class="hidden">
        <div id="audioLevelBar"></div>
        <div id="audioLevelText">0%</div>
        <button id="refreshThemesBtn"></button>
        <div id="healthGuardBar"></div>
        <div id="healthStatusLabel"></div>
        <div id="healthDeviceSummary"></div>
      </div>
    </div>

    <!-- 3. アップロード進捗表示エリア (停止後インライン表示) -->
    <div id="uploadProgressContainer" class="hidden bg-slate-950/90 border border-blue-500/40 rounded-xl p-3.5 space-y-2">
      <div class="flex items-center justify-between text-xs">
        <div class="flex items-center space-x-2">
          <span class="animate-spin text-blue-400">🔄</span>
          <span id="uploadStatusText" class="font-semibold text-blue-300">Boxへアップロード準備中...</span>
        </div>
        <span id="uploadCountBadge" class="text-[10px] px-2 py-0.5 rounded bg-blue-900/50 text-blue-300 font-mono">0%</span>
      </div>
      <div class="w-full bg-slate-900 rounded-full h-2 overflow-hidden border border-slate-700">
        <div id="uploadProgressBar" class="bg-blue-500 h-2 rounded-full transition-all duration-200" style="width: 0%"></div>
      </div>
      <div id="uploadSuccessMessage" class="hidden text-xs text-emerald-400 flex items-center justify-between pt-0.5">
        <span>✅ BoxへのZIPアップロードが完了しました！</span>
        <a id="boxFolderLink" href="#" target="_blank" class="text-indigo-400 hover:underline flex items-center space-x-1 font-semibold">
          <span>Boxで確認</span>
          <span>↗</span>
        </a>
      </div>
    </div>

    <!-- 4. 未送信スプール一覧 (0件時は完全非表示) -->
    <div id="pendingSpoolArea" class="hidden border border-amber-500/40 rounded-xl bg-amber-950/20 p-3 space-y-2.5">
      <div class="flex items-center justify-between text-xs">
        <span class="font-semibold text-amber-300 flex items-center space-x-1.5">
          <span>📁</span>
          <span id="pendingTitle">未送信スプール</span>
        </span>
        <button id="refreshPendingBtn" class="text-[11px] text-slate-400 hover:text-slate-200 flex items-center space-x-1">
          <span>🔄</span>
          <span>更新</span>
        </button>
      </div>
      <div id="pendingList" class="space-y-2 max-h-56 overflow-y-auto"></div>
    </div>

    <!-- 5. 動作ログステータスバー ＆ ワンクリック展開コンソール (案1) -->
    <div class="border border-slate-700/70 rounded-xl bg-slate-950/40 overflow-hidden text-xs">
      <!-- 1行ステータスバー (折りたたみ時) -->
      <div id="logStatusBar" class="px-3 py-2 flex items-center justify-between hover:bg-slate-800/40 transition cursor-pointer select-none">
        <div class="flex items-center space-x-2 truncate mr-2 flex-1">
          <span class="text-slate-400">📜</span>
          <span id="latestLogSummary" class="text-[11px] text-slate-400 truncate">ログ取得中...</span>
        </div>
        <button id="toggleLogBtn" class="text-[11px] text-indigo-400 hover:text-indigo-300 flex items-center space-x-1 font-medium shrink-0">
          <span id="toggleLogText">展開</span>
          <span id="toggleLogArrow">▼</span>
        </button>
      </div>

      <!-- 展開コンソール本体 (デフォルト非表示) -->
      <div id="logExpandedArea" class="hidden border-t border-slate-800 p-3 space-y-2 bg-slate-950/90">
        <div class="flex items-center justify-between text-[11px] text-slate-400 pb-1 border-b border-slate-800/80">
          <div class="flex items-center space-x-2">
            <span class="font-semibold text-slate-300">動作ログ ＆ Box格納履歴</span>
          </div>
          <div class="flex items-center space-x-3">
            <label class="flex items-center space-x-1 cursor-pointer select-none">
              <input type="checkbox" id="autoScrollLogs" checked class="rounded bg-slate-900 border-slate-700 text-indigo-500 focus:ring-0">
              <span>追従</span>
            </label>
            <button id="refreshLogsBtn" class="hover:text-slate-200">🔄 更新</button>
            <button id="clearLogsBtn" class="hover:text-rose-300">🗑️ クリア</button>
          </div>
        </div>
        <div id="logConsole" class="w-full h-44 font-mono text-[11px] leading-relaxed overflow-y-auto space-y-1 text-slate-300 select-text p-1">
          <div class="text-slate-500 text-[10px]">ログ取得中...</div>
        </div>
      </div>
    </div>

    <!-- 6. ⚙️ 設定モーダル (普段は非表示) -->
    <div id="settingsModal" class="hidden fixed inset-0 z-50 bg-black/70 backdrop-blur-sm flex items-center justify-center p-4">
      <div class="w-full max-w-xl bg-slate-900 border border-slate-700 rounded-2xl shadow-2xl p-5 space-y-4 max-h-[90vh] overflow-y-auto">
        
        <div class="flex items-center justify-between pb-3 border-b border-slate-800">
          <h2 class="text-sm font-bold text-white flex items-center space-x-2">
            <span>⚙️</span>
            <span>詳細設定 (Box連携・後段サーバ ＆ 画面キャプチャ)</span>
          </h2>
          <button id="closeSettingsBtn" class="text-slate-400 hover:text-white text-lg p-1">✕</button>
        </div>

        <!-- Box 連携設定 -->
        <div class="border border-slate-800 rounded-xl bg-slate-950/50 p-3.5 space-y-2.5 text-xs">
          <h3 class="font-semibold text-slate-300 flex items-center space-x-1.5">
            <span>📦</span>
            <span>Box API 連携設定</span>
          </h3>
          <div class="space-y-2">
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">Box Client ID</label>
              <input type="text" id="boxClientId" placeholder="Client ID" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">Box Client Secret</label>
              <div class="relative">
                <input type="password" id="boxClientSecret" placeholder="Client Secret" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200 pr-14">
                <button type="button" id="toggleSecretVisibility" class="absolute right-2 top-1 text-[10px] text-slate-400 hover:text-slate-200">表示</button>
              </div>
            </div>
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">企業・独自ドメイン (任意・SSO認可画面用)</label>
              <input type="text" id="boxDomain" placeholder="例: mycompany" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">「🔒 個人限」用の個人専用Boxフォルダ名</label>
              <input type="text" id="boxPersonalFolderName" placeholder="WinMeetingRecorder_個人用" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
              <p class="text-[10px] text-slate-500 mt-0.5">※ 「🔒 個人限」を選ぶと、ログイン中ユーザー自身のBoxルート直下にこの名前で自動作成されます。</p>
            </div>
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">既定フォールバックBoxフォルダID (任意)</label>
              <input type="text" id="boxSharedFolderId" placeholder="テーマ設定外の予備ID" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
              <p class="text-[10px] text-slate-500 mt-0.5">※ 共有テーマ（社員限定・全体共有）のフォルダIDは exe同フォルダの config.json で設定します。</p>
            </div>
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">Developer Token (一時テスト用・任意)</label>
              <div class="relative">
                <input type="password" id="boxDevToken" placeholder="一時テスト用トークン" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200 pr-14">
                <button type="button" id="toggleDevTokenVisibility" class="absolute right-2 top-1 text-[10px] text-slate-400 hover:text-slate-200">表示</button>
              </div>
            </div>
            <div class="flex items-center space-x-2 pt-1">
              <label class="flex items-center space-x-1.5 cursor-pointer">
                <input type="checkbox" id="boxAutoUpload" checked class="rounded bg-slate-900 border-slate-700 text-indigo-600 focus:ring-0">
                <span class="text-slate-300 text-[11px]">停止時にBoxへ自動ZIP送信＆スプール消去</span>
              </label>
            </div>
            <div class="flex items-center space-x-2">
              <label class="flex items-center space-x-1.5 cursor-pointer">
                <input type="checkbox" id="boxBypassProxy" class="rounded bg-slate-900 border-slate-700 text-indigo-600 focus:ring-0">
                <span class="text-slate-400 text-[11px]">プロキシをバイパスして直接接続</span>
              </label>
            </div>
            <div class="flex space-x-2 pt-1.5">
              <button id="startBoxLoginBtn" class="flex-1 py-1.5 rounded bg-blue-600 hover:bg-blue-500 text-white font-medium transition text-xs">
                🌐 ブラウザでBoxログイン
              </button>
              <button id="saveBoxConfigBtn" class="flex-1 py-1.5 rounded bg-indigo-600 hover:bg-indigo-500 text-white font-medium transition text-xs">
                💾 設定保存
              </button>
            </div>
            <div id="boxStatusResult" class="text-[10px] min-h-[1rem] break-all text-slate-400"></div>
          </div>
        </div>

        <!-- 後段社内サーバ連携 (PUSH通知 ＆ 未処理ZIP自動再キック) -->
        <div class="border border-slate-800 rounded-xl bg-slate-950/50 p-3.5 space-y-2.5 text-xs">
          <h3 class="font-semibold text-slate-300 flex items-center space-x-1.5">
            <span>📣</span>
            <span>後段社内サーバ連携 (一時トークンPUSH通知 ＆ 未処理ZIP自動再キック)</span>
          </h3>
          <div class="space-y-2">
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">後段サーバ PUSH通知先URL (config.json 外出し可)</label>
              <input type="text" id="backendPushUrl" placeholder="例: https://internal-server.corp.local/api/kick (空欄でPUSH無効)" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
            <div class="grid grid-cols-3 gap-2">
              <div>
                <label class="block text-slate-400 text-[11px] mb-0.5">認証ヘッダ名</label>
                <input type="text" id="backendAuthHeaderName" placeholder="Authorization" value="Authorization" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
              </div>
              <div class="col-span-2">
                <label class="block text-slate-400 text-[11px] mb-0.5">認証トークン / APIキー (任意)</label>
                <div class="relative">
                  <input type="password" id="backendAuthToken" placeholder="未設定ならヘッダ付与なし" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200 pr-14">
                  <button type="button" id="toggleBackendTokenVisibility" class="absolute right-2 top-1 text-[10px] text-slate-400 hover:text-slate-200">表示</button>
                </div>
              </div>
            </div>
            <div class="space-y-1.5 pt-1">
              <label class="flex items-center space-x-1.5 cursor-pointer">
                <input type="checkbox" id="backendBypassProxy" checked class="rounded bg-slate-900 border-slate-700 text-indigo-600 focus:ring-0">
                <span class="text-slate-300 text-[11px]">プロキシをバイパスして社内サーバへ直接通信する (推奨)</span>
              </label>
              <label class="flex items-center space-x-1.5 cursor-pointer">
                <input type="checkbox" id="backendIgnoreSsl" class="rounded bg-slate-900 border-slate-700 text-indigo-600 focus:ring-0">
                <span class="text-slate-400 text-[11px]">社内プライベートCA・自己署名SSL証明書エラーを無視する</span>
              </label>
              <label class="flex items-center space-x-1.5 cursor-pointer">
                <input type="checkbox" id="backendUseDownscope" checked class="rounded bg-slate-900 border-slate-700 text-teal-600 focus:ring-0">
                <span class="text-slate-300 text-[11px]">対象Boxフォルダのみに権限を絞った一時トークン (Downscope) を渡す</span>
              </label>
              <label class="flex items-center space-x-1.5 cursor-pointer">
                <input type="checkbox" id="backendEnableAutoRekick" checked class="rounded bg-slate-900 border-slate-700 text-indigo-600 focus:ring-0">
                <span class="text-slate-300 text-[11px]">親フォルダ直下に未処理のまま残っているZIPを検知して自動再キックする</span>
              </label>
              <label class="flex items-center space-x-1.5 cursor-pointer">
                <input type="checkbox" id="backendRekickOwnOnly" checked class="rounded bg-slate-900 border-slate-700 text-indigo-600 focus:ring-0">
                <span class="text-slate-400 text-[11px]">共有フォルダは自分がアップロードしたZIPのみ再キック (全員からの多重実行防止)</span>
              </label>
            </div>
            <div class="grid grid-cols-2 gap-2 text-[11px] pt-0.5">
              <div>
                <label class="block text-slate-400 mb-0.5">未処理判定までの猶予時間 (分)</label>
                <input type="number" id="backendRekickStaleMin" min="0" max="1440" value="30" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
              </div>
              <div>
                <label class="block text-slate-400 mb-0.5">定期チェック間隔 (分, 0で無効)</label>
                <input type="number" id="backendRekickIntervalMin" min="0" max="1440" value="30" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
              </div>
            </div>
            <div>
              <label class="block text-slate-400 text-[11px] mb-0.5">Downscope スコープ指定</label>
              <input type="text" id="backendDownscopeScopes" value="base_explorer item_download item_upload item_rename item_delete" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 font-mono text-[11px] text-slate-300">
            </div>
            <div class="flex flex-wrap gap-2 pt-1.5">
              <button id="testBackendBtn" type="button" class="flex-1 py-1.5 px-2 rounded bg-slate-800 hover:bg-slate-700 border border-slate-700 text-slate-200 font-medium transition text-xs whitespace-nowrap">
                📡 疎通テスト
              </button>
              <button id="manualRekickBtn" type="button" class="flex-1 py-1.5 px-2 rounded bg-teal-700 hover:bg-teal-600 text-white font-medium transition text-xs whitespace-nowrap">
                🔄 未処理ZIP確認・再キック
              </button>
              <button id="saveBackendConfigBtn" type="button" class="flex-1 py-1.5 px-2 rounded bg-indigo-600 hover:bg-indigo-500 text-white font-medium transition text-xs whitespace-nowrap">
                💾 サーバ設定保存
              </button>
            </div>
            <div id="backendStatusResult" class="text-[10px] min-h-[1rem] break-all text-slate-400"></div>
          </div>
        </div>

        <!-- 画面キャプチャ設定 -->
        <div class="border border-slate-800 rounded-xl bg-slate-950/50 p-3.5 space-y-2.5 text-xs">
          <h3 class="font-semibold text-slate-300 flex items-center space-x-1.5">
            <span>📸</span>
            <span>画面キャプチャ＆差分検知設定</span>
          </h3>
          <div class="grid grid-cols-2 gap-2 text-[11px]">
            <div>
              <label class="block text-slate-400 mb-0.5">監視周期 (秒)</label>
              <input type="number" id="screenCheckIntervalSec" min="1" max="60" value="5" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
            <div>
              <label class="block text-slate-400 mb-0.5">定期強制保存 (秒, 0で無効)</label>
              <input type="number" id="screenMaxIntervalSec" min="0" max="600" value="0" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
          </div>
          <div>
            <label class="block text-slate-400 text-[11px] mb-0.5">差分アルゴリズム</label>
            <select id="screenDiffAlgorithm" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-xs text-slate-200">
              <option value="phash">pHash 8x8 DCT (推奨・過剰撮影防止・スライド変化検知)</option>
              <option value="hybrid">Hybrid (輝度差＋面積比率)</option>
            </select>
          </div>
          <div class="grid grid-cols-2 gap-2 text-[11px]">
            <div>
              <label class="block text-slate-400 mb-0.5">pHashハミング距離閾値</label>
              <input type="number" id="screenPhashThreshold" min="1" max="64" value="5" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
            <div>
              <label class="block text-slate-400 mb-0.5">最小クールダウン (秒)</label>
              <input type="number" id="screenMinIntervalSec" min="1" max="30" value="2" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
          </div>
          <div class="grid grid-cols-2 gap-2 text-[11px]">
            <div>
              <label class="block text-slate-400 mb-0.5">JPEG品質 (%)</label>
              <input type="number" id="screenJpegQuality" min="10" max="100" value="80" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
            <div>
              <label class="block text-slate-400 mb-0.5">デバウンス安定待ち (ms)</label>
              <input type="number" id="screenDebounceMs" min="0" max="2000" step="100" value="500" class="w-full bg-slate-900 border border-slate-700 rounded px-2.5 py-1 text-slate-200">
            </div>
          </div>
          <button id="saveScreenConfigBtn" class="w-full py-1.5 rounded bg-indigo-600 hover:bg-indigo-500 text-white font-medium transition text-xs mt-1">
            💾 画面設定保存
          </button>
          <div id="screenStatusResult" class="text-[10px] min-h-[1rem] break-all text-slate-400"></div>
        </div>

      </div>
    </div>

    <!-- 7. 📸 スクリーンショットプレビュー・ギャラリーモーダル -->
    <div id="imageGalleryModal" class="hidden fixed inset-0 z-50 bg-slate-950/90 backdrop-blur-md flex flex-col p-3 md:p-5 select-none">
      
      <!-- モーダル上部ヘッダー -->
      <div class="w-full max-w-5xl mx-auto flex items-center justify-between gap-2 pb-2.5 border-b border-slate-800/90 shrink-0 flex-wrap">
        <div class="flex items-center space-x-2 min-w-0">
          <span class="text-lg">📸</span>
          <div class="flex items-center space-x-2 flex-wrap gap-y-1 min-w-0">
            <h2 class="text-sm font-bold text-white">撮影プレビュー</h2>
            <span id="galleryCounterBadge" class="text-[11px] font-mono px-2 py-0.5 rounded-full bg-indigo-500/20 text-indigo-300 border border-indigo-500/30">0 / 0 枚</span>
            <span id="gallerySessionLabel" class="text-[10px] font-mono text-slate-400 truncate max-w-[150px]"></span>
          </div>
        </div>

        <div class="flex items-center space-x-1.5">
          <!-- 録音中のみ表示: その場ですぐ追加撮影 -->
          <button id="galleryCaptureNowBtn" type="button" class="hidden px-2.5 py-1.5 rounded-lg bg-emerald-600 hover:bg-emerald-500 text-white text-xs font-semibold transition flex items-center space-x-1 shadow-sm">
            <span>📸</span>
            <span>今すぐ追加</span>
          </button>
          <button id="galleryZoomToggleBtn" type="button" title="原寸拡大 / 全体表示を切替" class="px-2.5 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-medium transition border border-slate-700">
            🔍 拡大
          </button>
          <button id="galleryRefreshBtn" type="button" title="最新の一覧を再読込" class="px-2.5 py-1.5 rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 text-xs transition border border-slate-700">
            🔄
          </button>
          <button id="closeGalleryBtn" type="button" title="閉じる (Esc)" class="px-2.5 py-1.5 rounded-lg bg-slate-800 hover:bg-rose-900/60 text-slate-300 hover:text-white text-xs font-bold transition border border-slate-700">
            ✕
          </button>
        </div>
      </div>

      <!-- 新規撮影ライブ通知バー (録音中に新しい画像が増えたら表示) -->
      <div id="galleryLiveNotice" class="hidden w-full max-w-5xl mx-auto mt-2 px-3 py-1.5 rounded-lg bg-emerald-950/70 border border-emerald-500/40 text-emerald-300 text-xs flex items-center justify-between shrink-0">
        <span id="galleryLiveNoticeText">✨ 新しいスクリーンショットが撮影されました！</span>
        <button id="galleryJumpLatestBtn" type="button" class="px-2 py-0.5 rounded bg-emerald-600 hover:bg-emerald-500 text-white text-[11px] font-semibold transition">
          最新へ移動 ↘
        </button>
      </div>

      <!-- メイン画像ステージ -->
      <div class="relative flex-1 w-full max-w-5xl mx-auto my-2 min-h-0 flex items-center justify-center">
        <!-- 前へボタン -->
        <button id="galleryPrevBtn" type="button" title="前の画像 (←)" class="absolute left-2 z-10 w-9 h-9 md:w-11 md:h-11 rounded-full bg-slate-900/80 hover:bg-indigo-600 text-white border border-slate-700/80 shadow-lg flex items-center justify-center transition disabled:opacity-25 disabled:cursor-not-allowed">
          <span class="text-sm md:text-base">◀</span>
        </button>

        <!-- 画像コンテナ (全体表示 ↔ 原寸スクロール拡大対応) -->
        <div id="galleryImageViewport" class="w-full h-full flex items-center justify-center overflow-hidden rounded-xl bg-slate-900/60 border border-slate-800/90 p-2">
          <img id="galleryMainImage" src="" alt="スクリーンショットプレビュー" class="max-w-full max-h-full object-contain rounded shadow-2xl cursor-zoom-in transition-transform duration-150" />
          <div id="galleryEmptyState" class="hidden text-center text-slate-400 text-xs space-y-2 py-10">
            <div class="text-3xl">🖼️</div>
            <div>まだスクリーンショットがありません</div>
          </div>
        </div>

        <!-- 次へボタン -->
        <button id="galleryNextBtn" type="button" title="次の画像 (→)" class="absolute right-2 z-10 w-9 h-9 md:w-11 md:h-11 rounded-full bg-slate-900/80 hover:bg-indigo-600 text-white border border-slate-700/80 shadow-lg flex items-center justify-center transition disabled:opacity-25 disabled:cursor-not-allowed">
          <span class="text-sm md:text-base">▶</span>
        </button>
      </div>

      <!-- 選択中画像のメタデータバー -->
      <div class="w-full max-w-5xl mx-auto flex items-center justify-between text-[11px] text-slate-300 px-1 pb-2 gap-2 flex-wrap shrink-0">
        <div class="flex items-center space-x-2 flex-wrap gap-y-1">
          <span id="galleryMetaElapsed" class="px-2 py-0.5 rounded bg-slate-800 border border-slate-700 font-mono text-sky-300">⏱️ 00:00</span>
          <span id="galleryMetaReason" class="px-2 py-0.5 rounded bg-slate-800 border border-slate-700 text-slate-200">スライド変化</span>
          <span id="galleryMetaTime" class="text-slate-400 font-mono"></span>
        </div>
        <div class="flex items-center space-x-2 text-slate-500 font-mono text-[10px]">
          <span id="galleryMetaFileName"></span>
          <span class="hidden sm:inline">• ←/→で切替 • クリックで拡大 • Escで閉じる</span>
        </div>
      </div>

      <!-- 下部 フィルムストリップ (サムネイル一覧) -->
      <div id="galleryThumbStrip" class="w-full max-w-5xl mx-auto flex items-center space-x-2 overflow-x-auto py-1.5 px-1 border-t border-slate-800/80 shrink-0">
        <!-- JSで動的生成 -->
      </div>

    </div>

  </div>

  <script>
    // 主要要素
    const statusBadge = document.getElementById('statusBadge');
    const shutdownBtn = document.getElementById('shutdownBtn');
    const playbackSelect = document.getElementById('playbackSelect');
    const captureSelect = document.getElementById('captureSelect');
    const screenSelect = document.getElementById('screenSelect');
    const recordBtn = document.getElementById('recordBtn');
    const recordBtnIcon = document.getElementById('recordBtnIcon');
    const recordBtnText = document.getElementById('recordBtnText');
    const screenshotBtn = document.getElementById('screenshotBtn');
    const timerText = document.getElementById('timerText');
    const shotPreviewBtn = document.getElementById('shotPreviewBtn');
    const shotThumbWrapper = document.getElementById('shotThumbWrapper');
    const shotLatestThumb = document.getElementById('shotLatestThumb');
    const shotCountIcon = document.getElementById('shotCountIcon');
    const shotCountText = document.getElementById('shotCountText');
    const shotPreviewHint = document.getElementById('shotPreviewHint');
    const meetingMemoInput = document.getElementById('meetingMemoInput');
    const memoSaveStatus = document.getElementById('memoSaveStatus');
    const sessionAutoUploadBtn = document.getElementById('sessionAutoUploadBtn');
    const sessionAutoUploadIcon = document.getElementById('sessionAutoUploadIcon');
    const sessionAutoUploadText = document.getElementById('sessionAutoUploadText');
    const sessionAutoUploadTrack = document.getElementById('sessionAutoUploadTrack');
    const sessionAutoUploadThumb = document.getElementById('sessionAutoUploadThumb');

    // スクショギャラリーモーダル要素
    const imageGalleryModal = document.getElementById('imageGalleryModal');
    const galleryCounterBadge = document.getElementById('galleryCounterBadge');
    const gallerySessionLabel = document.getElementById('gallerySessionLabel');
    const galleryCaptureNowBtn = document.getElementById('galleryCaptureNowBtn');
    const galleryZoomToggleBtn = document.getElementById('galleryZoomToggleBtn');
    const galleryRefreshBtn = document.getElementById('galleryRefreshBtn');
    const closeGalleryBtn = document.getElementById('closeGalleryBtn');
    const galleryLiveNotice = document.getElementById('galleryLiveNotice');
    const galleryLiveNoticeText = document.getElementById('galleryLiveNoticeText');
    const galleryJumpLatestBtn = document.getElementById('galleryJumpLatestBtn');
    const galleryPrevBtn = document.getElementById('galleryPrevBtn');
    const galleryNextBtn = document.getElementById('galleryNextBtn');
    const galleryImageViewport = document.getElementById('galleryImageViewport');
    const galleryMainImage = document.getElementById('galleryMainImage');
    const galleryEmptyState = document.getElementById('galleryEmptyState');
    const galleryMetaElapsed = document.getElementById('galleryMetaElapsed');
    const galleryMetaReason = document.getElementById('galleryMetaReason');
    const galleryMetaTime = document.getElementById('galleryMetaTime');
    const galleryMetaFileName = document.getElementById('galleryMetaFileName');
    const galleryThumbStrip = document.getElementById('galleryThumbStrip');

    // Zoom風 音量インジケーター (4本バー: マイク & スピーカー)
    const micPill = document.getElementById('micPill');
    const speakerPill = document.getElementById('speakerPill');
    const vBar1 = document.getElementById('vBar1');
    const vBar2 = document.getElementById('vBar2');
    const vBar3 = document.getElementById('vBar3');
    const vBar4 = document.getElementById('vBar4');
    const sBar1 = document.getElementById('sBar1');
    const sBar2 = document.getElementById('sBar2');
    const sBar3 = document.getElementById('sBar3');
    const sBar4 = document.getElementById('sBar4');
    const healthWarningBanner = document.getElementById('healthWarningBanner');
    const healthWarningText = document.getElementById('healthWarningText');

    // Box UI & テーマ
    const boxAuthBadge = document.getElementById('boxAuthBadge');
    const boxLoginQuickBtn = document.getElementById('boxLoginQuickBtn');
    const themeSelect = document.getElementById('themeSelect');
    const themeSegmentContainer = document.getElementById('themeSegmentContainer');
    let cachedThemes = [];
    let currentSelectedThemeId = null;

    // 設定モーダル
    const openSettingsBtn = document.getElementById('openSettingsBtn');
    const closeSettingsBtn = document.getElementById('closeSettingsBtn');
    const settingsModal = document.getElementById('settingsModal');
    const boxClientId = document.getElementById('boxClientId');
    const boxClientSecret = document.getElementById('boxClientSecret');
    const boxSharedFolderId = document.getElementById('boxSharedFolderId');
    const boxPersonalFolderName = document.getElementById('boxPersonalFolderName');
    const boxDomain = document.getElementById('boxDomain');
    const boxDevToken = document.getElementById('boxDevToken');
    const boxAutoUpload = document.getElementById('boxAutoUpload');
    const boxBypassProxy = document.getElementById('boxBypassProxy');
    const startBoxLoginBtn = document.getElementById('startBoxLoginBtn');
    const saveBoxConfigBtn = document.getElementById('saveBoxConfigBtn');
    const boxStatusResult = document.getElementById('boxStatusResult');
    const toggleSecretVisibility = document.getElementById('toggleSecretVisibility');
    const toggleDevTokenVisibility = document.getElementById('toggleDevTokenVisibility');

    // 後段社内サーバ連携 UI
    const backendPushUrl = document.getElementById('backendPushUrl');
    const backendAuthHeaderName = document.getElementById('backendAuthHeaderName');
    const backendAuthToken = document.getElementById('backendAuthToken');
    const toggleBackendTokenVisibility = document.getElementById('toggleBackendTokenVisibility');
    const backendBypassProxy = document.getElementById('backendBypassProxy');
    const backendIgnoreSsl = document.getElementById('backendIgnoreSsl');
    const backendUseDownscope = document.getElementById('backendUseDownscope');
    const backendEnableAutoRekick = document.getElementById('backendEnableAutoRekick');
    const backendRekickOwnOnly = document.getElementById('backendRekickOwnOnly');
    const backendRekickStaleMin = document.getElementById('backendRekickStaleMin');
    const backendRekickIntervalMin = document.getElementById('backendRekickIntervalMin');
    const backendDownscopeScopes = document.getElementById('backendDownscopeScopes');
    const testBackendBtn = document.getElementById('testBackendBtn');
    const manualRekickBtn = document.getElementById('manualRekickBtn');
    const saveBackendConfigBtn = document.getElementById('saveBackendConfigBtn');
    const backendStatusResult = document.getElementById('backendStatusResult');

    // 画面キャプチャ設定 UI
    const screenCheckIntervalSec = document.getElementById('screenCheckIntervalSec');
    const screenMaxIntervalSec = document.getElementById('screenMaxIntervalSec');
    const screenDiffAlgorithm = document.getElementById('screenDiffAlgorithm');
    const screenPhashThreshold = document.getElementById('screenPhashThreshold');
    const screenMinIntervalSec = document.getElementById('screenMinIntervalSec');
    const screenJpegQuality = document.getElementById('screenJpegQuality');
    const screenDebounceMs = document.getElementById('screenDebounceMs');
    const saveScreenConfigBtn = document.getElementById('saveScreenConfigBtn');
    const screenStatusResult = document.getElementById('screenStatusResult');

    // アップロード進捗 UI
    const uploadProgressContainer = document.getElementById('uploadProgressContainer');
    const uploadStatusText = document.getElementById('uploadStatusText');
    const uploadCountBadge = document.getElementById('uploadCountBadge');
    const uploadProgressBar = document.getElementById('uploadProgressBar');
    const uploadSuccessMessage = document.getElementById('uploadSuccessMessage');
    const boxFolderLink = document.getElementById('boxFolderLink');

    // 未送信スプール UI
    const pendingSpoolArea = document.getElementById('pendingSpoolArea');
    const pendingTitle = document.getElementById('pendingTitle');
    const pendingList = document.getElementById('pendingList');
    const refreshPendingBtn = document.getElementById('refreshPendingBtn');

    // ログ UI (案1: 1行バー ＆ 展開)
    const logStatusBar = document.getElementById('logStatusBar');
    const latestLogSummary = document.getElementById('latestLogSummary');
    const toggleLogBtn = document.getElementById('toggleLogBtn');
    const toggleLogText = document.getElementById('toggleLogText');
    const toggleLogArrow = document.getElementById('toggleLogArrow');
    const logExpandedArea = document.getElementById('logExpandedArea');
    const logConsole = document.getElementById('logConsole');
    const autoScrollLogs = document.getElementById('autoScrollLogs');
    const refreshLogsBtn = document.getElementById('refreshLogsBtn');
    const clearLogsBtn = document.getElementById('clearLogsBtn');
    let lastLogJson = '';

    let isRecording = false;
    let timerInterval = null;
    let startTime = null;
    let sessionAutoUpload = true;
    let isUpdatingAutoUpload = false;

    function updateSessionAutoUploadUI(enabled) {
      sessionAutoUpload = !!enabled;
      if (!sessionAutoUploadBtn) return;

      sessionAutoUploadBtn.setAttribute('aria-checked', String(sessionAutoUpload));
      if (sessionAutoUpload) {
        sessionAutoUploadBtn.className = 'shrink-0 inline-flex items-center space-x-2 px-2.5 py-1.5 rounded-lg border text-xs font-semibold transition cursor-pointer bg-slate-950/90 border-emerald-500/40 text-emerald-300 hover:bg-slate-900';
        sessionAutoUploadIcon.textContent = '📤';
        sessionAutoUploadText.textContent = 'Box自動UP';
        sessionAutoUploadTrack.className = 'relative inline-flex h-4 w-7 items-center rounded-full bg-emerald-600 transition-colors';
        sessionAutoUploadThumb.className = 'inline-block h-3 w-3 transform rounded-full bg-white shadow transition-transform translate-x-3.5';
        themeSegmentContainer.classList.remove('opacity-50');
      } else {
        sessionAutoUploadBtn.className = 'shrink-0 inline-flex items-center space-x-2 px-2.5 py-1.5 rounded-lg border text-xs font-semibold transition cursor-pointer bg-amber-950/50 border-amber-500/60 text-amber-300 hover:bg-amber-950/70';
        sessionAutoUploadIcon.textContent = '⏸️';
        sessionAutoUploadText.textContent = 'Box自動UP (保留)';
        sessionAutoUploadTrack.className = 'relative inline-flex h-4 w-7 items-center rounded-full bg-slate-700 transition-colors';
        sessionAutoUploadThumb.className = 'inline-block h-3 w-3 transform rounded-full bg-amber-200 shadow transition-transform translate-x-0.5';
        themeSegmentContainer.classList.add('opacity-50');
      }
    }

    sessionAutoUploadBtn.addEventListener('click', async () => {
      if (isUpdatingAutoUpload) return;
      const nextVal = !sessionAutoUpload;
      const prevVal = sessionAutoUpload;
      isUpdatingAutoUpload = true;
      updateSessionAutoUploadUI(nextVal);

      try {
        const res = await fetch('/api/record/auto-upload', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ autoUpload: nextVal })
        });
        if (!res.ok) {
          throw new Error(`HTTP ${res.status}`);
        }
        const data = await res.json();
        updateSessionAutoUploadUI(data.autoUploadOnStop ?? nextVal);
        setTimeout(loadLogs, 150);
      } catch (err) {
        console.error('自動アップロード切替エラー:', err);
        updateSessionAutoUploadUI(prevVal);
      } finally {
        isUpdatingAutoUpload = false;
      }
    });

    // 設定モーダルの開閉
    openSettingsBtn.addEventListener('click', () => {
      settingsModal.classList.remove('hidden');
    });
    closeSettingsBtn.addEventListener('click', () => {
      settingsModal.classList.add('hidden');
    });
    settingsModal.addEventListener('click', (e) => {
      if (e.target === settingsModal) {
        settingsModal.classList.add('hidden');
      }
    });

    // ログ開閉トグル (案1)
    function toggleLogView() {
      const isHidden = logExpandedArea.classList.contains('hidden');
      if (isHidden) {
        logExpandedArea.classList.remove('hidden');
        toggleLogText.textContent = '閉じる';
        toggleLogArrow.textContent = '▲';
        if (autoScrollLogs.checked) {
          logConsole.scrollTop = logConsole.scrollHeight;
        }
      } else {
        logExpandedArea.classList.add('hidden');
        toggleLogText.textContent = '展開';
        toggleLogArrow.textContent = '▼';
      }
    }
    logStatusBar.addEventListener('click', (e) => {
      // リンククリック時はトグルしない
      if (e.target.tagName === 'A') return;
      toggleLogView();
    });
    toggleLogBtn.addEventListener('click', (e) => {
      e.stopPropagation();
      toggleLogView();
    });

    toggleSecretVisibility.addEventListener('click', () => {
      boxClientSecret.type = boxClientSecret.type === 'password' ? 'text' : 'password';
      toggleSecretVisibility.textContent = boxClientSecret.type === 'password' ? '表示' : '伏せる';
    });

    toggleDevTokenVisibility.addEventListener('click', () => {
      boxDevToken.type = boxDevToken.type === 'password' ? 'text' : 'password';
      toggleDevTokenVisibility.textContent = boxDevToken.type === 'password' ? '表示' : '伏せる';
    });

    toggleBackendTokenVisibility.addEventListener('click', () => {
      backendAuthToken.type = backendAuthToken.type === 'password' ? 'text' : 'password';
      toggleBackendTokenVisibility.textContent = backendAuthToken.type === 'password' ? '表示' : '伏せる';
    });

    // 初期化ロード
    async function init() {
      await loadDevices();
      await loadScreens();
      await loadConfig();
      await loadThemes();
      await loadBoxStatus();
      await loadPendingSessions();
      await loadLogs();
      startPollingStatus();
    }

    async function loadDevices() {
      try {
        const res = await fetch('/api/devices');
        const data = await res.json();
        
        playbackSelect.innerHTML = '<option value="">既定の再生デバイス</option>';
        data.playback.forEach(d => {
          const opt = document.createElement('option');
          opt.value = d.id;
          opt.textContent = d.name;
          playbackSelect.appendChild(opt);
        });

        captureSelect.innerHTML = '<option value="">既定のマイクデバイス</option>';
        data.capture.forEach(d => {
          const opt = document.createElement('option');
          opt.value = d.id;
          opt.textContent = d.name;
          captureSelect.appendChild(opt);
        });
      } catch (err) {
        console.error('デバイス取得エラー:', err);
      }
    }

    async function loadScreens() {
      try {
        const res = await fetch('/api/screens');
        const data = await res.json();
        screenSelect.innerHTML = '';
        data.screens.forEach(s => {
          const opt = document.createElement('option');
          opt.value = s.index;
          const w = (s.bounds && s.bounds.width) || s.width || 0;
          const h = (s.bounds && s.bounds.height) || s.height || 0;
          opt.textContent = s.isPrimary ? `画面${s.index + 1} (${w}x${h}) ★主` : `画面${s.index + 1} (${w}x${h})`;
          screenSelect.appendChild(opt);
        });
        if (data.virtualDesktop) {
          const vOpt = document.createElement('option');
          vOpt.value = "-1";
          const vw = (data.virtualDesktop.bounds && data.virtualDesktop.bounds.width) || 0;
          const vh = (data.virtualDesktop.bounds && data.virtualDesktop.bounds.height) || 0;
          vOpt.textContent = `全画面結合 (${vw}x${vh})`;
          screenSelect.appendChild(vOpt);
        }
      } catch (err) {
        console.error('画面一覧取得エラー:', err);
      }
    }

    // Box 認証ステータス
    async function loadBoxStatus() {
      try {
        const res = await fetch('/api/box/status');
        const data = await res.json();
        if (data.isAuthenticated) {
          boxAuthBadge.className = 'text-[10px] font-semibold px-2 py-0.5 rounded bg-emerald-500/20 text-emerald-400 border border-emerald-500/30';
          boxAuthBadge.textContent = 'Box認証済 ✓';
          boxLoginQuickBtn.classList.add('hidden');
        } else {
          boxAuthBadge.className = 'text-[10px] font-semibold px-2 py-0.5 rounded bg-amber-500/20 text-amber-300 border border-amber-500/30';
          boxAuthBadge.textContent = 'Box未認証';
          boxLoginQuickBtn.classList.remove('hidden');
        }
      } catch (err) {
        boxAuthBadge.className = 'text-[10px] font-semibold px-2 py-0.5 rounded bg-rose-500/20 text-rose-400 border border-rose-500/30';
        boxAuthBadge.textContent = 'Box確認失敗';
      }
    }

    function isPersonalThemeObj(t) {
      if (!t) return false;
      const boxId = (t.box_folder_id || t.box_id || t.boxFolderId || '').toLowerCase();
      return t.is_personal === true ||
        (t.id && t.id.toLowerCase() === 'personal') ||
        boxId === 'personal' ||
        boxId === 'auto_personal' ||
        !!(t.name && t.name.includes('個人'));
    }

    function getThemeIcon(t) {
      if (isPersonalThemeObj(t)) return '🔒';
      if (t && t.name && t.name.includes('社員')) return '👥';
      if (t && t.name && t.name.includes('全体')) return '🌐';
      return '📁';
    }

    // テーマ一覧読み込み ＆ インラインスイッチ描画
    async function loadThemes(forceRefresh = false) {
      try {
        const url = forceRefresh ? '/api/box/themes/refresh' : '/api/box/themes';
        const res = await (forceRefresh ? fetch(url, { method: 'POST' }) : fetch(url));
        const themes = await res.json();
        cachedThemes = themes || [];

        const statusRes = await fetch('/api/box/status');
        const status = await statusRes.json();
        currentSelectedThemeId = status.activeThemeId || status.selectedThemeId || (cachedThemes[0] ? cachedThemes[0].id : null);

        renderThemeSegment();
      } catch (err) {
        console.error('テーマ一覧取得エラー:', err);
      }
    }

    // テーマ選択セグメントスイッチの描画
    function renderThemeSegment() {
      themeSegmentContainer.innerHTML = '';
      if (!cachedThemes || cachedThemes.length === 0) {
        themeSegmentContainer.innerHTML = '<span class="text-[11px] text-slate-500 px-2 py-1">テーマなし</span>';
        return;
      }

      cachedThemes.forEach(t => {
        const btn = document.createElement('button');
        const isSelected = t.id === currentSelectedThemeId;
        const personal = isPersonalThemeObj(t);
        const icon = getThemeIcon(t) + ' ';
        btn.innerHTML = `<span>${icon}</span><span>${escapeHtml(t.name)}</span>`;
        if (personal) {
          btn.title = '自分のBox個人領域に専用フォルダを自動作成して保存します（他人は閲覧不可）';
        }
        const activeColorCls = personal ? 'bg-teal-600 text-white' : 'bg-indigo-600 text-white';
        btn.className = isSelected 
          ? `px-2.5 py-1 rounded-md text-xs font-bold ${activeColorCls} shadow-sm transition` 
          : 'px-2.5 py-1 rounded-md text-xs font-medium text-slate-400 hover:text-slate-200 hover:bg-slate-900 transition';
        
        btn.addEventListener('click', async () => {
          if (currentSelectedThemeId === t.id) return;
          currentSelectedThemeId = t.id;
          renderThemeSegment();
          try {
            await fetch('/api/box/theme/select', {
              method: 'POST',
              headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify({ themeId: t.id })
            });
            setTimeout(loadLogs, 300);
          } catch (err) {
            console.error('テーマ切替エラー:', err);
          }
        });

        themeSegmentContainer.appendChild(btn);
      });
    }

    boxLoginQuickBtn.addEventListener('click', async () => {
      try {
        boxLoginQuickBtn.disabled = true;
        boxLoginQuickBtn.innerHTML = '<span>⏳</span><span>認可画面へ...</span>';
        const res = await fetch('/api/box/login', { method: 'POST' });
        const data = await res.json();
        if (data.authUrl) {
          window.open(data.authUrl, '_blank');
        }
      } catch (err) {
        alert('ログイン開始エラー: ' + err.message);
      } finally {
        boxLoginQuickBtn.disabled = false;
        boxLoginQuickBtn.innerHTML = '<span>🌐</span><span>Boxログイン</span>';
      }
    });

    startBoxLoginBtn.addEventListener('click', async () => {
      try {
        startBoxLoginBtn.disabled = true;
        startBoxLoginBtn.textContent = '認可画面を開いています...';
        const res = await fetch('/api/box/login', { method: 'POST' });
        const data = await res.json();
        if (data.authUrl) {
          window.open(data.authUrl, '_blank');
        }
      } catch (err) {
        alert('ログイン開始エラー: ' + err.message);
      } finally {
        startBoxLoginBtn.disabled = false;
        startBoxLoginBtn.textContent = '🌐 ブラウザでBoxログイン';
      }
    });

    saveBoxConfigBtn.addEventListener('click', async () => {
      try {
        saveBoxConfigBtn.disabled = true;
        saveBoxConfigBtn.textContent = '保存中...';
        const req = {
          clientId: boxClientId.value.trim(),
          clientSecret: boxClientSecret.value.trim(),
          sharedFolderId: boxSharedFolderId.value.trim(),
          personalFolderName: boxPersonalFolderName.value.trim() || 'WinMeetingRecorder_個人用',
          domain: boxDomain.value.trim() || null,
          developerToken: boxDevToken.value.trim() || null,
          autoUploadOnStop: boxAutoUpload.checked,
          bypassProxy: boxBypassProxy.checked
        };
        const res = await fetch('/api/config/box', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(req)
        });
        if (!res.ok) {
          const errText = await res.text();
          throw new Error(`HTTP ${res.status}: ${errText}`);
        }
        const data = await res.json();
        boxStatusResult.textContent = '✅ 設定を保存しました。';
        boxStatusResult.className = 'text-[11px] text-emerald-400 mt-1';
        await loadConfig();
        await loadBoxStatus();
        await loadThemes();
        await pollStatusOnce();
      } catch (err) {
        boxStatusResult.textContent = '❌ 保存エラー: ' + err.message;
        boxStatusResult.className = 'text-[11px] text-rose-400 mt-1';
      } finally {
        saveBoxConfigBtn.disabled = false;
        saveBoxConfigBtn.textContent = '💾 設定保存';
      }
    });

    function collectBackendConfigPayload() {
      const staleParsed = parseInt(backendRekickStaleMin.value, 10);
      const intervalParsed = parseInt(backendRekickIntervalMin.value, 10);
      return {
        pushUrl: backendPushUrl.value.trim(),
        authHeaderName: backendAuthHeaderName.value.trim() || 'Authorization',
        authToken: backendAuthToken.value.trim(),
        bypassProxy: backendBypassProxy.checked,
        ignoreSslErrors: backendIgnoreSsl.checked,
        useDownscopedToken: backendUseDownscope.checked,
        downscopeScopes: backendDownscopeScopes.value.trim() || 'base_explorer item_download item_upload item_rename item_delete',
        enableAutoRekick: backendEnableAutoRekick.checked,
        rekickSharedOwnFilesOnly: backendRekickOwnOnly.checked,
        rekickStaleMinutes: Number.isNaN(staleParsed) ? 30 : Math.max(0, staleParsed),
        rekickCheckIntervalMinutes: Number.isNaN(intervalParsed) ? 30 : Math.max(0, intervalParsed)
      };
    }

    saveBackendConfigBtn.addEventListener('click', async () => {
      try {
        saveBackendConfigBtn.disabled = true;
        saveBackendConfigBtn.textContent = '保存中...';
        const req = collectBackendConfigPayload();
        const res = await fetch('/api/config/backend', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(req)
        });
        if (!res.ok) {
          const errText = await res.text();
          throw new Error(`HTTP ${res.status}: ${errText}`);
        }
        backendStatusResult.textContent = '✅ 後段サーバ連携設定を保存しました。';
        backendStatusResult.className = 'text-[11px] text-emerald-400 mt-1';
        await loadConfig();
      } catch (err) {
        backendStatusResult.textContent = '❌ 保存エラー: ' + err.message;
        backendStatusResult.className = 'text-[11px] text-rose-400 mt-1';
      } finally {
        saveBackendConfigBtn.disabled = false;
        saveBackendConfigBtn.textContent = '💾 サーバ設定保存';
      }
    });

    testBackendBtn.addEventListener('click', async () => {
      try {
        testBackendBtn.disabled = true;
        testBackendBtn.textContent = '⏳ テスト中...';
        backendStatusResult.textContent = '後段サーバへ疎通確認中...';
        backendStatusResult.className = 'text-[11px] text-slate-400 mt-1';
        const req = collectBackendConfigPayload();
        const res = await fetch('/api/backend/test', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(req)
        });
        const data = await res.json();
        if (data.success) {
          backendStatusResult.textContent = `✅ ${data.message}`;
          backendStatusResult.className = 'text-[11px] text-emerald-400 mt-1';
        } else {
          backendStatusResult.textContent = `⚠️ ${data.message || '疎通テストに失敗しました'}`;
          backendStatusResult.className = 'text-[11px] text-amber-300 mt-1';
        }
      } catch (err) {
        backendStatusResult.textContent = '❌ 通信エラー: ' + err.message;
        backendStatusResult.className = 'text-[11px] text-rose-400 mt-1';
      } finally {
        testBackendBtn.disabled = false;
        testBackendBtn.textContent = '📡 疎通テスト';
      }
    });

    manualRekickBtn.addEventListener('click', async () => {
      try {
        manualRekickBtn.disabled = true;
        manualRekickBtn.textContent = '⏳ 走査中...';
        backendStatusResult.textContent = 'Box親フォルダ直下の未処理ZIPを確認中...';
        backendStatusResult.className = 'text-[11px] text-slate-400 mt-1';
        const res = await fetch('/api/backend/rekick', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ ignoreStaleAge: false })
        });
        const data = await res.json();
        if (data.success) {
          backendStatusResult.textContent = `✅ ${data.message}`;
          backendStatusResult.className = 'text-[11px] text-emerald-400 mt-1';
        } else {
          backendStatusResult.textContent = `⚠️ ${data.message || '未処理ZIP確認中にエラーが発生しました'}`;
          backendStatusResult.className = 'text-[11px] text-amber-300 mt-1';
        }
        await loadLogs();
      } catch (err) {
        backendStatusResult.textContent = '❌ 再キック実行エラー: ' + err.message;
        backendStatusResult.className = 'text-[11px] text-rose-400 mt-1';
      } finally {
        manualRekickBtn.disabled = false;
        manualRekickBtn.textContent = '🔄 未処理ZIP確認・再キック';
      }
    });

    saveScreenConfigBtn.addEventListener('click', async () => {
      try {
        saveScreenConfigBtn.disabled = true;
        saveScreenConfigBtn.textContent = '保存中...';
        const req = {
          checkIntervalSec: parseInt(screenCheckIntervalSec.value, 10) || 5,
          maxIntervalSec: parseInt(screenMaxIntervalSec.value, 10) || 0,
          diffAlgorithm: screenDiffAlgorithm.value || 'phash',
          phashThreshold: parseInt(screenPhashThreshold.value, 10) || 5,
          minIntervalSec: parseInt(screenMinIntervalSec.value, 10) || 2,
          jpegQuality: parseInt(screenJpegQuality.value, 10) || 80,
          debounceStabilityMs: parseInt(screenDebounceMs.value, 10) || 500
        };
        const res = await fetch('/api/config/screen', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify(req)
        });
        if (!res.ok) {
          const errText = await res.text();
          throw new Error(`HTTP ${res.status}: ${errText}`);
        }
        const data = await res.json();
        screenStatusResult.textContent = '✅ 画面キャプチャ設定を保存しました。次回録音開始時から反映されます。';
        screenStatusResult.className = 'text-[11px] text-emerald-400 mt-1';
        await loadConfig();
      } catch (err) {
        screenStatusResult.textContent = '❌ 保存エラー: ' + err.message;
        screenStatusResult.className = 'text-[11px] text-rose-400 mt-1';
      } finally {
        saveScreenConfigBtn.disabled = false;
        saveScreenConfigBtn.textContent = '💾 画面設定保存';
      }
    });

    async function loadConfig() {
      try {
        const res = await fetch('/api/config');
        const cfg = await res.json();
        if (cfg.box) {
          boxClientId.value = cfg.box.clientId || '';
          boxClientSecret.value = cfg.box.clientSecret || '';
          boxSharedFolderId.value = cfg.box.sharedFolderId || '';
          boxPersonalFolderName.value = cfg.box.personalFolderName || 'WinMeetingRecorder_個人用';
          boxDomain.value = cfg.box.domain || '';
          boxDevToken.value = cfg.box.developerToken || '';
          boxAutoUpload.checked = cfg.box.autoUploadOnStop ?? true;
          boxBypassProxy.checked = cfg.box.bypassProxy ?? false;
          updateSessionAutoUploadUI(boxAutoUpload.checked);
        }
        if (cfg.backend) {
          backendPushUrl.value = cfg.backend.pushUrl || '';
          backendAuthHeaderName.value = cfg.backend.authHeaderName || 'Authorization';
          backendAuthToken.value = cfg.backend.authToken || '';
          backendBypassProxy.checked = cfg.backend.bypassProxy ?? true;
          backendIgnoreSsl.checked = cfg.backend.ignoreSslErrors ?? false;
          backendUseDownscope.checked = cfg.backend.useDownscopedToken ?? true;
          backendEnableAutoRekick.checked = cfg.backend.enableAutoRekick ?? true;
          backendRekickOwnOnly.checked = cfg.backend.rekickSharedOwnFilesOnly ?? true;
          backendRekickStaleMin.value = cfg.backend.rekickStaleMinutes ?? 30;
          backendRekickIntervalMin.value = cfg.backend.rekickCheckIntervalMinutes ?? 30;
          backendDownscopeScopes.value = cfg.backend.downscopeScopes || 'base_explorer item_download item_upload item_rename item_delete';
        }
        if (cfg.screen) {
          const sec = cfg.screen.checkIntervalSec ?? Math.round((cfg.screen.checkIntervalMs || 5000) / 1000);
          screenCheckIntervalSec.value = Math.max(1, sec);
          screenMaxIntervalSec.value = cfg.screen.maxIntervalSec ?? 0;
          screenDiffAlgorithm.value = cfg.screen.diffAlgorithm || 'phash';
          screenPhashThreshold.value = cfg.screen.phashThreshold ?? 5;
          screenMinIntervalSec.value = cfg.screen.minIntervalSec ?? 2;
          screenJpegQuality.value = cfg.screen.jpegQuality ?? 80;
          screenDebounceMs.value = cfg.screen.debounceStabilityMs ?? 500;
        }
      } catch (err) {
        console.error('設定ロードエラー:', err);
      }
    }

    // 録音開始 / 停止
    recordBtn.addEventListener('click', async () => {
      if (!isRecording) {
        await startRecording();
      } else {
        await stopRecording();
      }
    });

    let activeSessionId = null;
    let lastPolledShotCount = -1;
    let lastShownThumbUrl = '';
    let shotFlashTimer = null;
    let isStoppingLocally = false;

    function resetShotPreviewPill() {
      lastPolledShotCount = 0;
      lastShownThumbUrl = '';
      shotCountText.textContent = '撮影: 0 枚';
      shotThumbWrapper.classList.add('hidden');
      shotLatestThumb.removeAttribute('src');
      shotCountIcon.classList.remove('hidden');
      shotPreviewHint.classList.add('hidden');
      shotPreviewBtn.disabled = true;
      shotPreviewBtn.className = 'group flex items-center space-x-2 px-2.5 py-1 rounded-lg bg-slate-950/70 border border-slate-800 text-[11px] text-slate-500 transition cursor-default';
    }

    function updateShotPreviewPill(count, latestImage, flashOnIncrease = false) {
      const safeCount = Math.max(0, count || 0);
      const prevCount = lastPolledShotCount;
      shotCountText.textContent = `撮影: ${safeCount} 枚`;

      if (safeCount > 0) {
        shotPreviewBtn.disabled = false;
        const baseCls = 'group flex items-center space-x-2 px-2.5 py-1 rounded-lg bg-slate-950/90 hover:bg-slate-800 border border-slate-700 hover:border-indigo-500/70 text-[11px] text-slate-200 transition cursor-pointer shadow-sm';
        
        if (flashOnIncrease && prevCount >= 0 && safeCount > prevCount) {
          shotPreviewBtn.className = `${baseCls} ring-2 ring-emerald-400/80 border-emerald-400/80`;
          clearTimeout(shotFlashTimer);
          shotFlashTimer = setTimeout(() => {
            if (!shotPreviewBtn.disabled) {
              shotPreviewBtn.className = baseCls;
            }
          }, 1500);
        } else if (!shotPreviewBtn.className.includes('ring-emerald-400')) {
          shotPreviewBtn.className = baseCls;
        }

        shotPreviewHint.classList.remove('hidden');

        if (latestImage && latestImage.url) {
          if (lastShownThumbUrl !== latestImage.url) {
            lastShownThumbUrl = latestImage.url;
            shotLatestThumb.src = latestImage.url;
          }
          shotThumbWrapper.classList.remove('hidden');
          shotCountIcon.classList.add('hidden');
        }
      } else {
        resetShotPreviewPill();
      }

      lastPolledShotCount = safeCount;
    }

    shotPreviewBtn.addEventListener('click', () => {
      if (shotPreviewBtn.disabled) return;
      openActiveSessionGallery();
    });

    async function startRecording() {
      const playbackId = playbackSelect.value || null;
      const captureId = captureSelect.value || null;
      const monitorIndex = parseInt(screenSelect.value, 10) || 0;
      const memo = meetingMemoInput.value.trim() || null;

      recordBtn.disabled = true;
      recordBtnText.textContent = '準備中...';

      try {
        const res = await fetch('/api/record/start', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            playbackDeviceId: playbackId,
            captureDeviceId: captureId,
            monitorIndex: monitorIndex,
            enableScreenCapture: true,
            themeId: currentSelectedThemeId,
            memo: memo,
            autoUploadOnStop: sessionAutoUpload
          })
        });
        const data = await res.json();
        if (res.ok) {
          isRecording = true;
          activeSessionId = data.sessionId || null;
          resetShotPreviewPill();

          recordBtn.className = 'px-4 py-1.5 rounded-lg font-bold text-xs bg-slate-700 hover:bg-slate-600 text-white shadow-md transition flex items-center space-x-1.5';
          recordBtnIcon.className = 'w-2 h-2 rounded-sm bg-rose-400';
          recordBtnText.textContent = '記録停止';
          screenshotBtn.disabled = false;
          screenshotBtn.classList.remove('hidden');
          screenshotBtn.classList.remove('cursor-not-allowed', 'text-slate-500');
          screenshotBtn.classList.add('bg-slate-700', 'text-slate-200', 'hover:bg-slate-600');

          statusBadge.className = 'px-2.5 py-1 rounded-full text-xs font-bold bg-rose-500/20 text-rose-400 border border-rose-500/30 flex items-center space-x-1.5 animate-pulse';

          startTime = Date.now();
          startTimer();
          uploadProgressContainer.classList.add('hidden');
          setTimeout(pollStatusOnce, 250);
        } else {
          alert('開始エラー: ' + (data.error || '記録開始に失敗しました'));
        }
      } catch (err) {
        alert('通信エラー: ' + err.message);
      } finally {
        recordBtn.disabled = false;
        await loadLogs();
      }
    }

    async function stopRecording() {
      recordBtn.disabled = true;
      recordBtnText.textContent = '停止中...';
      isStoppingLocally = true;

      const targetAutoUpload = sessionAutoUpload;

      uploadProgressContainer.classList.remove('hidden');
      uploadSuccessMessage.classList.add('hidden');
      if (targetAutoUpload) {
        uploadStatusText.textContent = 'BoxへZIP圧縮・アップロード準備中...';
        uploadCountBadge.textContent = '処理中';
        uploadProgressBar.style.width = '20%';
        uploadProgressBar.className = 'bg-blue-600 h-2 rounded-full transition-all duration-300';
      } else {
        uploadStatusText.textContent = '💾 音声をMP3圧縮し、ローカルスプールへ一時保存中...';
        uploadCountBadge.textContent = 'ローカル保存中';
        uploadProgressBar.style.width = '40%';
        uploadProgressBar.className = 'bg-amber-500 h-2 rounded-full transition-all duration-300';
      }

      const memo = meetingMemoInput.value.trim() || null;

      try {
        const res = await fetch('/api/record/stop', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            autoUpload: targetAutoUpload,
            themeId: currentSelectedThemeId,
            memo: memo
          })
        });
        const data = await res.json();

        isRecording = false;
        activeSessionId = null;
        stopTimer();
        timerText.textContent = '待機中';
        statusBadge.className = 'px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-500/20 text-emerald-400 border border-emerald-500/30 flex items-center space-x-1.5';
        statusBadge.classList.remove('animate-pulse');

        recordBtn.className = 'px-4 py-1.5 rounded-lg font-bold text-xs bg-rose-600 hover:bg-rose-500 text-white shadow-md shadow-rose-600/30 transition flex items-center space-x-1.5';
        recordBtnIcon.className = 'w-2 h-2 rounded-full bg-emerald-400';
        recordBtnText.textContent = '記録開始';
        screenshotBtn.disabled = true;
        screenshotBtn.classList.add('hidden');
        resetShotPreviewPill();
        updateVolumeBars(0, 0);
        updateHealthWarningUI(false, null);
        if (isGalleryOpen) {
          galleryCaptureNowBtn.classList.add('hidden');
        }

        if (res.ok) {
          if (data.boxUpload && data.boxUpload.success) {
            uploadProgressBar.style.width = '100%';
            uploadStatusText.textContent = data.boxUpload.pushSent === false
              ? '✅ BoxへのZIP格納完了（⚠️ 後段サーバ通知は後で自動再キックされます）'
              : (data.boxUpload.pushSent === true
                ? '✅ BoxへのZIP格納 ＆ 後段サーバへの処理キックが完了しました！'
                : '✅ BoxへのZIPアップロードが完了しました！');
            uploadCountBadge.textContent = '完了';
            uploadSuccessMessage.classList.remove('hidden');
            if (data.boxUpload.folderUrl) {
              boxFolderLink.href = data.boxUpload.folderUrl;
            }
          } else if (data.boxUpload && !data.boxUpload.success) {
            uploadStatusText.textContent = `⚠️ Boxアップロードエラー: ${data.boxUpload.message}`;
            uploadProgressBar.className = 'bg-rose-500 h-2 rounded-full';
          } else {
            uploadProgressBar.style.width = '100%';
            uploadProgressBar.className = 'bg-amber-500 h-2 rounded-full transition-all duration-300';
            uploadStatusText.textContent = targetAutoUpload
              ? '⏸️ Box未認証のため、ローカル（未送信スプール）に保存しました。'
              : '⏸️ Box自動送信をスキップし、ローカル（未送信スプール）に保留しました。';
            uploadCountBadge.textContent = '保留済';
          }
        } else {
          uploadStatusText.textContent = `❌ 停止処理エラー: ${data.error || '停止処理に失敗しました'}`;
          uploadProgressBar.className = 'bg-rose-500 h-2 rounded-full';
        }
      } catch (err) {
        uploadStatusText.textContent = `❌ 通信エラー: ${err.message}`;
        uploadProgressBar.className = 'bg-rose-500 h-2 rounded-full';
      } finally {
        isStoppingLocally = false;
        recordBtn.disabled = false;
        await pollStatusOnce();
        await loadPendingSessions();
        await loadLogs();
      }
    }

    screenshotBtn.addEventListener('click', async () => {
      try {
        const res = await fetch('/api/record/screenshot', { method: 'POST' });
        if (res.ok) {
          const data = await res.json();
          const current = parseInt(shotCountText.textContent.replace(/[^0-9]/g, '') || '0', 10);
          updateShotPreviewPill(current + 1, data.url ? { url: data.url, fileName: data.capture?.fileName } : null, true);
          setTimeout(pollStatusOnce, 150);
          setTimeout(loadLogs, 300);
        }
      } catch (err) {
        console.error('スクショ撮影エラー:', err);
      }
    });

    // 会議メモのリアルタイム同期 (入力デバウンス ＆ フォーカスアウト時)
    let memoDebounceTimer = null;
    meetingMemoInput.addEventListener('input', () => {
      clearTimeout(memoDebounceTimer);
      memoDebounceTimer = setTimeout(syncMeetingMemo, 500);
    });
    meetingMemoInput.addEventListener('blur', syncMeetingMemo);

    async function syncMeetingMemo() {
      const memo = meetingMemoInput.value;
      try {
        const res = await fetch('/api/record/memo', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ memo: memo ? memo.trim() : null })
        });
        if (res.ok) {
          memoSaveStatus.style.opacity = '1';
          setTimeout(() => { memoSaveStatus.style.opacity = '0'; }, 1500);
        }
      } catch { /* ignore */ }
    }

    function startTimer() {
      stopTimer();
      timerInterval = setInterval(() => {
        if (!startTime) return;
        const diff = Math.floor((Date.now() - startTime) / 1000);
        const h = String(Math.floor(diff / 3600)).padStart(2, '0');
        const m = String(Math.floor((diff % 3600) / 60)).padStart(2, '0');
        const s = String(diff % 60).padStart(2, '0');
        timerText.textContent = `${h}:${m}:${s}`;
      }, 500);
    }

    function stopTimer() {
      if (timerInterval) {
        clearInterval(timerInterval);
        timerInterval = null;
      }
    }

    // 録音中のスピーカー・マイク無停止ホットスワップ切替
    playbackSelect.addEventListener('change', async () => {
      if (!isRecording) return;
      try {
        await fetch('/api/record/devices', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            playbackDeviceId: playbackSelect.value || null,
            switchPlayback: true,
            switchCapture: false
          })
        });
        setTimeout(pollStatusOnce, 150);
        setTimeout(loadLogs, 300);
      } catch (err) {
        console.error('スピーカー切替エラー:', err);
      }
    });

    captureSelect.addEventListener('change', async () => {
      if (!isRecording) return;
      try {
        await fetch('/api/record/devices', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            captureDeviceId: captureSelect.value || null,
            switchPlayback: false,
            switchCapture: true
          })
        });
        setTimeout(pollStatusOnce, 150);
        setTimeout(loadLogs, 300);
      } catch (err) {
        console.error('マイク切替エラー:', err);
      }
    });

    // Zoom風 音量インジケーター更新 (4本バー: マイク & スピーカー独立)
    function updateSingleBarSet(b1, b2, b3, b4, levelPct) {
      if (!b1 || !b2 || !b3 || !b4) return;
      b1.className = levelPct > 4 
        ? 'w-0.5 h-1 bg-emerald-400 rounded-full transition-all duration-75' 
        : 'w-0.5 h-1 bg-slate-700 rounded-full transition-all duration-75';
      b2.className = levelPct > 20 
        ? 'w-0.5 h-2 bg-emerald-400 rounded-full transition-all duration-75' 
        : 'w-0.5 h-2 bg-slate-700 rounded-full transition-all duration-75';
      b3.className = levelPct > 45 
        ? 'w-0.5 h-2.5 bg-emerald-400 rounded-full transition-all duration-75' 
        : 'w-0.5 h-2.5 bg-slate-700 rounded-full transition-all duration-75';
      b4.className = levelPct > 70 
        ? 'w-0.5 h-3 bg-amber-400 rounded-full transition-all duration-75' 
        : 'w-0.5 h-3 bg-slate-700 rounded-full transition-all duration-75';
    }

    function updateVolumeBars(micPct, speakerPct = 0) {
      updateSingleBarSet(vBar1, vBar2, vBar3, vBar4, micPct);
      updateSingleBarSet(sBar1, sBar2, sBar3, sBar4, speakerPct);
    }

    // 無音検知・システム警告バナーおよびピル枠線の更新
    function updateHealthWarningUI(isRec, health) {
      const normalPillCls = 'relative inline-flex items-center bg-slate-950/80 hover:bg-slate-800/80 border border-slate-700/70 rounded-lg px-2 py-1 transition group';
      const warnPillCls = 'relative inline-flex items-center bg-amber-950/40 hover:bg-amber-900/40 border border-amber-500/70 rounded-lg px-2 py-1 transition group';

      if (!isRec || !health) {
        healthWarningBanner?.classList.add('hidden');
        if (healthWarningText) healthWarningText.textContent = '';
        if (micPill) micPill.className = normalPillCls;
        if (speakerPill) speakerPill.className = normalPillCls;
        return;
      }

      const warnMsg = health.warningMessage || health.audioNoticeMessage;
      if (warnMsg) {
        healthWarningBanner?.classList.remove('hidden');
        if (healthWarningText) healthWarningText.textContent = warnMsg;
      } else {
        healthWarningBanner?.classList.add('hidden');
        if (healthWarningText) healthWarningText.textContent = '';
      }

      const micSilent = (health.micSilenceSeconds || 0) >= 10;
      const speakerSilent = (health.loopbackSilenceSeconds || 0) >= 10;
      if (micPill) micPill.className = micSilent ? warnPillCls : normalPillCls;
      if (speakerPill) speakerPill.className = speakerSilent ? warnPillCls : normalPillCls;
    }

    // ステータスポーリング
    async function pollStatusOnce() {
      try {
        const res = await fetch('/api/status');
        if (!res.ok) return;
        const data = await res.json();

        if (data.sessionId) {
          activeSessionId = data.sessionId;
        }

        if (!isUpdatingAutoUpload && !isStoppingLocally && data.autoUploadOnStop !== undefined && data.autoUploadOnStop !== sessionAutoUpload) {
          updateSessionAutoUploadUI(data.autoUploadOnStop);
        }

        if (data.isRecording && !isRecording) {
          isRecording = true;
          lastPolledShotCount = -1;
          recordBtn.className = 'px-4 py-1.5 rounded-lg font-bold text-xs bg-slate-700 hover:bg-slate-600 text-white shadow-md transition flex items-center space-x-1.5';
          recordBtnIcon.className = 'w-2 h-2 rounded-sm bg-rose-400';
          recordBtnText.textContent = '記録停止';
          screenshotBtn.disabled = false;
          screenshotBtn.classList.remove('hidden');
          screenshotBtn.classList.remove('cursor-not-allowed', 'text-slate-500');
          screenshotBtn.classList.add('bg-slate-700', 'text-slate-200', 'hover:bg-slate-600');

          statusBadge.className = 'px-2.5 py-1 rounded-full text-xs font-bold bg-rose-500/20 text-rose-400 border border-rose-500/30 flex items-center space-x-1.5 animate-pulse';

          if (data.elapsedSeconds !== undefined && data.elapsedSeconds !== null) {
            startTime = Date.now() - (data.elapsedSeconds * 1000);
          } else if (!startTime) {
            startTime = Date.now();
          }
          startTimer();

          if (data.memo && !meetingMemoInput.value && document.activeElement !== meetingMemoInput) {
            meetingMemoInput.value = data.memo;
          }
        } else if (!data.isRecording && isRecording) {
          isRecording = false;
          activeSessionId = null;
          stopTimer();
          timerText.textContent = '待機中';
          statusBadge.className = 'px-2.5 py-1 rounded-full text-xs font-bold bg-emerald-500/20 text-emerald-400 border border-emerald-500/30 flex items-center space-x-1.5';
          statusBadge.classList.remove('animate-pulse');

          recordBtn.className = 'px-4 py-1.5 rounded-lg font-bold text-xs bg-rose-600 hover:bg-rose-500 text-white shadow-md shadow-rose-600/30 transition flex items-center space-x-1.5';
          recordBtnIcon.className = 'w-2 h-2 rounded-full bg-emerald-400';
          recordBtnText.textContent = '記録開始';
          screenshotBtn.disabled = true;
          screenshotBtn.classList.add('hidden');
          resetShotPreviewPill();
          if (isGalleryOpen) {
            galleryCaptureNowBtn.classList.add('hidden');
          }
        }

        if (data.isRecording) {
          const prevCount = lastPolledShotCount;
          const nextCount = data.capturedCount ?? 0;
          updateShotPreviewPill(nextCount, data.latestImage, prevCount >= 0);

          if (isGalleryOpen && activeSessionId && gallerySessionId === activeSessionId) {
            galleryCaptureNowBtn.classList.remove('hidden');
            if (prevCount >= 0 && nextCount !== prevCount) {
              loadGalleryImages(activeSessionId, { preservePosition: true, isAutoUpdate: true });
            }
          }

          const micLevelPct = Math.round(((data.micLevel !== undefined ? data.micLevel : data.audioLevel) || 0) * 100);
          const speakerLevelPct = Math.round((data.loopbackLevel || 0) * 100);
          updateVolumeBars(micLevelPct, speakerLevelPct);
          updateHealthWarningUI(true, data.health);
        } else {
          updateVolumeBars(0, 0);
          updateHealthWarningUI(false, null);
        }

        // アップロード中プログレス更新 (トレイ停止等の同期用)
        if (!isStoppingLocally && data.pipeline) {
          const p = data.pipeline;
          if (p.phase === 'converting' || p.phase === 'uploading' || p.phase === 'verifying') {
            uploadProgressContainer.classList.remove('hidden');
            uploadSuccessMessage.classList.add('hidden');
            uploadStatusText.textContent = p.message || 'Boxへアップロード中...';
            uploadCountBadge.textContent = p.currentFile || `${p.progressPercent || 0}%`;
            uploadProgressBar.style.width = `${p.progressPercent || 0}%`;
            uploadProgressBar.className = 'bg-blue-600 h-2 rounded-full transition-all duration-300';
          }
        }
      } catch { /* ignore */ }
    }

    function startPollingStatus() {
      pollStatusOnce();
      setInterval(pollStatusOnce, 500);

      // ログ＆スプールの定期自動更新 (3秒ごと)
      setInterval(() => {
        loadLogs();
        loadPendingSessions();
      }, 3000);
    }

    // HTMLエスケープヘルパー
    function escapeHtml(str) {
      if (!str) return '';
      return String(str)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#039;');
    }

    // --------------------------------------------------------
    // 📸 スクリーンショット プレビュー・ギャラリーモーダル
    // --------------------------------------------------------
    let isGalleryOpen = false;
    let gallerySessionId = null;
    let galleryImages = [];
    let galleryIndex = 0;
    let isGalleryZoomed = false;
    let renderedStripKey = '';

    function formatCaptureReason(reason) {
      switch ((reason || '').toLowerCase()) {
        case 'initial': return '🎬 開始時';
        case 'manual': return '📸 手動撮影';
        case 'diff':
        case 'phash':
        case 'hybrid': return '✨ スライド変化';
        case 'timer':
        case 'interval': return '⏱️ 定期保存';
        case 'resume': return '🔓 画面ロック復帰';
        case 'recovered':
        case 'captured': return '🖼️ 撮影済';
        default: return reason ? `🖼️ ${reason}` : '🖼️ 撮影済';
      }
    }

    function formatElapsedTime(seconds) {
      const s = Math.max(0, Math.floor(seconds || 0));
      const hh = Math.floor(s / 3600);
      const mm = String(Math.floor((s % 3600) / 60)).padStart(2, '0');
      const ss = String(s % 60).padStart(2, '0');
      return hh > 0 ? `${String(hh).padStart(2, '0')}:${mm}:${ss}` : `${mm}:${ss}`;
    }

    function setGalleryZoom(zoomed) {
      isGalleryZoomed = !!zoomed;
      if (isGalleryZoomed) {
        galleryImageViewport.className = 'w-full h-full overflow-auto block rounded-xl bg-slate-900/60 border border-slate-800/90 p-2';
        galleryMainImage.className = 'max-w-none max-h-none w-auto h-auto mx-auto rounded shadow-2xl cursor-zoom-out';
        galleryZoomToggleBtn.textContent = '🗗 全体表示';
      } else {
        galleryImageViewport.className = 'w-full h-full flex items-center justify-center overflow-hidden rounded-xl bg-slate-900/60 border border-slate-800/90 p-2';
        galleryMainImage.className = 'max-w-full max-h-full object-contain rounded shadow-2xl cursor-zoom-in transition-transform duration-150';
        galleryZoomToggleBtn.textContent = '🔍 拡大';
      }
    }

    window.openSessionGallery = async function(sessionId) {
      if (!sessionId) return;
      gallerySessionId = sessionId;
      galleryImages = [];
      galleryIndex = 0;
      renderedStripKey = '';
      galleryLiveNotice.classList.add('hidden');
      setGalleryZoom(false);

      gallerySessionLabel.textContent = sessionId;
      imageGalleryModal.classList.remove('hidden');
      isGalleryOpen = true;
      renderGallery();

      await loadGalleryImages(sessionId, { jumpToLast: true });
    };

    async function openActiveSessionGallery() {
      if (activeSessionId) {
        await window.openSessionGallery(activeSessionId);
        return;
      }
      try {
        const res = await fetch('/api/record/images');
        if (res.ok) {
          const data = await res.json();
          if (data.sessionId) {
            activeSessionId = data.sessionId;
            await window.openSessionGallery(data.sessionId);
          }
        }
      } catch (err) {
        console.error('アクティブセッション画像取得エラー:', err);
      }
    }

    function closeGallery() {
      isGalleryOpen = false;
      imageGalleryModal.classList.add('hidden');
      galleryLiveNotice.classList.add('hidden');
      setGalleryZoom(false);
    }

    async function loadGalleryImages(sessionId, { jumpToLast = false, preservePosition = false, isAutoUpdate = false } = {}) {
      if (!sessionId) return;
      try {
        const res = await fetch(`/api/sessions/${encodeURIComponent(sessionId)}/images`);
        if (!res.ok) return;
        const data = await res.json();
        const nextImages = data.images || [];

        const prevLen = galleryImages.length;
        const prevFile = galleryImages[galleryIndex] ? galleryImages[galleryIndex].fileName : null;
        const wasAtLatest = prevLen > 0 && galleryIndex === prevLen - 1;

        galleryImages = nextImages;

        if (galleryImages.length === 0) {
          galleryIndex = 0;
        } else if (jumpToLast || prevLen === 0) {
          galleryIndex = galleryImages.length - 1;
        } else if (preservePosition) {
          if (wasAtLatest && galleryImages.length > prevLen) {
            galleryIndex = galleryImages.length - 1;
          } else if (prevFile) {
            const idx = galleryImages.findIndex(img => img.fileName === prevFile);
            galleryIndex = idx >= 0 ? idx : Math.min(galleryIndex, galleryImages.length - 1);
            if (isAutoUpdate && galleryImages.length > prevLen) {
              galleryLiveNoticeText.textContent = `✨ 新しいスクショが追加されました (計 ${galleryImages.length} 枚)`;
              galleryLiveNotice.classList.remove('hidden');
            }
          }
        }

        renderGallery();
      } catch (err) {
        console.error('ギャラリー画像取得エラー:', err);
      }
    }

    function renderGallery() {
      const canCapture = isRecording && activeSessionId && gallerySessionId === activeSessionId;
      if (canCapture) {
        galleryCaptureNowBtn.classList.remove('hidden');
      } else {
        galleryCaptureNowBtn.classList.add('hidden');
      }

      if (!galleryImages || galleryImages.length === 0) {
        galleryCounterBadge.textContent = '0 / 0 枚';
        galleryMainImage.classList.add('hidden');
        galleryEmptyState.classList.remove('hidden');
        galleryPrevBtn.disabled = true;
        galleryNextBtn.disabled = true;
        galleryMetaElapsed.textContent = '⏱️ --:--';
        galleryMetaReason.textContent = '待機中';
        galleryMetaTime.textContent = '';
        galleryMetaFileName.textContent = '';
        galleryThumbStrip.innerHTML = '';
        renderedStripKey = '';
        return;
      }

      galleryIndex = Math.max(0, Math.min(galleryIndex, galleryImages.length - 1));
      const item = galleryImages[galleryIndex];

      galleryCounterBadge.textContent = `${galleryIndex + 1} / ${galleryImages.length} 枚`;
      galleryMainImage.classList.remove('hidden');
      galleryEmptyState.classList.add('hidden');

      if (galleryMainImage.getAttribute('src') !== item.url) {
        galleryMainImage.src = item.url;
      }

      galleryPrevBtn.disabled = galleryIndex <= 0;
      galleryNextBtn.disabled = galleryIndex >= galleryImages.length - 1;

      if (galleryIndex === galleryImages.length - 1) {
        galleryLiveNotice.classList.add('hidden');
      }

      galleryMetaElapsed.textContent = `⏱️ ${formatElapsedTime(item.elapsedSeconds)}`;
      galleryMetaReason.textContent = formatCaptureReason(item.reason);
      galleryMetaTime.textContent = item.timestamp
        ? new Date(item.timestamp).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' })
        : '';
      galleryMetaFileName.textContent = item.fileName || '';

      // フィルムストリップは画像構成が変わった時だけ再生成し、選択状態のみ高速更新
      const stripKey = `${gallerySessionId}:${galleryImages.map(i => i.fileName).join(',')}`;
      if (renderedStripKey !== stripKey) {
        renderedStripKey = stripKey;
        galleryThumbStrip.innerHTML = '';
        galleryImages.forEach((img, idx) => {
          const btn = document.createElement('button');
          btn.type = 'button';
          btn.dataset.idx = String(idx);
          btn.className = 'gallery-thumb-item shrink-0 w-24 rounded-lg overflow-hidden bg-slate-900 border transition focus:outline-none text-left';
          btn.innerHTML = `
            <div class="w-full h-14 bg-slate-950 overflow-hidden">
              <img src="${img.url}" alt="${escapeHtml(img.fileName)}" loading="lazy" class="w-full h-full object-cover" />
            </div>
            <div class="px-1.5 py-0.5 flex items-center justify-between text-[10px] font-mono text-slate-300 bg-slate-950/90">
              <span>${formatElapsedTime(img.elapsedSeconds)}</span>
              <span class="text-slate-500">#${idx + 1}</span>
            </div>
          `;
          btn.addEventListener('click', () => {
            galleryIndex = idx;
            renderGallery();
          });
          galleryThumbStrip.appendChild(btn);
        });
      }

      // 選択中のサムネイル強調とセンタリング
      const thumbButtons = galleryThumbStrip.querySelectorAll('.gallery-thumb-item');
      thumbButtons.forEach((btn, idx) => {
        if (idx === galleryIndex) {
          btn.className = 'gallery-thumb-item shrink-0 w-24 rounded-lg overflow-hidden bg-slate-900 border-2 border-indigo-400 ring-2 ring-indigo-500/50 transition focus:outline-none text-left';
          btn.scrollIntoView({ behavior: 'smooth', block: 'nearest', inline: 'center' });
        } else {
          btn.className = 'gallery-thumb-item shrink-0 w-24 rounded-lg overflow-hidden bg-slate-900 border border-slate-700/80 opacity-65 hover:opacity-100 hover:border-slate-500 transition focus:outline-none text-left';
        }
      });
    }

    closeGalleryBtn.addEventListener('click', closeGallery);
    galleryZoomToggleBtn.addEventListener('click', () => setGalleryZoom(!isGalleryZoomed));
    galleryMainImage.addEventListener('click', () => setGalleryZoom(!isGalleryZoomed));
    galleryRefreshBtn.addEventListener('click', () => loadGalleryImages(gallerySessionId, { preservePosition: true }));
    galleryJumpLatestBtn.addEventListener('click', () => {
      galleryIndex = Math.max(0, galleryImages.length - 1);
      galleryLiveNotice.classList.add('hidden');
      renderGallery();
    });

    galleryPrevBtn.addEventListener('click', () => {
      if (galleryIndex > 0) {
        galleryIndex--;
        renderGallery();
      }
    });
    galleryNextBtn.addEventListener('click', () => {
      if (galleryIndex < galleryImages.length - 1) {
        galleryIndex++;
        renderGallery();
      }
    });

    galleryCaptureNowBtn.addEventListener('click', async () => {
      if (!isRecording || !gallerySessionId) return;
      galleryCaptureNowBtn.disabled = true;
      galleryCaptureNowBtn.innerHTML = '<span>⏳</span><span>撮影中...</span>';
      try {
        const res = await fetch('/api/record/screenshot', { method: 'POST' });
        if (res.ok) {
          await loadGalleryImages(gallerySessionId, { jumpToLast: true });
          setTimeout(pollStatusOnce, 150);
          setTimeout(loadLogs, 300);
        }
      } catch (err) {
        console.error('ギャラリー内手動スクショエラー:', err);
      } finally {
        galleryCaptureNowBtn.disabled = false;
        galleryCaptureNowBtn.innerHTML = '<span>📸</span><span>今すぐ追加</span>';
      }
    });

    // キーボード操作 (ギャラリー ＆ 設定モーダル)
    document.addEventListener('keydown', (e) => {
      if (isGalleryOpen) {
        if (e.key === 'Escape') {
          e.preventDefault();
          closeGallery();
        } else if (e.key === 'ArrowLeft') {
          e.preventDefault();
          if (galleryIndex > 0) {
            galleryIndex--;
            renderGallery();
          }
        } else if (e.key === 'ArrowRight') {
          e.preventDefault();
          if (galleryIndex < galleryImages.length - 1) {
            galleryIndex++;
            renderGallery();
          }
        }
      } else if (!settingsModal.classList.contains('hidden') && e.key === 'Escape') {
        settingsModal.classList.add('hidden');
      }
    });

    // 未送信スプール
    let currentPendingSessions = [];
    let lastPendingJson = '';

    async function loadPendingSessions(forceRefresh = false) {
      try {
        // メモ編集中はDOM再構築によるフォーカス喪失を防ぐ
        if (!forceRefresh && pendingList.contains(document.activeElement) && document.activeElement.tagName === 'INPUT') {
          return;
        }

        const res = await fetch('/api/sessions/pending');
        const list = await res.json();
        currentPendingSessions = list || [];

        const stateKey = JSON.stringify({ list, isRecording, activeSessionId, currentSelectedThemeId, cachedThemes });
        if (!forceRefresh && stateKey === lastPendingJson) {
          return;
        }
        lastPendingJson = stateKey;
        
        if (!list || list.length === 0) {
          pendingSpoolArea.classList.add('hidden');
          pendingList.innerHTML = '';
          return;
        }

        pendingSpoolArea.classList.remove('hidden');
        pendingTitle.textContent = `未送信スプール (${list.length}件)`;
        pendingList.innerHTML = '';

        list.forEach(item => {
          const row = document.createElement('div');
          row.className = 'p-3 rounded-lg bg-slate-900 border border-slate-800 space-y-2 text-xs shadow-sm';
          const memoEscaped = escapeHtml(item.memo || '');
          const sessionEscaped = escapeHtml(item.sessionId);
          const currentTheme = item.themeId || currentSelectedThemeId;
          const isActiveNow = isRecording && activeSessionId === item.sessionId;

          // テーマ切替スイッチのHTML生成 (社員限定 / 全体共有 / 🔒個人限)
          let themeButtonsHtml = '<div class="inline-flex rounded bg-slate-950 p-0.5 border border-slate-700/60">';
          cachedThemes.forEach(t => {
            const isSel = t.id === currentTheme;
            const personal = isPersonalThemeObj(t);
            const icon = getThemeIcon(t);
            const activeBg = personal ? 'bg-teal-600 text-white' : 'bg-indigo-600 text-white';
            const cls = isSel 
              ? `px-2 py-0.5 rounded text-[10px] font-bold ${activeBg}` 
              : 'px-2 py-0.5 rounded text-[10px] font-medium text-slate-400 hover:text-slate-200';
            const titleAttr = personal ? ' title="自分のBox個人専用フォルダへ送る"' : '';
            themeButtonsHtml += `<button onclick="updateSpoolTheme('${sessionEscaped}', '${escapeHtml(t.id)}')" class="${cls}"${titleAttr}>${icon} ${escapeHtml(t.name)}</button>`;
          });
          themeButtonsHtml += '</div>';

          const uploadState = item.pipeline ? item.pipeline.upload : '';
          const statusChipHtml = !isActiveNow && uploadState === 'skipped'
            ? `<span class="px-1.5 py-0.5 rounded bg-amber-500/15 border border-amber-500/30 text-amber-300 text-[10px]">⏸️ 保留</span>`
            : (!isActiveNow && uploadState === 'error'
              ? `<span class="px-1.5 py-0.5 rounded bg-rose-500/20 border border-rose-500/30 text-rose-300 text-[10px]">⚠️ 送信失敗</span>`
              : '');

          const actionButtonsHtml = isActiveNow
            ? `<span class="px-2 py-1 rounded bg-rose-500/20 border border-rose-500/30 text-rose-300 text-[10px] font-semibold animate-pulse">🔴 記録中</span>`
            : `<button onclick="manualUploadBox('${sessionEscaped}')" class="px-2.5 py-1 rounded bg-blue-600 hover:bg-blue-500 text-white text-[11px] font-semibold transition flex items-center space-x-1">
                 <span>🚀</span>
                 <span>Box送信</span>
               </button>
               <button onclick="deleteSession('${sessionEscaped}')" class="px-2 py-1 rounded bg-slate-800 hover:bg-rose-900/60 text-slate-400 hover:text-rose-300 text-[11px] transition">🗑️ 削除</button>`;

          const screenshotHtml = item.screenshotCount > 0
            ? `<button onclick="openSessionGallery('${sessionEscaped}')" class="inline-flex items-center space-x-1 px-2 py-0.5 rounded bg-slate-800 hover:bg-indigo-600/40 border border-slate-700 hover:border-indigo-500/60 text-indigo-300 hover:text-white transition cursor-pointer" title="撮影済みスクリーンショットをプレビュー">
                 <span>🖼️</span>
                 <span>スクショ ${item.screenshotCount}枚 (プレビュー)</span>
               </button>`
            : `<span>📷 スクショ 0枚</span>`;

          row.innerHTML = `
            <div class="flex items-center justify-between gap-1 flex-wrap">
              <div class="flex items-center space-x-2">
                <span class="font-mono text-slate-200 text-xs font-semibold">📁 ${sessionEscaped}</span>
                ${statusChipHtml}
                ${themeButtonsHtml}
              </div>
              <div class="flex items-center space-x-1.5">
                ${actionButtonsHtml}
              </div>
            </div>
            <div class="flex items-center space-x-2 bg-slate-950 border border-slate-800 focus-within:border-indigo-500 rounded px-2 py-1 transition">
              <span class="text-slate-500 text-[11px]">📝</span>
              <input 
                type="text" 
                value="${memoEscaped}" 
                placeholder="会議メモを追加・編集..." 
                class="flex-1 bg-transparent text-[11px] text-slate-200 placeholder-slate-600 focus:outline-none" 
                onchange="updateSpoolMemo('${sessionEscaped}', this.value, this)" 
                onkeydown="if(event.key==='Enter') this.blur();"
              />
              <span class="spool-memo-badge text-[10px] text-emerald-400 opacity-0 transition-opacity">✓</span>
            </div>
            <div class="flex items-center justify-between text-[10px] text-slate-400 pt-0.5">
              <div class="flex items-center space-x-2">
                ${screenshotHtml}
                <span>•</span>
                <span>💾 ${(item.totalSizeBytes / 1024 / 1024).toFixed(1)}MB</span>
              </div>
              <span>${new Date(item.createdAt).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</span>
            </div>
          `;
          pendingList.appendChild(row);
        });
      } catch (err) {
        console.error('未送信スプール取得エラー:', err);
      }
    }

    // スプールのテーマ更新
    window.updateSpoolTheme = async function(sessionId, themeId) {
      try {
        const res = await fetch(`/api/sessions/${encodeURIComponent(sessionId)}/theme`, {
          method: 'PUT',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ themeId })
        });
        if (res.ok) {
          await loadPendingSessions(true);
          await loadLogs();
        }
      } catch (err) {
        console.error('スプールテーマ更新エラー:', err);
      }
    };

    // スプールメモ更新
    window.updateSpoolMemo = async function(sessionId, memo, inputEl) {
      const badge = inputEl.parentElement.querySelector('.spool-memo-badge');
      try {
        const res = await fetch(`/api/sessions/${encodeURIComponent(sessionId)}/memo`, {
          method: 'PUT',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ memo: memo ? memo.trim() : null })
        });
        if (res.ok) {
          if (badge) {
            badge.style.opacity = '1';
            setTimeout(() => { badge.style.opacity = '0'; }, 1500);
          }
          await loadPendingSessions(true);
          await loadLogs();
        }
      } catch (err) {
        console.error('スプールメモ更新エラー:', err);
      }
    };

    window.manualUploadBox = async function(sessionId) {
      const item = currentPendingSessions.find(s => s.sessionId === sessionId);
      const targetThemeId = (item && item.themeId) || currentSelectedThemeId;
      const targetTheme = cachedThemes.find(t => t.id === targetThemeId);
      const themeName = targetTheme ? targetTheme.name : '既定';
      const personalHint = isPersonalThemeObj(targetTheme)
        ? '\n🔒 保存先: 自分のBox個人領域（自分専用フォルダへ自動保存）'
        : '';

      const memoText = item && item.memo ? `\n📝 メモ: 【${item.memo}】` : '';

      const confirmMsg =
        `セッション ${sessionId} をBoxへアップロードしますか？` +
        `${memoText}\n\n` +
        `📁 保存先テーマ: 【${themeName}】${personalHint}`;

      if (!confirm(confirmMsg)) return;

      uploadProgressContainer.classList.remove('hidden');
      uploadSuccessMessage.classList.add('hidden');
      uploadStatusText.textContent = `Boxへアップロード準備中: ${sessionId}`;
      uploadCountBadge.textContent = '送信中';
      uploadProgressBar.style.width = '20%';
      uploadProgressBar.className = 'bg-blue-600 h-2 rounded-full transition-all duration-300';

      try {
        const res = await fetch('/api/box/upload', {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({ sessionId, themeId: targetThemeId })
        });
        const data = await res.json();
        if (data.success) {
          uploadProgressBar.style.width = '100%';
          uploadStatusText.textContent = data.pushSent === false
            ? '✅ BoxへのZIP格納完了（⚠️ 後段サーバ通知は後で自動再キックされます）'
            : (data.pushSent === true
              ? '✅ Box へのZIP格納 ＆ 後段サーバPUSH通知が完了しました！'
              : '✅ Box へのZIPアップロードが完了しました！');
          uploadCountBadge.textContent = '完了';
          uploadSuccessMessage.classList.remove('hidden');
          if (data.folderUrl) {
            boxFolderLink.href = data.folderUrl;
          }
          if (isGalleryOpen && gallerySessionId === sessionId) {
            closeGallery();
          }
          await loadPendingSessions(true);
          await loadLogs();
          setTimeout(() => {
            uploadProgressContainer.classList.add('hidden');
          }, 5000);
        } else {
          uploadStatusText.textContent = `❌ アップロード失敗: ${data.message}`;
          uploadProgressBar.className = 'bg-rose-500 h-2 rounded-full';
        }
      } catch (err) {
        uploadStatusText.textContent = `❌ 通信エラー: ${err.message}`;
        uploadProgressBar.className = 'bg-rose-500 h-2 rounded-full';
      }
    };

    window.deleteSession = async function(sessionId) {
      if (!confirm(`セッション ${sessionId} を削除しますか？`)) return;
      try {
        await fetch(`/api/sessions/${encodeURIComponent(sessionId)}`, { method: 'DELETE' });
        if (isGalleryOpen && gallerySessionId === sessionId) {
          closeGallery();
        }
        await loadPendingSessions(true);
      } catch (err) {
        alert(`削除エラー: ${err.message}`);
      }
    };

    refreshPendingBtn.addEventListener('click', () => loadPendingSessions(true));

    // 動作ログの整形と取得 (案1: 1行バー ＆ 展開コンソール)
    function formatLogLine(line) {
      let cls = 'text-slate-400';
      let bg = '';
      
      if (line.includes('【Box格納完了】') || line.includes('【後段サーバPUSH完了】') || line.includes('【未処理ZIP再キック完了】')) {
        cls = 'text-emerald-300 font-bold';
        bg = 'bg-emerald-950/60 border border-emerald-800/80 px-1.5 py-0.5 rounded my-0.5';
      } else if (line.includes('❌') || line.includes('エラー') || line.includes('FAIL')) {
        cls = 'text-rose-400 font-semibold';
        bg = 'bg-rose-950/30 px-1 rounded';
      } else if (line.includes('⚠️') || line.includes('警告') || line.includes('WARN')) {
        cls = 'text-amber-400';
      } else if (line.includes('🎙️') || line.includes('⏹️')) {
        cls = 'text-sky-300 font-medium';
      } else if (line.includes('🚀') || line.includes('⭐')) {
        cls = 'text-blue-300';
      } else if (line.includes('📸')) {
        cls = 'text-purple-300';
      } else if (line.includes('🔗')) {
        cls = 'text-indigo-300 font-semibold';
      }

      const escaped = line
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;');
      
      const linked = escaped.replace(/(https?:\/\/[^\s]+)/g, '<a href="$1" target="_blank" class="text-indigo-400 hover:text-indigo-300 underline font-semibold">$1 ↗</a>');

      return `<div class="${cls} ${bg} break-all">${linked}</div>`;
    }

    async function loadLogs() {
      try {
        const res = await fetch('/api/logs?limit=150');
        if (!res.ok) return;
        const logs = await res.json();
        const jsonStr = JSON.stringify(logs);
        if (jsonStr === lastLogJson) return;
        lastLogJson = jsonStr;

        if (!logs || logs.length === 0) {
          latestLogSummary.innerHTML = '<span class="text-slate-500 text-[10px]">ログはありません。</span>';
          logConsole.innerHTML = '<div class="text-slate-500 text-[10px]">ログはありません。</div>';
          return;
        }

        // 1行ステータスバー用の最新ログ（直近のBox格納完了があればそれを優先）
        let boxDoneLog = logs.slice().reverse().find(l => l.includes('【Box格納完了】'));
        let targetLine = boxDoneLog || logs[logs.length - 1];
        
        let summaryHtml = escapeHtml(targetLine);
        summaryHtml = summaryHtml.replace(/(https?:\/\/[^\s]+)/g, '<a href="$1" target="_blank" class="text-indigo-400 hover:underline font-bold">$1 ↗</a>');
        
        if (targetLine.includes('【Box格納完了】')) {
          latestLogSummary.innerHTML = `<span class="text-emerald-400 font-bold">${summaryHtml}</span>`;
        } else if (targetLine.includes('❌') || targetLine.includes('エラー')) {
          latestLogSummary.innerHTML = `<span class="text-rose-400 font-medium">${summaryHtml}</span>`;
        } else {
          latestLogSummary.innerHTML = `<span class="text-slate-300">${summaryHtml}</span>`;
        }

        logConsole.innerHTML = logs.map(formatLogLine).join('');

        if (autoScrollLogs.checked && !logExpandedArea.classList.contains('hidden')) {
          logConsole.scrollTop = logConsole.scrollHeight;
        }
      } catch (err) {
        console.error('ログ取得エラー:', err);
      }
    }

    refreshLogsBtn.addEventListener('click', loadLogs);
    clearLogsBtn.addEventListener('click', async () => {
      try {
        await fetch('/api/logs', { method: 'DELETE' });
        await loadLogs();
      } catch (err) {
        console.error('ログクリアエラー:', err);
      }
    });

    // アプリ終了
    shutdownBtn.addEventListener('click', async () => {
      if (!confirm('WinMeetingRecorder を終了しますか？\n（録音中の場合は停止してから終了してください）')) return;
      try {
        shutdownBtn.disabled = true;
        shutdownBtn.textContent = '終了中...';
        await fetch('/api/app/shutdown', { method: 'POST' });
        document.body.innerHTML = '<div class="flex items-center justify-center min-h-screen text-slate-400 font-mono text-sm">WinMeetingRecorder は終了しました。このタブを閉じてください。</div>';
      } catch (err) {
        alert('終了エラー: ' + err.message);
        shutdownBtn.disabled = false;
        shutdownBtn.textContent = '✕ 終了';
      }
    });

    // ページロード開始
    init();
  </script>
</body>
</html>
""";
}
