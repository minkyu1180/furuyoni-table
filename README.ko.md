# 후루요니 · 상대 여신 요약표

[English](README.md) · **한국어** · [日本語](README.ja.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md)

Steam판 [벚꽃 내리는 시대에 결투를](https://store.steampowered.com/app/3446770/)의 결투 화면에서 상대 여신이 고를 수 있는 카드를 확인하는 비공식 도우미입니다.

[![Windows 다운로드](https://img.shields.io/github/v/release/minkyu1180/furuyoni-table?display_name=tag&style=flat-square&logo=github&label=Windows%20%EB%8B%A4%EC%9A%B4%EB%A1%9C%EB%93%9C&color=A63F68)](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe) · [Microsoft Store에서 설치](https://apps.microsoft.com/detail/9NNCL9NHDC08) · [릴리즈 노트](https://github.com/minkyu1180/furuyoni-table/releases/latest)

[Furuyoni_Table.exe](https://github.com/minkyu1180/furuyoni-table/releases/latest/download/Furuyoni_Table.exe)만 내려받아 설치 없이 바로 실행할 수 있습니다. 게임은 별도로 설치해 주세요.

## 사용법

1. 게임을 실행하고 `Furuyoni_Table.exe`를 더블클릭하세요. 손잡이가 안 보이면 게임 창을 클릭하세요.
2. 결투 화면 오른쪽 위에 상대 여신의 얼굴이 모두 보이면 <strong>인식 시작!</strong>을 누르세요. 한 명이라도 인식하면 버튼이 청록색 <strong>결착!</strong>으로 바뀌고, 툴팁에 위쪽 여신과 아래쪽 여신의 이름이 차례로 표시됩니다.
3. 확인된 여신의 **얼굴이나 이름표** 위에 마우스를 올리면 손잡이 아래에 요약표가 뜹니다. 마우스를 떼면 다시 접힙니다.
4. 결투가 끝나면 <strong>결착!</strong>을 누르세요. 두 여신의 선택을 해제하고 다음 결투를 기다립니다.

한 명만 인식해 **토코요/미확인**으로 표시되면 손잡이를 우클릭한 뒤 **두 번째 여신** 메뉴에서 아래쪽 여신을 직접 지정하세요. 둘 다 미확인이면 오른쪽 위 초상화가 모두 보이는 상태에서 <strong>인식 시작!</strong>을 다시 누르거나 우클릭으로 두 여신을 직접 지정하세요.

모든 여신은 얼굴부터 이름표 본체의 뾰족한 끝까지 마우스에 반응합니다.

## 손잡이 사용법

| 하고 싶은 일 | 조작 |
| --- | --- |
| 요약표 옮기기 | **이동**을 잡고 끌기 |
| 인식된 여신 둘 확인하기 | **이동** 위에 마우스 올리기 |
| 글자 크기 바꾸기 | 손잡이 우클릭 → **요약지 크기** |
| 잘못 인식된 여신 바꾸기 | 손잡이 우클릭 → **첫 번째 여신**(위쪽) 또는 **두 번째 여신**(아래쪽) |
| 표시 언어 바꾸기 | 손잡이 우클릭 → **언어 / Language** → 원하는 언어 또는 **Windows 설정** 선택 |
| 직접 종료하기 | 손잡이의 **×** 클릭하기 |

> 요약표 위치는 화면 최상단을 추천드립니다.

처음에는 손잡이가 게임 화면 왼쪽 위에 뜹니다. 요약표 크기는 <strong>큼 (120%)</strong>으로 설정되며, 언어는 Windows 표시 언어를 따릅니다. 위치와 크기, 언어 설정은 다음 실행에도 유지됩니다.

본 프로그램은 게임 종료 시 자동으로 종료됩니다.

## 직접 빌드하기

소스 코드 ZIP의 압축을 푼 뒤 프로젝트 폴더에서 명령 프롬프트를 열고 `Build.cmd exe`를 실행하면 EXE만 만들 수 있습니다. 스토어용 MSIX도 함께 만들려면 MakeAppx가 포함된 Windows SDK를 설치하고 `Build.cmd`를 실행하세요. [기술 문서](TECHNICAL_NOTES.md)

---

**문의 및 버그 제보** · [petalmoon.dev@gmail.com](mailto:petalmoon.dev@gmail.com) · [개인정보처리방침](PRIVACY.md#ko)

원작 『벚꽃 내리는 시대에 결투를』([桜降る代に決闘を](https://furuyoni.sekiseiro.com/))의 저작권은 **BakaFire Party**에 있습니다. 일러스트는 **TOKIAME**가 담당했습니다.

[ふるよに再演コモンズ/BakaFire,TOKIAME](https://furuyoni.sekiseiro.com/re/add-contents/commons/)
