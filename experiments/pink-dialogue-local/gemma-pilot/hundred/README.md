# 百句增量计划

使用 Python 3.10 或更新版，在本目录离线运行。仅依赖标准库及上级目录的 `pilot.json`、`reviews.jsonl` 和 `pink-gemma-1.0.1.json`。不会调用模型、更新权重或导入游戏。

## 复核首批

```sh
python hundred.py
python hundred.py --restore first-100.json
```

第一条在内存还原，第二条另存。程序去除后加的 biscuit、heart，按试读选择和模型原稿回退 sky_a，逐句核对 25 个开场和 75 句回复。已与原 1.0.0 游戏包逐字节比对。成功应显示 `25 x 4 = 100`，SHA256 为 `2d7d996e8f7902439d34920a08e5df28c847ccd50c28b3e9ac37940c3c9b00f6`。这 100 句来自首轮筛选，首轮共生成 250 条。

## 规划下一批

`new.json` 为 UTF-8 数组，放入 25 篇独立情境。以下仅示意其中一项。opening 写开场意图，三个平行分支依数组顺序对应 a、b、c。

```json
{
  "id":"new_shell",
  "facts":"书桌上放着一枚空贝壳，小粉刚把它贴到耳边。",
  "opening":"让玩家猜刚才听见了什么",
  "branches":[
    {"button":"像风吗","player":"听着像窗外的风吗？","intent":"说说声音有什么不同"},
    {"button":"我能听听吗","player":"我也想听一下。","intent":"答应把贝壳借给对方"},
    {"button":"等我写完","player":"我想先把这行字写完。","intent":"等对方写完再分享"}
  ]
}
```

```sh
python hundred.py --plan new.json --out plan.jsonl
python hundred.py --plan new.json --done done.jsonl --out pending.jsonl
```

验收时第一份应有 100 行，单篇四个任务各有稳定 key 和 seed。先处理 opening，三个回复共用该开场，不能串用前一个分支的回复。`{{opening}}` 需要本篇真实开场才能替换。可先把已完成的开场写入断点，再执行第二条命令。

断点文件只放同批完成记录，每行含原任务的 `key`、`input_hash` 与非空 `output`。摘要绑定任务模板和开场意图，填入开场后保持不变。每篇只保留一个固定开场，换稿需清理该篇断点。仅完成 25 个开场时，第二份应有 75 行，已填入各自开场。全部完成时输出为空。不同内容不会覆盖已有文件。

编号限小写字母开头的 1 至 40 个小写字母、数字或下划线，gs01_ 保留。脚本拦截本批和历史试读集中重复编号或规范化后完全相同的 facts，要求三按钮各不超过八字、互异，玩家发言互异。未检查语义近似和跨新批次重复，请为每批分配独立编号。计划仅表达待办，尚未生成或评审新一百句。

