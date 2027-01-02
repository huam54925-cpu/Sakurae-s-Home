# Gemma 4 E4B · 训练前检查

**数据可进入作者复核。当前 8 GB 设备不宜直接启动常规整模驻卡 QLoRA。** 本次只做数据、模板、参数形状和软件检查。优化器步数为 0，原权重、旧适配器和正式包均未改。训练显存尚无实测值。

## 语料

首轮 696 条中的 465 条旧候选和 49 条新候选共 514 条。沿用旧组号，核对训练区与评测区无交叉。额外排除内置示范、题意与留出题接近的组、开场或缺续句前文、同一输入多个答案，以及本轮标出的时序、世界与口吻风险。同组暂缓的条目不另分去评测。自动比对只检查文本相同和近似，不能排除全部语义相似。旧集的按钮仍注明是简略意图，不擅自补成作者原话。

| 结果 | 条数 |
|---|---:|
| 历史候选待确认 | 115 / 465 |
| 上轮 Gemma 待确认 | 34 / 49 |
| 本次暂缓 | 365 / 514 |
| 已授权 SFT、DPO | 0、0 |

149 条待确认快照跨 62 个组。[数量汇总](run/screen.json)已归档，原文和逐条判断仅保存在离线包的 `private/pending.jsonl` 和 `private/decisions.jsonl`。149 条只是候选，未为达到 150 条凑数。30 条回归题含 4 对改稿的原故事，始终隔离。第二册 100 句、对照 25 题和失败候选均未入表。149 条中有 33 条曾在本次提示中作为参考，不能再把这些提示上的成绩视为独立泛化。将来比较 C、D 组应另留未读新题。

## 做过的兼容性验证

- [模型与文件清单](https://huggingface.co/google/gemma-4-E4B-it/tree/main)对应 `google/gemma-4-E4B-it`。锁定版本 `4ecc2ba63bcac23ba4a767fc87025b1450f84c9c`。仅下载配置、分词器 JSON、分词器配置和对话模板四个文件，共约 32.2 MB。未下载 safetensors，未将 Ollama GGUF 当训练权重。四个文件摘要见[预检结果](run/preflight.json)。
- 本机默认 Python 3.13 和独立 Python 3.11 均缺少完整训练栈。只读使用现有应用环境的 Python 3.11.8、Transformers 5.5.4、Tokenizers 0.22.2、Accelerate 1.13.0、PyTorch 2.16.0+cpu。实测 CUDA 为 false，未装 PEFT 和 bitsandbytes。没给现有应用安装或升级包。硬件为 RTX 4060 Laptop，计算能力 8.9。[bitsandbytes 平台表](https://huggingface.co/docs/bitsandbytes/installation)包含相应 Windows 架构，本机还没有用 CUDA 实测 NF4 算子。
- 官方 GemmaTokenizer 和原生聊天模板处理 49 条上轮候选及 149 条待审快照，两表有重合。149 条总长 63～237 token，中位数 75。回复 6～21 token。按字符偏移只标记回复正文，其余标签置为 -100。逐条解码后核对正文相等。384 上限足以覆盖当前快照，尚未核对训练时的填充、反传和真实损失。
- 通过 [Gemma 4 文本模型结构](https://huggingface.co/docs/transformers/model_doc/gemma4)与[官方配置](https://huggingface.co/google/gemma-4-E4B-it/blob/main/config.json)，在 meta 设备实例化文本部分，不分配权重。实测有 42 个 q_proj 和 24 个 v_proj，后 18 层共享键值。仅对语言子网已有模块挂接时，rank 8 对应 2,269,184 个低秩参数。未加载适配器或验证实际注入。

## 为什么 8 GB 放不下常规做法

以本机 Transformers 版本的线性层转换规则，按 BF16 保留两张嵌入表，假设所有文本线性权重都能压到每参数理想 4 bit。这里去掉了视觉和音频塔。

| 项目 | 计算 | 显存约值 |
|---|---|---:|
| 常规词嵌入 | 262144 × 2560 × 2 字节 | 1.25 GiB |
| 各层输入嵌入 | 262144 × 42 × 256 × 2 字节 | 5.25 GiB |
| 线性权重 | 3,972,792,320 × 0.5 字节 | 1.85 GiB |
| 其余与以上合计 | 理想化常驻文本参数 | **8.351 GiB** |

本机整卡 8,188 MiB，理想权重已超出约 360 MiB。还缺量化尺度、激活、梯度、优化器和 CUDA 工作区。按额外 1.5～4 GiB 的规划余量，整卡常驻方案先按约 10～13 GiB 评估。若 [PEFT 的低比特准备过程](https://github.com/huggingface/peft/blob/main/src/peft/utils/other.py)将嵌入升为 FP32，仅嵌入就需 13 GiB。实际需核对版本、dtype 与分配峰值。缩短序列或降低 rank 无法消除当前常驻权重缺口。

**可行性优先测试**　后续在独立 CUDA 环境按[PEFT 量化指南](https://huggingface.co/docs/peft/developer_guides/quantization)核对 NF4、双重量化、冻结参数和文本层映射。优先测能否把冻结的逐层输入嵌入保留在 CPU，按 token 查表后只传当前小批所需向量。若这张表全程留在 CPU，理想设备常驻量才有机会降到约 3.10 GiB。需要定制查表路径并核对与原始前向的一致性，普通自动分配不能保证这一点。该路线未实现或实测，不能保证 8 GB 一定可训。

## 磁盘和后续实验

官方完整 safetensors 约 16 GB（约 14.9 GiB）。单份底模配独立 CUDA 环境、临时缓存及少量适配器检查点，建议预留 35～45 GiB，若缓存与工作副本分开再加约 15 GiB。本次检查 F 盘约 119 GiB 可用，E 盘约 31 GiB，内存约 32 GiB。没有创建大型副本。

[Gemma 试验配置](configs/gemma.json)保留 NF4、rank 8、alpha 16、dropout 0.05、学习率 5e-5、batch 1、累积 8、长度 384、梯度检查点、只监督回复。授权后先验证掩码、量化路径和显存，再跑 5 步，最多 10 步即停。首轮只判断能否稳定训练。后续用同一运行时与精度下的未挂载和挂载版本分别重跑 A/B/C/D，避免将 GGUF 与 NF4 后端差异记作微调收益。旧 GPT-OSS 只保留[独立配置](configs/gpt-oss.json)。
