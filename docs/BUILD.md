# Building 1.5.0 ・ ビルド手順

## English

For play, use the **Android APK** on [Releases](https://github.com/huam54925-cpu/Sakurae-s-Home/releases). The public source archive contains the project scripts, editor tools and redistributable asset data. The full player needs private models and the corresponding Unity metadata. A fresh public checkout alone cannot build the character scene.

1. Use **Unity 6000.6.0f1** with Android Build Support, OpenJDK, Android SDK and NDK. The project pins URP 17.6.0 and includes UniGLTF / UniVRM 0.131.5 and lilToon 2.4.1.
2. To explore public content, open the root folder in Unity Hub. Inspect the park prefab under `Assets/PinkParkSeasons/Resources` or the models in `Assets/Daily`. Missing character references in the main scene are expected. Avoid saving the main scene with missing references.
3. For an authorized full build, use a separate local working copy and restore the files listed in [private-assets.txt](../tools/private-assets.txt), preserving paths and matching `.meta` files before opening Unity. The list contains filenames only. Keep these files out of version control.
4. Switch to Android. Let shader and model imports finish. The entry scene is `Assets/Scenes/PinkCompanionMain.unity`. Run **Tools → PinkCompanion → Build APK** or use PowerShell from the project root.

```powershell
./tools/BuildAndroid.ps1 -Editor "C:\Program Files\Unity\Hub\Editor\6000.6.0f1\Editor\Unity.exe"
```

The output is `Builds/PinkCompanion-1.5.0.apk`. The build script uses IL2CPP, ARM64, portrait orientation, API 26 minimum, application ID `com.pinkcompanion.sunroom` and version code 18. Production credentials are not included. Local builds may have different signatures. The public scene has an empty background music list. The original offline asset conversion helpers are optional and may require local Blender inputs.

## 日本語

遊ぶ場合は [Releases](https://github.com/huam54925-cpu/Sakurae-s-Home/releases) の **Android 用 APK** をお使いください。公開版のソースにはゲームのコード、エディター用ツール、公開可能な背景や小物が入っています。キャラクターの元データは含まれていないため、公開ファイルだけではメインシーンを完全な状態でビルドできません。

1. Unity **6000.6.0f1** と Android Build Support、OpenJDK、Android SDK・NDK を用意します。
2. Unity Hub でルートフォルダーを開くと、公園のプレハブや日用品のモデルを確認できます。キャラクターが未設定のままメインシーンを上書きしないでください。
3. 非公開素材の利用権限がある場合は、専用の作業コピーに [一覧](../tools/private-assets.txt) の素材と対応する `.meta` ファイルを元のパスで配置します。これらのファイルはコミットしないでください。
4. Android に切り替えてインポートが完了したら、**Tools → PinkCompanion → Build APK** または上記の PowerShell コマンドを実行します。出力先は `Builds/PinkCompanion-1.5.0.apk` です。

公開版の BGM リストは空です。署名用の秘密鍵は同梱されていません。
