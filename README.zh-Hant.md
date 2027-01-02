# 散櫻亂武速查表

[English](README.md) · [한국어](README.ko.md) · [日本語](README.ja.md) · [简体中文](README.zh-Hans.md) · **繁體中文**

這是為 Steam 版《[散櫻亂武 ～絢爛競演～](https://store.steampowered.com/app/3446770/)》製作的非官方輔助工具。對局時，將滑鼠游標移到對手的女神頭像上，就能查看該女神可選用的卡牌。

[![下載 Windows 版](https://img.shields.io/github/v/release/minkyu1180/furuyoni-table?display_name=tag&style=flat-square&logo=github&label=%E4%B8%8B%E8%BC%89%20Windows%20%E7%89%88&color=A63F68)](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) · [從 Microsoft Store 安裝](https://apps.microsoft.com/detail/9NNCL9NHDC08) · [更新說明](https://github.com/minkyu1180/furuyoni-table/releases/latest)

下載 [Furuyoni_Table.exe](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) 即可使用，無須安裝本工具。遊戲本體須另行安裝。

## 使用方式

1. 啟動遊戲，按兩下 `Furuyoni_Table.exe`。如果沒看到工具列，請點一下遊戲視窗。
2. 等對手兩位女神的頭像都出現在對局畫面右上角後，點選 **開始辨識**。只要辨識出一位女神，按鈕就會變成藍綠色，文字也會改為 **結束對局**。提示框會依照由上到下的順序顯示兩位女神的名字。
3. 辨識成功後，將滑鼠游標移到女神的**頭像或名稱牌**上，工具列下方就會展開卡牌速查表。移到名稱牌最右側的尖角也能顯示速查表。移開游標後，速查表會自動收合。
4. 對局結束後，點選 **結束對局**，清除兩位女神的選擇，準備下一場對局。

如果提示框顯示 **常世/未辨識**，請在工具列上按滑鼠右鍵，選擇 **第二位女神**，手動指定下方的女神。如果兩位都未辨識出來，請確認兩個頭像都清楚可見，再次點選 **開始辨識**，或在工具列上按右鍵手動指定兩位女神。

## 工具列操作

| 功能 | 操作 |
| --- | --- |
| 移動速查表 | 拖曳 **移動** |
| 確認已選的兩位女神 | 將滑鼠游標移到 **移動** 上 |
| 調整文字大小 | 在工具列上按右鍵 → **速查表大小** |
| 修正辨識結果 | 在工具列上按右鍵 → **第一位女神**（上方）或 **第二位女神**（下方） |
| 切換顯示語言 | 在工具列上按右鍵 → **語言 / Language** → 選擇語言或 **依 Windows 設定** |
| 關閉工具 | 點選 **×** |

> 建議將工具列放在螢幕頂端，讓下方的速查表有足夠的顯示空間。

第一次啟動時，工具列會出現在遊戲畫面左上角，速查表大小預設為 **大 (120%)**，顯示語言依照 Windows 的設定。下次啟動時會保留位置、大小和語言設定。

結束遊戲時，本工具會自動關閉。

## 從原始碼建置

解壓縮原始碼 ZIP 檔，在專案資料夾中開啟命令提示字元。執行 `Build.cmd exe` 即可單獨產生 EXE。若要一併產生 Microsoft Store 用的 MSIX 套件，請先安裝含 MakeAppx 的 Windows SDK，再執行 `Build.cmd`。[技術說明（韓文）](TECHNICAL_NOTES.md)

---

**聯絡與問題回報** · [petalmoon.dev@gmail.com](mailto:petalmoon.dev@gmail.com) · [隱私權政策](PRIVACY.md#zh-hant)

原作《[桜降る代に決闘を](https://furuyoni.sekiseiro.com/)》的著作權歸 **BakaFire Party** 所有。插畫由 **TOKIAME** 繪製。

[ふるよに再演コモンズ/BakaFire,TOKIAME](https://furuyoni.sekiseiro.com/re/add-contents/commons/)
