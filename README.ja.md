# ふるよに早見表

[English](README.md) · [한국어](README.ko.md) · **日本語** · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md)

Steam版『[桜降る代に決闘を ～絢爛競演～](https://store.steampowered.com/app/3446770/)』の非公式ツールです。決闘中に相手のメガミにカーソルを合わせると、そのメガミが使えるカードを一覧で確認できます。

[![Windows 版をダウンロード](https://img.shields.io/github/v/release/minkyu1180/furuyoni-table?display_name=tag&style=flat-square&logo=github&label=Windows%20%E7%89%88%E3%82%92%E3%83%80%E3%82%A6%E3%83%B3%E3%83%AD%E3%83%BC%E3%83%89&color=A63F68)](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) · [Microsoft Store からインストール](https://apps.microsoft.com/detail/9NNCL9NHDC08) · [リリースノート](https://github.com/minkyu1180/furuyoni-table/releases/latest)

[Furuyoni_Table.exe](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) をダウンロードするだけで使えます。ツールのインストールは不要です。ゲーム本体は別途インストールしてください。

## 使い方

1. ゲームを起動し、`Furuyoni_Table.exe` をダブルクリックします。ツールバーが表示されない場合は、ゲーム画面をクリックしてください。
2. 決闘画面の右上に相手のメガミの顔が2柱とも表示されたら、**認識開始！** をクリックします。1柱でも認識すると、ボタンが青緑色の **決着！** に変わり、ツールチップに上段、下段の順で名前が表示されます。
3. 認識されたメガミの**顔または名前欄**にカーソルを合わせると、ツールバーの下に早見表が開きます。名前欄の右端の尖った部分まで反応します。カーソルを外すと閉じます。
4. 決闘が終わったら **決着！** をクリックします。2柱の選択が解除され、次の決闘に備えられます。

**トコヨ/未認識** と表示された場合は、ツールバーを右クリックして **2柱目** から下段のメガミを選べます。どちらも認識されなかった場合は、両方の顔が見える状態で再度 **認識開始！** をクリックするか、右クリックで2柱を手動で選んでください。

## ツールバーの使い方

| やりたいこと | 操作 |
| --- | --- |
| 早見表を移動する | **移動** をドラッグ |
| 選択中の2柱を確認する | **移動** にカーソルを合わせる |
| 文字の大きさを変える | 右クリック → **早見表のサイズ** |
| 認識結果を修正する | 右クリック → **1柱目**（上段）または **2柱目**（下段） |
| 表示言語を変える | 右クリック → **言語 / Language** → 言語または **Windows の設定** を選択 |
| ツールを終了する | **×** をクリック |

> 早見表を下まで見やすくするには、ツールバーを画面の一番上に置くのがおすすめです。

初回起動時は、ゲーム画面の左上にツールバーが表示されます。早見表のサイズは **大 (120%)** で、表示言語は Windows の設定に従います。位置、サイズ、言語の設定は次回の起動時にも引き継がれます。

ゲームを終了すると、このツールも自動的に終了します。

## ソースからビルドする

ソースコードの ZIP を展開し、プロジェクトフォルダーでコマンドプロンプトを開きます。EXE だけを作る場合は `Build.cmd exe` を実行してください。ストア用の MSIX も作る場合は、MakeAppx を含む Windows SDK をインストールしてから `Build.cmd` を実行してください。[技術資料（韓国語）](TECHNICAL_NOTES.md)

---

**お問い合わせ・不具合の報告** · [petalmoon.dev@gmail.com](mailto:petalmoon.dev@gmail.com) · [プライバシーポリシー](PRIVACY.md#ja)

原作『[桜降る代に決闘を](https://furuyoni.sekiseiro.com/)』の著作権は **BakaFire Party** に帰属します。イラストは **TOKIAME** 氏が担当しています。

[ふるよに再演コモンズ/BakaFire,TOKIAME](https://furuyoni.sekiseiro.com/re/add-contents/commons/)
