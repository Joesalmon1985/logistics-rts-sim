import json, sys, collections, re
# usage: ss.py file.speedscope.json [top] [focus-substring]
d = json.load(open(sys.argv[1], encoding='utf-8'))
top = int(sys.argv[2]) if len(sys.argv) > 2 else 40
focus = sys.argv[3] if len(sys.argv) > 3 else None
frames = [f['name'] for f in d['shared']['frames']]
p = max(d['profiles'], key=lambda p: len(p.get('events', [])))
self_ = collections.Counter(); incl = collections.Counter()
stack = []; onstack = collections.Counter(); last = None; tot = 0.0
for ev in p['events']:
    t = ev['at']
    if last is not None and stack:
        dt = t - last
        use = True
        if focus:
            use = any(focus in frames[f] for f in stack)
        if use:
            tot += dt
            k = len(stack) - 1
            while k > 0 and frames[stack[k]] in ('CPU_TIME', 'UNMANAGED_CODE_TIME'): k -= 1
            self_[frames[stack[k]] + ('' if k == len(stack) - 1 else ' [' + frames[stack[-1]] + ']')] += dt
            for f in onstack:
                if onstack[f] > 0: incl[frames[f]] += dt
    last = t
    if ev['type'] == 'O':
        stack.append(ev['frame']); onstack[ev['frame']] += 1
    else:
        f = stack.pop(); onstack[f] -= 1
def short(n):
    n = re.sub(r'\(.*\)', '()', n)
    return n if len(n) < 150 else n[:147] + '...'
print('thread', p['name'], 'total ms', round(tot, 1), 'focus', focus)
print('== exclusive (self)')
for n, w in self_.most_common(top): print('%6.2f%%  %s' % (100 * w / tot, short(n)))
print('== inclusive')
for n, w in incl.most_common(top + 25): print('%6.2f%%  %s' % (100 * w / tot, short(n)))
