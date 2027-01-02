# 小粉对白 · 本地生成小样

**第四册已审阅**　[今天听我的 · 导入与五个分包](phase4/README.md) · [审后全文与逐句状态](phase4/author/READING.md) · [500 句游戏整包 0.1.1](phase4/author/phase4.json)

**第三册已抽检**　[第三阶段概览](phase3/README.md) · [审后全文与逐句状态](phase3/author/READING.md) · [500 句独立游戏包](phase3/author/phase3.json) · [质量与性能](phase3/REPORT.md)

**第二册已试读**　[第二阶段概览](phase2/README.md) · [作者选定的 100 句](phase2/author/selected.json) · [换稿与对照投票](phase2/author/README.md) · [问题与处理](phase2/ISSUES.md) · [8 GB 微调预检](phase2/PREFLIGHT.md)

**第一册**　[Gemma 本地生成、作者改稿与训练准备](gemma-pilot/README.md) · [12 题润色实录](gemma-pilot/POLISH.md) · [游戏对话包 1.0.1](gemma-pilot/pink-gemma-1.0.1.json)

## 早期双模型试验


**要复核这次实验，先看[逐题原稿与初筛](逐题初筛.md)。** 其中包含失败样本、当时的玩家按钮、补充的情境和三种方案的全部候选。也可以直接用 [review.py](review.py) 在离线环境重算，无需显卡或模型。

本轮只测分支接话，没有新增训练、云端代写候选或正式发包。Codex 负责整理题目、补充事实和示例、初筛与统计。作者尚未验收这些原稿。实验目录独立于 Unity 的 `Assets`。

## 结果怎样读

从《灯还亮着》选择六类题材，每类两篇，每篇三个分支。共 36 个分支，每种方案每题三稿。下表按题计数，同题多条可用只计一次。最后一列要求同一篇的三个分支都能分别选出一句。

| 生成方式 | 首稿可用 | 前两稿至少一条可用 | 三稿至少一条可用 | 全部分支可用的篇数 |
|---|---:|---:|---:|---:|
| 历史 20B + 输出层 LoRA | 3/36 | 4/36 | 5/36 | 0/12 |
| A · Gemma 4 E4B，单条剧本提示 | 3/36 | 6/36 | 7/36 | 0/12 |
| B · Gemma 4 E4B，多轮对话示例 | 11/36 | 23/36 | 25/36 | 3/12 |

- **候选和选择要分开看。** B 组 108 句里 106 句符合格式，35 句被 Codex 判为原句可用。看完三稿可以覆盖 25 题，单取首条格式合格的回复只能覆盖 11 题。25/36 不能当成自动采用率。
- **两稿的效果受顺序影响。** B 组按第一、二稿计为 23 题，第一、三稿为 18 题，第二、三稿为 19 题。这组数据适合提出“先生成两稿，再给疑难题补抽”的假设。
- **角色归属值得单独检查。** `mm076_c` 的玩家按钮为「现在贴膜熟练了」。只在背景里说明谁被夸，三稿仍把角色认反。恢复原背景，只给模型看「小粉，你现在贴膜熟练了。」，三次都能从被夸者角度接话。具体反例见[复测原文](逐题初筛.md)。游戏按钮保持原样。
- **适用范围有限。** 题目经过挑选，同一篇的分支相关。Gemma 两组使用相同种子、采样设置和两段初集示例，但语气、消息结构和长度要求一起变化。20B 还使用了不同的提示、量化权重、语法限制和适配器。这里比较整套生成方法，无法把收益单独归因于模型大小或 LoRA。未评估新开场、跨篇连续剧情或长期记忆。

## 记录与计数

| 记录 | 位置 | 用途 |
|---|---|---|
| 36 个主测分支和独立停电题 | [cases.jsonl](cases.jsonl) · [examples.json](examples.json) | 题目、首种子和两条少样本示例 |
| 旧 20B | [results/oss36](results/oss36) | 36 条既有首稿、两次各 36 条补抽、1 条旧停电复测，含原始输入和参数 |
| Gemma A、B | [results/cpu37](results/cpu37) · [results/chat37](results/chat37) | 每组 37 题 × 3 稿，含设置、逐条耗时和原文 |
| 已知错题 | [clarify.jsonl](clarify.jsonl) · [results/intent3](results/intent3) | 只补充背景，3 题 × 3 稿 |
| 贴膜题 | [subject.jsonl](subject.jsonl) · [results/subject1](results/subject1) | 只改模型读到的玩家发言，1 题 × 3 稿 |
| 初筛与复算 | [marks.txt](marks.txt) · [marks20.txt](marks20.txt) · [review.json](review.json) · [metrics.json](metrics.json) | 初筛码、逐句标签、各阶段分母和失败编号 |
| 历史基线 | [baseline/history.jsonl](baseline/history.jsonl) · [baseline/provenance.json](baseline/provenance.json) · [baseline/metrics.json](baseline/metrics.json) | 120 条历史审校的统计字段、旧包来源及已完成的训练曲线 |

主测共 **324 条**。停电题另含 7 条，已知错题另含 12 条，共 343 条可检查回复。后两类不计入上表。原始响应按批次合并为 JSONL，保留种子、采样记录和耗时。硬件采样文件按原会话保存。启动日志中的本机路径和临时端口未收录。

历史记录里 120 条有 13 条逐字入包。本次选中的 36 条旧首稿曾有 5 条入包，同一标准下重评有 3 条可用。历史字段 `revised` 只表明入包文本和原稿不同，不能据此判定改写幅度或写作先后。首批候选按题打乱来源后初筛，调试时已见过部分原稿。20B 追加稿单独复核。每句仅记录一个主要问题，初筛标签不能代替用户反馈。

## 离线复核

进入本目录，使用 Python 3.10 或更新版本。以下命令只读，使用标准库，不启动模型。

```sh
python -I -B -X utf8 review.py
python -I -B -X utf8 review.py --show 1 6
python -I -B -X utf8 review.py --more 1 6
```

第一条从原始候选、初筛码、历史统计字段和显存 CSV 重算，然后与已提交的指标、逐句标签和 Markdown 逐项核对。`--show` 重建最初的乱序列表，`--more` 展示 20B 的两条补抽。只有显式使用 `--write` 才会重写三份汇总文件。

有 Python 的 `requests` 包时，可额外执行以下两项离线校验。它们核对 234 次 Gemma 请求的输入、输出摘要，以及 20B 任务、采样和适配器，无需下载底模。

```sh
python -B -X utf8 verify_prompts.py
python -B -X utf8 resample20.py --check
```

## 模型与运行环境

- Windows x64，i7-14650HX，32 GiB 内存，RTX 4060 Laptop 8 GB。Python 3.13.4，Ollama 随附的 llama-server 0.3.0-dev，构建提交 `0f3a71be1`。
- Gemma 使用 `gemma4:e4b-it-q4_K_M` 文本权重，6 个 CPU 线程，单路，1024 上下文。B 组含加载 192.8 秒生成 111 条，374 次整卡显存采样均为 0 MiB。A 组同样 111 条用时 240.5 秒。
- 旧模型使用 `gpt-oss-20b-abliterated:Q4_K_M` 和 [pink-head.gguf](baseline/pink-head.gguf)。适配器只改输出层，rank 8、alpha 8，生成强度 0.12。6 层 GPU，2 路并发。此次 72 条补抽含加载 208.3 秒，整卡采样最高 4,205 MiB。历史首稿的运行时间不在此次计时内。
- 每个 CSV 来自约 500 毫秒一次的 `nvidia-smi` 采样，按顺序为本机时间、整卡已用 MiB、整卡剩余 MiB、GPU 利用率。利用率列偶有未知值。显存统计只用第二列。采样值可能漏掉瞬时峰值。

| 权重 | SHA-256 |
|---|---|
| Gemma 4 E4B 模型层 | `370c2879f17648d337b0ab4e208fdce348e24d1060064e93d7645daafd56d39c` |
| 20B 模型层 | `67cbe975b6d742aa022cde70e571ee1e6dd24966d8171a4c5599492d43ee16f3` |
| 小粉输出层适配器 | `c21e94ea843f516af28c98cf469d2a7346f45a1a2ea32642452d978c793be386` |

仓库附带项目的 3.1 MiB LoRA 文件。两个完整底模按 Ollama 模型层摘要标识，复算统计无需它们。若重新推理，请准备匹配的本地模型和相应运行环境。脚本不会拉取模型、启动训练或调用云端生成服务。

## 可选的重新推理

以下命令会使用本机算力。推理脚本需要 `requests`、匹配的 `llama-server` 和 Ollama 模型目录。用环境变量 `PINK_LLAMA` 指定可执行文件，用 `PINK_OLLAMA_MODELS` 指定包含 `manifests` 与 `blobs` 的目录。默认分别从 PATH 和 `OLLAMA_MODELS` 或用户目录下的 `.ollama/models` 查找。新结果写入被 Git 忽略的 `reruns/`，避免改动已记录的实验。

```sh
python -B -X utf8 draft.py --run test_one --style chat --n 1 --limit 1
python -B -X utf8 draft.py --run script_replay --style script --n 3
python -B -X utf8 draft.py --run chat_replay --style chat --n 3
python -B -X utf8 draft.py --run intent_replay --style chat --jobs clarify.jsonl --n 3
python -B -X utf8 draft.py --run subject_replay --style chat --jobs subject.jsonl --n 3
```

历史 20B 的两轮补抽用 `python -B -X utf8 resample20.py`。该脚本按原 Windows 和 NVIDIA 设置检查余量。相同种子跨硬件、运行时或批次可能得到不同文本。新输出应另行审阅，不能直接套用旧评分。

## 给下一位复核者

最值得继续验证的两个问题是，能否在从未见过的新场景里维持多轮提示的优势，以及能否用低成本筛选找出可用稿。建议按整篇或整条故事分组留出，单列首稿、固定选择器、人工审读可选上限和整篇通过率。可先从 `metrics.json` 的 `all_fail_ids` 定位典型错因，把这些题留作调试集。
