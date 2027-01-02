# 散樱乱武速查表

[English](README.md) · [한국어](README.ko.md) · [日本語](README.ja.md) · **简体中文** · [繁體中文](README.zh-Hant.md)

这是为 Steam 版《[散樱乱武 ～绚烂竞演～](https://store.steampowered.com/app/3446770/)》制作的非官方辅助工具。对局时，将鼠标悬停在对手的女神头像上，即可查看该女神可选的卡牌。

[![下载 Windows 版](https://img.shields.io/github/v/release/minkyu1180/furuyoni-table?display_name=tag&style=flat-square&logo=github&label=%E4%B8%8B%E8%BD%BD%20Windows%20%E7%89%88&color=A63F68)](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) · [从 Microsoft Store 安装](https://apps.microsoft.com/detail/9NNCL9NHDC08) · [更新说明](https://github.com/minkyu1180/furuyoni-table/releases/latest)

只需下载 [Furuyoni_Table.exe](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) 即可使用，无需安装本工具。游戏本体需另行安装。

## 使用方法

1. 启动游戏，双击 `Furuyoni_Table.exe`。如果看不到工具栏，请点击游戏窗口。
2. 等对手的两位女神头像都出现在对局画面右上角后，点击 **开始识别**。只要识别出一位女神，按钮就会变成蓝绿色，文字变为 **结束对局**。提示框会按从上到下的顺序显示两位女神的名字。
3. 识别成功后，将鼠标悬停在女神的**头像或名称牌**上，工具栏下方就会展开卡牌速查表。名称牌最右侧的尖角也能触发显示。移开鼠标后，速查表会自动收起。
4. 对局结束后，点击 **结束对局**，清除两位女神的选择，为下一局做准备。

如果提示框显示 **常世/未识别**，请右键点击工具栏，选择 **第二位女神**，手动指定下方的女神。如果两位都未识别，请确保两个头像清晰可见，再次点击 **开始识别**，或右键点击工具栏手动指定两位女神。

## 工具栏操作

| 功能 | 操作 |
| --- | --- |
| 移动速查表 | 拖动 **移动** |
| 确认已选的两位女神 | 将鼠标悬停在 **移动** 上 |
| 调整字号 | 右键点击工具栏 → **速查表大小** |
| 更正识别结果 | 右键点击工具栏 → **第一位女神**（上方）或 **第二位女神**（下方） |
| 切换显示语言 | 右键点击工具栏 → **语言 / Language** → 选择语言或 **跟随 Windows** |
| 退出工具 | 点击 **×** |

> 建议将工具栏放在屏幕顶部，为下方的速查表留出空间。

首次启动时，工具栏会出现在游戏画面左上角，速查表大小默认为 **大 (120%)**，显示语言跟随 Windows。下次启动时会保留位置、大小和语言设置。

退出游戏时，本工具会自动关闭。

## 从源代码构建

解压源代码 ZIP 文件，在项目文件夹中打开命令提示符。运行 `Build.cmd exe` 即可单独生成 EXE。如需同时生成 Microsoft Store 用的 MSIX 包，请先安装包含 MakeAppx 的 Windows SDK，再运行 `Build.cmd`。[技术说明（韩文）](TECHNICAL_NOTES.md)

---

**联系与问题反馈** · [petalmoon.dev@gmail.com](mailto:petalmoon.dev@gmail.com) · [隐私政策](PRIVACY.md#zh-hans)

原作《[桜降る代に決闘を](https://furuyoni.sekiseiro.com/)》的版权归 **BakaFire Party** 所有。插画由 **TOKIAME** 绘制。

[ふるよに再演コモンズ/BakaFire,TOKIAME](https://furuyoni.sekiseiro.com/re/add-contents/commons/)
