# Furuyoni Table

**English** · [한국어](README.ko.md) · [日本語](README.ja.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md)

Furuyoni Table is an unofficial Windows overlay for the Steam version of [Sakura Arms \~Radiant Duels\~](https://store.steampowered.com/app/3446770/). Hover over either opposing Megami during a duel to see the cards available to your opponent.

[![Download for Windows](https://img.shields.io/github/v/release/minkyu1180/furuyoni-table?display_name=tag&style=flat-square&logo=github&label=Download%20for%20Windows&color=A63F68)](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) · [Get it from Microsoft Store](https://apps.microsoft.com/detail/9NNCL9NHDC08) · [Release notes](https://github.com/minkyu1180/furuyoni-table/releases/latest)

Download [Furuyoni_Table.exe](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe). The overlay runs without installation and requires the game on Steam.

## During a duel

1. Launch the game, then double-click `Furuyoni_Table.exe`. If the toolbar is hidden, click the game window.
2. When both opposing portraits are visible in the upper right, click **Scan**. If the overlay recognizes at least one Megami, the button turns teal and reads **End duel**. A tooltip lists the upper Megami first, then the lower one.
3. Hover over a recognized portrait or its nameplate to open the card reference below the toolbar. You can hover anywhere on the nameplate, including the pointed tip. Move the pointer away to hide the reference.
4. When the duel is over, click **End duel** to clear both selections for the next duel.

If the tooltip shows **Tokoyo/Unknown**, right-click the toolbar and choose **Second Megami** to select the lower Megami manually. If neither portrait is recognized, make sure both are visible and click **Scan** again, or select both Megami manually.

## Toolbar controls

| What you want to do | How |
| --- | --- |
| Move the reference | Drag **Move** |
| Check both names | Hover over **Move** |
| Change the text size | Right-click → **Sheet size** |
| Correct a selection | Right-click → **First Megami** (upper) or **Second Megami** (lower) |
| Change the language | Right-click → **Language** → choose a language or **Use Windows language** |
| Close the overlay | Click **×** |

> Place the toolbar at the top of the screen to leave room for the cards below it.

On first launch, the toolbar appears in the upper left of the game window. The default sheet size is **Large (120%)**, and the overlay follows your Windows display language. The overlay remembers the toolbar position, sheet size and language for your next session.

The overlay closes automatically when you exit the game.

## Build from source

Download and extract the source ZIP. In the project folder, run `Build.cmd exe` from Command Prompt to build just the EXE. To build both the EXE and the Store MSIX package, install the Windows SDK with MakeAppx and run `Build.cmd`. [Technical notes in Korean](TECHNICAL_NOTES.md)

---

**Questions and bug reports** · [petalmoon.dev@gmail.com](mailto:petalmoon.dev@gmail.com) · [Privacy policy](PRIVACY.md#en)

[桜降る代に決闘を](https://furuyoni.sekiseiro.com/) (Sakura Arms) © **BakaFire Party**. Illustrations by **TOKIAME**.

[ふるよに再演コモンズ/BakaFire,TOKIAME](https://furuyoni.sekiseiro.com/re/add-contents/commons/)
