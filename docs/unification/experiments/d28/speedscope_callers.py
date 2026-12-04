import json, sys, collections, re
d = json.load(open(sys.argv[1], encoding='utf-8'))
frames = [f['name'] for f in d['shared']['frames']]
targets = sys.argv[2].split('|')
p = max(d['profiles'], key=lambda p: len(p.get('events', [])))
stack = []; last = None; c = {t: collections.Counter() for t in targets}; tot = 0
for ev in p['events']:
    t = ev['at']
    if last is not None and stack:
        dt = t - last; tot += dt
        names = [frames[f] for f in stack]
        for tg in targets:
            for i, n in enumerate(names):
                if tg in n:
                    j = i - 1
                    while j >= 0 and ('System.' in names[j] and 'God' not in names[j]): j -= 1
                    c[tg][re.sub(r'\(.*\)', '()', names[j]) if j >= 0 else '?'] += dt
                    break
    last = t
    if ev['type'] == 'O': stack.append(ev['frame'])
    else: stack.pop()
for tg in targets:
    print('==', tg)
    for n, w in c[tg].most_common(8): print('%6.2f%% %s' % (100 * w / tot, n))
