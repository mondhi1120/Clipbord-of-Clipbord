# クリップボード整理

Windows 11 用のデスクトップアプリです。別のアプリでコピーしたテキストを、記録中に古い順に集めます。Minecraft の座標をまとめたり、貼り付けた名前と記録を対応させてチャット用のテキストにしたりできます。記録は PC 内のメモリに保持し、アカウントやサーバーは使いません。

## ダウンロードと起動

1. [GitHub の最新リリース](https://github.com/mondhi1120/Clipbord-of-Clipbord/releases/latest)を開きます。
2. **Assets** から **ClipboardOrganizer.exe** をダウンロードします。
3. ダウンロードした EXE をダブルクリックして起動します。

配布版は Windows 11 x64 向けです。必要な .NET ランタイムを同梱しているため、.NET SDK やランタイムの事前インストールは不要です。

## 使い方

1. **スタート**を押し、Minecraft やブラウザ、メモ帳などでテキストをコピーします。改行を含むテキストも、コピー1回につき1枚のカードになります。
2. **一時停止**で記録を止め、**再開**で続きから記録できます。**終了**を押した後も一覧と出力を利用できます。再度**スタート**を押すと一覧の続きに記録します。
3. **Minecraft 座標モード**をオンにすると、内容の出力は座標だけになります。角括弧と区切り方を選び、**内容だけコピー**を押します。モードをオフにすると、すべての記録を改行でつないで出力します。
4. 名前を1行ずつ入力または貼り付けると、記録の順番に対応します。**表をコピー**を押すと `拠点の座標: [10,11,11]` のような形式になります。名前付きの表では、Minecraft 座標モードで認識した座標には常に角括弧が付きます。記録中の改行は表をコピーするときだけ `\n` に置き換えます。
5. **リセット**で一覧と名前欄を空にして待機状態へ戻します。ウィンドウを閉じたときも記録は消えます。

アプリの出力ボタンを押しても記録件数は増えません。Windows が次のコピーで上書きする前に読み取れたテキストを記録します。

## ソースから起動・ビルド

- Windows 11
- .NET 10 SDK（Windows 版）。[Microsoft の .NET ダウンロード](https://dotnet.microsoft.com/ja-jp/download/dotnet/10.0)
- VS Code と PowerShell（開発・起動用）

VS Code で `README.md` と `src/` があるフォルダを開き、PowerShell ターミナルで実行します。

起動

```powershell
dotnet run --project .\src\ClipboardOrganizer\ClipboardOrganizer.csproj
```

ビルド

```powershell
dotnet build .\src\ClipboardOrganizer\ClipboardOrganizer.csproj
```

検証環境でプロジェクトの隣に `.dotnet-sdk` がある場合は、同じターミナルで次を実行してから起動・ビルドできます。

```powershell
$clipboardSdk = (Resolve-Path -LiteralPath '..\.dotnet-sdk').Path
$env:DOTNET_ROOT = $clipboardSdk
$env:Path = "$clipboardSdk;$env:Path"
```

[仕様](docs/specification.md) · [実装計画](docs/implementation_plan.md) · [実装・確認状況](docs/implementation_status.md)
