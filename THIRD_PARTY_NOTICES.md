# 第三方資料出處與授權

本插件內建兩份「時尚品鑑提示分類 → 道具編號」對照資料，執行期不連線下載。
兩份都以遊戲 `FashionCheckThemeCategory` 表的列號對應分類；載入時取兩份的聯集，
再略過台服 `Item` 表裡不存在或名稱為空的道具。

## 1. 上游 AvantGarde 社群資料庫（Google 試算表）快照

- 檔案：`AvantGarde/Data/FashionSheet-snapshot-20261206.csv`
- 來源：<https://docs.google.com/spreadsheets/d/e/2PACX-1vR26PTxSzanzniszYo3TROm7cxcRDlQclpS6PEHfFy498iiemAfmBK4uLNliQxaCV_huv7W_PAiIB4S/pub?output=csv>
- 快照日期：2026-12-06（逐字保存，未修改）
- 說明：上游 AvantGarde（NeNeppie/AvantGarde）的社群協作資料庫，上游已於 2026-08 停用。
- 授權：資料依原出處條款，本 repo 不另行授權。

## 2. FFXIVGachaSpreadsheet `FashionReport.json`

- 檔案：`AvantGarde/Data/FashionReport-gacha-20261206.csv`
- 來源：<https://github.com/Infiziert90/FFXIVGachaSpreadsheet>（`website/static/data/FashionReport.json`）
- 取得日期：2026-12-06（來源標示的最後更新：2026-12-06 08:52:48 GMT）
- 轉換：只取 `Categories`（分類編號 → 道具編號），捨棄使用次數與染劑資料；道具編號遞增排序。
- 授權：MIT，原文如下。

```
MIT License

Copyright (c) 2023 Infi <infiziert@protonmail.ch>

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
