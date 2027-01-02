"""Render the local evidence sheets from validated records. No text generation."""
from design import *
WATCH={
'pocket':'开场略长，检查“专门用来藏什么”的句尾是否绕。',
'bell':'铃舌仍按住。B 的“酝酿一场梦”偏书面，请比较另一稿。',
'slipper':'最初三稿都把拖鞋归给玩家，补抽后改回小粉。',
'mirror':'A 的“斟酌了半天”略正式，是否像平时说话。',
'linen':'睡衣由小粉移开，留意 A 里的“侦探”是否像在哄孩子。',
'wake':'只散开水里那朵云。B 的“碎成一堆”略重。',
'plank':'A 才揭晓第五块，B 只给颜色提示。',
'arc':'C 原稿等对方回来，补抽后换成稍后追上。',
'peach':'C 排除了邀坐的环境卡，先关心冷暖再答应回去。',
'parasol':'C 的“把伞也种开了”保留作想象力试读，留意是否生硬。',
'frame':'A 准备挪步，尚未看到移动后的结果。鸟居只作取景。',
'spinner':'C 的第一稿语病明显，初选改用第二稿。',
'scent':'右手正确。A、B 答案不能交换。',
'fog':'右边还少两根，A 由小粉自己画。开场疑问语气配句号，待作者定。',
'cocoa':'勺子没动也没被放下。B 两个“着”有点绕。',
'flash':'室内灯没亮，兔耳是小粉的手指。怕黑时没有引入旁人。',
'sip':'A 表明愿意关小窗，玩家已经说冷，追问略重复。',
'dice':'A 记得两次，C 是押下一掷。开场对骰子说话可能被读成怪对方。',
'cups':'扣子在中间。A 猜对，B 猜错。两稿都曾回避具体位置。',
'tower':'塔已搭六层。C 两次首抽都没有答数目，补抽后才直答。',
'wink':'小粉先眨眼。承认输、想重赛和允许休息分开处理。',
'notch':'长痕小粉刻，短痕玩家刻。A 第二稿说反，未选。',
'seat':'留位尚未坐下。朋友想睡时让对话结束。',
'reverse':'首稿对照都没讲清反光。C 补抽交代了反光，但“折腾出来”仍需复核。',
'marble':'纽扣由朋友送给小粉。拒绝归还仅表达珍惜。'}
def table_cell(s):return str(s).replace('|','｜').replace('\n',' ')
def write(name,body):
    (RUN/name).write_bytes(('\n'.join(line.rstrip() for line in body)+'\n').encode())
def main():
    s=read(RUN/'metrics.json');scenes=read(RUN/'review.json')['stories']
    need(set(WATCH)=={x['id'] for x in scenes},'review notes')
    review=['# 小粉第二册 · 逐篇检查','',
      '25 篇各有一个开场和三个独立回复，按 5 / 4 / 4 / 4 / 4 / 4 分布。编辑初选均来自 B 组。100 句逐字对应本地原稿，未发现整句重复或与上轮 102 条选稿完全相同的句子。针对社区办事、第三人、旁白和标签的规则未命中所选文本。题目预先限定两人独处，结论只适用于这 100 句。','',
      '99 句在 24 字以内，枕套开场略长，计入标点。34 句的句末标点前仍是“呀、呢、啦”之一。重复口气、用夸奖代替答案和用推测回答数量，是下一批适合继续查的地方。保留较弱初选供试读，没有让代理改写成品。','',
      '以下事实用小粉的视角写，“你”指小粉。玩家发言和小粉台词按各自说话人的视角阅读。']
    for i,x in enumerate(scenes,1):
        op=x['slots'][0]
        review+=['',f"## {i:02d}　{x['title']}",'',f"{x['place']} · {x['time']}。{x['beat']}。{x['facts']} {x['want']} "+(x['memory'] or ''),'',
         f"**小粉开场**　{op['text']}　"+chr(96)+op['pick']+chr(96),'',
         '| 按钮 | 玩家原话 | 小粉初选 | 原稿编号 |','|---|---|---|---|']
        for br,r in zip(x['branches'],x['slots'][1:]):
            review.append('| '+' | '.join(map(table_cell,[br['label'],br['player'],r['text'],r['pick']]))+' |')
        review+=['','**复核**　'+WATCH[x['id']]]
    write('scene-check.md',review)
    compare=['# 第二册 · 检索对照与运行记录','',
    '先完成盲选再看下表。每篇事先按 A、B、C 三个按钮轮换取一题。两边都使用同一原始 Gemma、同一选定开场、玩家发言、意图、题内事实、种子与采样。只评首稿，补抽与作者试读均不计入。A 固定使用初集两例。B 动态选择两例，符合条件时加一张环境卡。开场本身已用 B 方案，两组共用，因此只评续句时多加检索的差异。','',
    '| 每组 25 题 | 原句可留 | 轻改 | 重写 | 请求中位秒 | 平均输入 token |','|---|---:|---:|---:|---:|---:|']
    for arm in 'AB':
        g=s['control_grades'][arm];t=s['control_timing'][arm]
        compare.append(f"| {arm} | {g['2']} | {g['1']} | {g['0']} | {t['request_median_s']} | {t['prompt_tokens_mean']} |")
    compare+=['','AI 编辑先读打乱左右的匿名回答，再揭晓组别。2 分表示可原句保留，1 分需要轻改，0 分需重写。按等级每题比较，B 高 10 题，A 高 3 题，另 12 题持平。严格看原句可留为 56% 与 36%。这是单名 AI 编辑对 25 题的初筛，未收取本轮作者偏好。样本少且对照同时调整了示例和环境线索，不能单独归因于环境卡。C、D 未运行。','',
    '蓝纽扣一题 B 说清了谁送给谁，A 漏答。枕套一题 A 给出具体的小画，B 的笑声印记过虚。反光一题两边首稿都失败。即便有检索，仍要查动作归属、数量、愿望和物件是否在场。','',
    '| 分支 | A 固定示例 | 分 | B 检索 | 分 | 匿名点评（按先前左右顺序） |','|---|---|---:|---|---:|---|']
    for r in read(RUN/'graded.json'):
        order='左 A / 右 B' if r['left'].endswith('_A1') else '左 B / 右 A'
        compare.append('| '+' | '.join(map(table_cell,[r['id'],r['fixed'],r['A'],r['retrieved'],r['B'],order+'。'+r['note']]))+' |')
    compare+=['','## 检索范围','',
    f"302 次 B 组请求中，{s['card_requests']} 次带环境观察，{s['no_card']} 次没有强行补景。35 条可用示例里实际覆盖 {s['active_examples']} 条。21 次 B 组调用使用本篇提及的过去，另两次 A 组对应题使用完全相同的题面前提。不存在跨篇记忆检索。","",
    '## 运行成本','',
    '本机 i7-14650HX、32 GiB 内存、RTX 4060 Laptop 8 GB，llama-server 单槽、6 线程、请求卸载 99 层、上下文 1024。Gemma 4 E4B IT Q4_K_M 无适配器。温度 0.72，top_p 0.91，top_k 45，min_p 0.04，重复惩罚 1.03，最多 64 个生成 token。','',
    '| 阶段 | 请求 | 加载秒 | 请求合计秒 | 本次运行秒 | 整卡峰值 MiB |','|---|---:|---:|---:|---:|---:|']
    for label,row in zip(['开场','开场补抽','分支与对照','定向补抽','难题补抽'],s['sessions'],strict=True):
        compare.append(f"| {label} | {row['done']} | {row['load_s']:.3f} | {row['request_s']:.3f} | {row['total_s']:.3f} | {row['peak_mib']} |")
    compare+=['',f"共 {s['generated']} 次本地调用。请求合计 {s['request_s']:.3f} 秒，含 5 次加载与进程收尾累计 {s['total_s']:.3f} 秒。未计题面编写、完整文件校验、人工或代理审稿及各批等待。请求时间包含本地通信与推理，启用了提示缓存。任务顺序和缓存命中会影响速度。",'',
    f"每约 0.5 秒采样。CPU 全机平均 {s['cpu_pct']['average']}%，最高 {s['cpu_pct']['peak']}%，共 {s['cpu_pct']['samples']} 次。GPU 整卡平均 {s['gpu_pct']['average']}%，最高 {s['gpu_pct']['peak']}%，共 {s['gpu_pct']['samples']} 次。整卡已用显存峰值 {s['gpu_mib']['peak']} MiB，服务进程驻留内存采样峰值 {s['server_rss_mib']['peak']} MiB。含加载和其他同时运行的任务，短暂峰值可能漏采。不能外推到训练显存。"]
    write('comparison.md',compare)
    q=['# 训练候选 · 仅供作者核对','','共 149 条。旧按钮按原始意图保留，暂未授权任何一条训练或检索。来源与本批 100 句分开。','']
    for i,r in enumerate(lines(ROOT/'private/pending.jsonl'),1):
        user,answer=r['messages']
        q+=['### '+str(i)+'　'+r['group_id']+'　'+r['id'],'']
        if r['source']=='pilot':
            o=json.loads(user['content'].splitlines()[-1])
            q+=[o['place']+' · '+o['time']+'。'+o['facts'], '', '小粉　'+o['opening'],'','玩家　'+o['player']]
        else:q+=[user['content'].replace('\n','  \n')]
        q+=['','**待核**　'+answer['content'],'']
    (ROOT/'private/review.md').write_bytes(('\n'.join(q)+'\n').encode())
if __name__=='__main__':main()
