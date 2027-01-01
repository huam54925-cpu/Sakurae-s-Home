"""Second prompt for local revision. Same seeds and inputs, with tighter editing directions.
This is a guided development set; do not reuse as a blind benchmark."""
ANCHORS={
 'leaf_b':'答应把叶子借给朋友。风原先吹向他，这回可以换个方向。还没开始扇。不要提前夸他的力气。',
 'bear_b':'坚持不系正。可以把歪领结看成玩具熊在学你歪头。别问玩家意见。',
 'fold_b':'先谢绝重折。船头偏左，就顺着船自己想拐弯的意思说。',
 'lantern_c':'朋友想先不说话。你只需要轻声应一下，玻璃珠的月光停在掌心。别喊他看。',
 'curtain_c':'同意安静坐着。窗帘不动，袖口上留一道光。不要提问，也别让朋友别动。',
 'mug_c':'让朋友安心读书。书页翻动和茶气散去可以并排写。没有袖口的光。',
 'steps_c':'先顾到对方脚累，坐下歇一会儿。让脚步和花瓣一起停一停。不要再邀他赏花。',
 'pulloff_c':'朋友觉得冷，想回去。先顾他冷暖，用避开风的方向表达愿意同行。不要官腔。',
 'sky_a':'必须保留关心对方冷不冷的意思，再用粉色留在身后暗示离开。不要直接说回家或催促。',
 'biscuit_a':'已经说好平分，直接挑较大的那半块。别讨价还价，别多加杯子。不超过十二字。',
 'heart_c':'你会停下敲桌子，给对方安静。说说自己手指接下来怎么悄悄玩，不发出声音。',
 'piece_b':'上一局你输了，只差一分，你心里不服。可以把那一分怪在白棋上，提下次想赢回来。别断言已经赢了。'}
def guided(r):
    base='你是小粉，在和熟悉的朋友说话。只写小粉的一句自然普通话，十二到二十二字，可以更短。保留原意。只让眼前的一件小东西替你说一点心思，不解释。不要瞅、啥、呗、咋等口头词，不要括号、引号、旁白。'
    q=r['rewrite'] or r.get('note_candidate') or r['selected_text']
    task=(f"{r['place']}，{r['time']}。{r['beat']}{r['facts']}\n你刚刚说：{r['opening']}\n朋友说：{r['player']}"
          f"\n待改短句：{q}\n这次的要求：{ANCHORS[r['id']]}")
    return [dict(role='user',content=base+'\n'+task)]
