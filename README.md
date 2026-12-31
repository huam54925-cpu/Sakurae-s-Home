<p align="center"><img src="Assets/HomeIcon.png" width="92" alt="Sakurae’s Home"></p>
<h1 align="center">Sakurae’s Home ・ サクラエの家</h1>
<p align="center">Android · ARM64 · Unity 6 · 1.5.0</p>

<p align="center"><a href="#english">English</a>　·　<a href="#japanese">日本語</a>　·　<a href="https://github.com/huam54925-cpu/Sakurae-s-Home/releases">Releases</a>　·　<a href="CREDITS.md">Credits</a></p>

<p align="center">
  <img src="docs/images/home.png" width="30%" alt="Morning in the pink bedroom">
  <img src="docs/images/park.png" width="30%" alt="An afternoon on the park swing">
  <img src="docs/images/tea.png" width="30%" alt="Making tea after dark">
</p>

<a id="english"></a>
## A day at home

Follow a quiet day from the bedroom to the lakeside. Sit down for a conversation, pick a postcard for the travel journal, or watch the evening settle over the kitchen as tea brews.

**In 1.5.0**, Observation Mode gives the day seven possible routines. Open **镜头 → 观察模式** to follow one. You can move the camera without interrupting the routine. Tap the lock beside **自动** to pause the schedule after the current activity, then choose a place or activity yourself. Tap **手动** to resume.

- **At home** · Read together, fill the diary and revisit earlier conversations.
- **In the park** · Try the swings, go for a run or wait out the rain under the pavilion.
- **At night** · Make tea, switch on a desk lamp or choose how long to stay in a room.

The game runs in portrait on **Android 8.0 or newer, ARM64**. Its interface and dialogue are in Simplified Chinese. The public build omits background recordings. The character appears in the Android app. Private character source files are excluded from the repository.

<a id="japanese"></a>
## サクラエと過ごす一日

朝はピンクの寝室から、昼は公園のブランコへ。湖畔で撮った写真を旅の手帳に残したら、夜はキッチンで紅茶をいれながら、ゆっくり過ごせます。

**バージョン 1.5.0** では、7 種類の過ごし方がある観察モードを楽しめます。**「镜头」→「观察模式」** を選ぶと一日が始まります。カメラを動かしても予定はそのまま進みます。「自动」の横にある鍵をタップすると、今の行動が終わったところで時間が止まり、次の行き先や行動を自分で選べます。「手动」をタップすると自動に戻ります。

- **家で**　いっしょに本を読んだり、日記を開いて以前の会話を振り返ったりできます。
- **公園で**　ランニングやブランコを楽しめます。雨が降ったら東屋でひと休み。
- **夜に**　紅茶をいれたり、デスクライトをつけたり、部屋にいる時間を調整したりできます。

**Android 8.0 以上の ARM64 端末**に対応した縦画面のゲームです。ゲーム内の表示と会話は簡体字中国語です。公開版には BGM を収録していません。キャラクターモデルの元データは非公開です。

## Project files ・ プロジェクト

| Directory | Contents / 内容 |
| --- | --- |
| [Assets/Scripts](Assets/Scripts) · [Assets/Editor](Assets/Editor) | Gameplay, UI, editor tools and checks / ゲーム進行・操作画面・制作ツール・検証 |
| [Assets/PinkParkSeasons](Assets/PinkParkSeasons) · [Assets/Daily](Assets/Daily) | Park activities and household objects / 公園の遊具・日用品 |
| [Assets/Room](Assets/Room) · [Assets/Bedroom](Assets/Bedroom) · [Assets/Level](Assets/Level) · [Assets/Lake](Assets/Lake) | Rooms and scenery / 室内・湖畔の背景 |
| [Source](Source) · [tools](tools) | Model inputs, importers and Android build scripts / 素材・変換ツール・ビルドスクリプト |
| [Examples](Examples/WordPacks/WindowLetter.json) | A sample dialogue pack / 会話パックのサンプル |

**Building from source** requires the private character assets. The public checkout lets you inspect the code and work with the included environments and props. See the [build guide](docs/BUILD.md) and [model credits](CREDITS.md). Level 4 assets carry a **noncommercial** condition.

**ソースからのビルド** には非公開のキャラクター素材が必要です。公開ファイルでコードの確認や背景・小物の編集ができます。[ビルド手順](docs/BUILD.md) と [モデルの利用条件](CREDITS.md) をご覧ください。Level 4 の素材は**非営利利用限定**です。

**Administrator / 管理者** · [Charlotte (@huam54925-cpu)](https://github.com/huam54925-cpu) · [Contributors](https://github.com/huam54925-cpu/Sakurae-s-Home/graphs/contributors)
