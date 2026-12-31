# サードパーティ表記 / ffmpeg の扱い

## ffmpeg / ffprobe は同梱しない (導入済みを検出して使う)

本ソフトは動画からのフレーム抽出に ffmpeg / ffprobe を使いますが、
**ffmpeg のバイナリは同梱していません**。理由は次のとおりです。

- 一般に配布されている Windows 向け ffmpeg ビルドの多くは libx264 等の
  GPL コンポーネントを有効化した GPL 構成であり、同梱配布すると
  配布物全体に GPL の条件が及びます。有料版 (EULA・非公開) へ同じ方式を
  持ち込むと配布条件と衝突するため、両版とも「利用者が導入済みの
  ffmpeg / ffprobe を検出して使う」方式に統一しました。
- 検出順は「アプリと同じフォルダ → PATH → 代表的な導入先
  (chocolatey、Program Files\ffmpeg、C:\ffmpeg、winget の Gyan.FFmpeg)」です。
  本ソフトは ffmpeg をダウンロード・インストールしません。
- ffmpeg / ffprobe が見つからない場合は、画面に導入方法の案内
  (winget install Gyan.FFmpeg の例) を表示します。フレーム抽出は
  ffmpeg が必須です。

## その他

- 外部 NuGet パッケージは使用していません (.NET 10 標準ライブラリのみ)。
- 動画ファイルは読み取り専用で開き、変更・移動・削除はしません。
  抽出フレームとプレビュー画像は、動画と同じフォルダ内の
  「(動画名)_safearea」フォルダへ新規作成します。
