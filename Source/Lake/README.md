# 樱花湖畔

依据 EdwinRC 的 Low Poly Lake Scene 制作。原始 GLB 中含作者、出处、CC BY 4.0 许可及原始顶点、法线与调色板。署名随包保存在 `Assets/StreamingAssets/LakeCredits.txt`。同名 ZIP 含另一层 RAR 及调色板，USDZ 含 USDC 与 JPEG。此处直接读取 GLB。

## 重建和验证

默认从本机下载目录读取，亦可显式指定同一版本的 GLB。依赖 Python 3、NumPy、Pillow。在工程根目录运行以下命令。

```powershell
python tools/prepare_lake.py "$HOME/Downloads/low_poly_lake_scene.glb"
python tools/prepare_lake_validate.py
```

`Shore.bin` 已包含 Unity 导入所需的全部几何与颜色。第一次重新生成主场景时，`LakeImport.Build()` 会在 `Assets/Lake/` 下创建 8 个网格和 4 个材质，原文件只在离线重新烘焙时需要。

## 坐标和范围

在 Unity 中 Y 轴竖直向上，单位为米，原点位于木平台中央。镜头默认从 +Z 向 -Z 看湖。地面约为 Y=0，水面约为 Y=-1.568。木屋、长椅、树木与山坡在平台后方。

| 位置 | X | Z |
| --- | --- | --- |
| 木平台净空范围 | ±2.64 | -1.70 至 1.72 |
| 湖心栈桥净空范围 | ±0.54 | -6.70 至 -1.50 |
| 推荐观景点 | 0 | -5.86 |

以上净空只覆盖原场景。新加家具需要在导航中留出碰撞边界。独立校验脚本按 2 厘米间距检测 59,330 个支撑点，并排查附近障碍物顶点。未模拟人物骨骼、额外家具或镜头运动。

保留木屋、鹿、乌鸦、鸭子、树、船和岸边。拓宽前部木平台、抬高并补齐栈桥，移除水底剖面与被遮蔽的水草和鱼。动态水波、鸭群浮动、渐变天空、远山和暮粉配色由独立湖景材质与离线几何提供。共计 94,588 个三角面。
