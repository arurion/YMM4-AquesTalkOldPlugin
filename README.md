# YMM4 AquesTalk旧版プラグイン

![cover](docs/images/banner.png)

旧ライセンス版AquesTalk（2011年1月以前に公開されたDLL）を、ゆっくりMovieMaker4 Liteで使えるようにする音声合成プラグインです。

YMM4はv4.2.0.0で旧AquesTalkからAquesTalk1へ切り替わり、営利利用には使用ライセンスの購入が必要になりました。本プラグインは、旧規定の範囲で配布できる旧版DLLを、YMM4 Liteへ連携プラグインとして追加するものです。

## インストール

1. Releaseから `AquesTalkOldPlugin.ymme` をダウンロードする
2. ダブルクリックしてYMM4 Liteへインストールする（または中身を `YMM4フォルダ\user\plugin\AquesTalkOldPlugin\` に配置する）

## 使い方

キャラクターの声質で「AquesTalk（旧版）」の各声種を選んでください。

- 女性1 / 女性2 / 男性1 / 男性2 / ロボット1 / 中性的な声1 / 機械的な声（低め） / 機械的な声（高め）
- 話速は50〜300%で調整できます

## 仕組み

旧版DLLは32bit版のみのため、64bitのYMM4本体からは直接ロードできません。本プラグインは32bitの別プロセス（`AqOldHost.exe`）経由で旧DLLを呼び出して合成します。YMM4本体がWin32ServiceでAquesTalkを呼ぶのと同じ方式です。

## 動作確認

- YMM4 Lite v4.58.0.0（Windows）でプラグインの読み込み、声質一覧への表示を確認済み
- 32bitホスト単体での合成（女性1、8kHz/16bit/モノラルWAV）を確認済み

## ビルド

- プラグイン本体: `src/AquesTalkOldPlugin/`（C# / .NET 11、YMM4フォルダの `YukkuriMovieMaker.Plugin.dll` と `YukkuriMovieMaker.Controls.dll` を参照。参照先は環境変数 `YMM4DirPath` で指定）
- 32bitホスト: `src/AqOldHost/main.c`（C、x86 Windows向けにビルド）

## ライセンス表記

本製品はアクエスト社の規則音声合成ライブラリ「AquesTalk」を使用しており、その著作権はアクエスト社に帰属します。生成される音声は「AquesTalk」による合成音声です。

同梱のAquesTalk.dllは、2009/06/09版の使用許諾書（各声種フォルダ内の `AqLicense.txt`）の条件に従って組み込み配布しています。旧規定では、許諾書の複製をDLLと同じディレクトリに保存すること、著作権がアクエスト社に帰属することを明記すること、その音声が「AquesTalk」による合成音声であることを利用者がわかるようにすること、の3条件を満たす場合に限り、DLLの組み込み配布が認められています。

なお、アクエスト社は公式ブログで「どうかどうか、最新のライブラリを使ってください」とお願いしています。営利利用で継続的に使う場合は、最新版ライブラリの使用ライセンス購入もご検討ください。

本プラグイン自体のソースコードはMITライセンスです（`LICENSE` 参照）。同梱のAquesTalk.dllおよびAqLicense.txtはMITライセンスの対象外です。
