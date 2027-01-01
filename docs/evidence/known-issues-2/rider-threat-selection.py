"""Whom a seated rider threatens at the first swing of each of their ordered sword attacks, from the stored results of game runs.

    python rider-threat-selection.py <folder that holds one folder per run> <output .tsv>

Reads runtime-game-result.json of every run, never writes there. Prints the counts; the .tsv holds one line per counted order.
The counting unit is one order: the first swing with a thrown die, bound to rider, target and command. Everything left out is counted by its reason.
"""
import collections, hashlib, json, math, os, sys

SIZES = ['Fine', 'Diminutive', 'Tiny', 'Small', 'Medium', 'Large', 'Huge', 'Gargantuan', 'Colossal']
SWORD, LARGE = 0.6096, 1.8288   # the game's reach of a longsword between two bodies, for riders up to Medium and for Large ones
GROWS = 1 / 0.66    # the game draws a body, and measures it, this much larger for each size above the one at which it was recorded


def plans(node):
    if isinstance(node, dict):
        if isinstance(node.get('events'), list) and 'steps' in node and 'units' in node:
            yield node
        else:
            for child in node.values():
                yield from plans(child)
    elif isinstance(node, list):
        for child in node:
            yield from plans(child)


def sizes_over_time(plan):
    seen = collections.defaultdict(list)

    def visit(node):
        if isinstance(node, dict):
            if 'unit' in node and 'size' in node and 'f' in node:
                seen[node['unit']].append((node['f'], node['size']))
            for child in node.values():
                visit(child)
        elif isinstance(node, list):
            for child in node:
                visit(child)
    visit(plan['steps']); visit(plan.get('finish'))
    for states in seen.values():
        states.sort()
    return seen


def orders(plan, left):
    units, seen = plan['units'], sizes_over_time(plan)

    def now(unit, frame):
        size = units.get(unit, {}).get('size')
        for at, value in seen.get(unit, []):
            if at <= frame:
                size = value
        return size

    def body(unit, frame):
        bound = units.get(unit, {})
        if bound.get('body') is None or bound.get('size') not in SIZES or now(unit, frame) not in SIZES:
            return None
        return bound['body'] * GROWS ** (SIZES.index(now(unit, frame)) - SIZES.index(bound['size']))

    rolls = {event['id']: event for event in plan['events'] if event['k'] == 'roll'}
    steps = {step['id']: step for step in plan['steps']}
    counted = set()
    for event in plan['events']:
        if event.get('k') != 'attack' or 'threats' not in event or 'standing' not in event:
            continue
        rider, target, places = event['by'], event['to'], event['standing']
        if rider is None or rider.endswith('Mount'):
            continue
        mount = rider + 'Mount'
        if rider not in places or mount not in places or target not in places:
            left['no mount or no place recorded'] += 1; continue
        r, m, t = places[rider], places[mount], places[target]
        if math.hypot(r[0] - m[0], r[1] - m[1]) > 0.9:
            left['rider on foot'] += 1; continue
        if event['opportunity']:
            left['a reaction, no order'] += 1; continue
        if event.get('category') != 'Longsword':
            left['not the longsword'] += 1; continue
        roll = rolls.get(event.get('roll'))
        if roll is None or not roll.get('d20') or roll['by'] != rider or roll['to'] != target:
            left['no thrown die of this rider at this target'] += 1; continue
        if event.get('order') is None:
            left['no command recorded'] += 1; continue
        if event['order'] in counted:
            left['a later swing of an order already counted'] += 1; continue
        counted.add(event['order'])
        result = steps.get(event['step'], {}).get('result') or {}
        swings = [other for other in plan['events'] if other.get('k') == 'attack' and other.get('by') == mount and other['step'] == event['step']
                  and other['charge'] and not other['opportunity']]
        pounce = '-'
        if event['charge']:
            # Recorded by the run itself since 0.3.7. Before, and where it is missing: one natural attack of the animal is no Pounce.
            pounce = {True: 'yes', False: 'no'}.get(result.get('mountPounce')) or ('no' if len(swings) <= 1 else 'several swings')
        gap = math.hypot(r[0] - t[0], r[1] - t[1])
        bodies = [body(unit, event['f']) for unit in (rider, mount, target)]
        rule = None if bodies[0] is None or bodies[2] is None else gap < bodies[0] + bodies[2] + (LARGE if now(rider, event['f']) == 'Large' else SWORD)
        yield dict(step=event['step'], order=event['order'], frame=event['f'], kind='charge' if event['charge'] else 'attack', pounce=pounce, swings=len(swings),
                   animal=units.get(mount, {}).get('blueprint', '?').split(':')[0].replace('AnimalCompanionUnit', ''),
                   sizes=[now(unit, event['f']) for unit in (rider, mount, target)], bound=[units.get(unit, {}).get('size') for unit in (rider, mount, target)],
                   bodies=bodies, gap=gap, mountgap=math.hypot(m[0] - t[0], m[1] - t[1]), threat=rider in event['threats'], rule=rule)


def main(root, target):
    left, rows, runs = collections.Counter(), [], {}
    for name in sorted(os.listdir(root)):
        path = os.path.join(root, name, 'runtime-game-result.json')
        if not os.path.isfile(path):
            continue
        data = open(path, 'rb').read()
        if b'"threats"' not in data:
            continue
        result = json.loads(data.decode('utf-8-sig'))
        runs[name] = dict(version=result['productVersion'], commit=result['commit'], dll=result['dllSha256'], status=result['status'], sha=hashlib.sha256(data).hexdigest())
        for plan in plans(result):
            for row in orders(plan, left):
                row['run'] = name; rows.append(row)
    total = len(rows)
    for row in rows:
        row['why'] = ('the run failed' if runs[row['run']]['status'] != 'PASS' else 'a Pounce' if row['pounce'] not in ('-', 'no') else '')
    chosen = [row for row in rows if not row['why']]
    print('Runs with a strike record: %d; with a counted order: %d' % (len(runs), len({row['run'] for row in rows})))
    print('Left out, swings: ' + '; '.join('%s %d' % pair for pair in sorted(left.items())))
    print('Orders: %d. Left out, orders: %s. Counted: %d' % (total, '; '.join('%s %d' % pair for pair in sorted(collections.Counter(row['why'] for row in rows if row['why']).items())), len(chosen)))

    def table(title, part):
        print('\n' + title); print('%-10s %-7s | charges: threatens / not | attacks: threatens / not' % ('animal', 'size'))
        cells = collections.Counter((row['animal'], row['sizes'][1], row['kind'], row['threat']) for row in part)
        for animal, size in sorted({key[:2] for key in cells}):
            print('%-10s %-7s | %8d / %-14d | %8d / %d' % (animal, size, *(cells[animal, size, kind, threat] for kind in ('charge', 'attack') for threat in (True, False))))
        every = collections.Counter((row['kind'], row['threat']) for row in part)
        print('%-18s | %8d / %-14d | %8d / %d' % ('all', *(every[kind, threat] for kind in ('charge', 'attack') for threat in (True, False))))
    since = lambda row: tuple(map(int, runs[row['run']]['version'].split('.')[:3])) >= (0, 3, 4)
    table('Current: 0.3.4 and later', [row for row in chosen if since(row)])
    table('Historic: before 0.3.4', [row for row in chosen if not since(row)])
    known = [row for row in chosen if row['rule'] is not None]
    wrong = [row for row in known if row['rule'] != row['threat']]
    print('\nThe rule with the bodies of that moment: %d of %d as recorded; %d without recorded bodies' % (len(known) - len(wrong), len(known), len(chosen) - len(known)))
    for row in wrong:
        print('  differs: %s %s order %s, gap %.3f, sizes %s (bound %s), threatens %s' % (row['run'], row['step'], row['order'], row['gap'], row['sizes'], row['bound'], row['threat']))
    with open(target, 'w', encoding='ascii', newline='\n') as out:
        out.write('# One line per run, then one line per order. Bodies and distances in metres.\n')
        out.write('run\tversion\tcommit\tdll sha256\tresult sha256\tstatus\n')
        for name in sorted({row['run'] for row in rows}):
            run = runs[name]; out.write('\t'.join([name, run['version'], run['commit'], run['dll'], run['sha'], run['status']]) + '\n')
        out.write('\nrun\tstep\torder\tframe\tkind\tpounce\tanimal swings\tanimal\tsizes now\tsizes at binding\tbodies now\trider to target\tanimal to target\trider threatens\trule says\tleft out\n')
        for row in rows:
            out.write('\t'.join(str(value) for value in [row['run'], row['step'], row['order'], row['frame'], row['kind'], row['pounce'], row['swings'] if row['kind'] == 'charge' else '-', row['animal'],
                      '/'.join(map(str, row['sizes'])), '/'.join(map(str, row['bound'])), '/'.join('?' if b is None else '%.3f' % b for b in row['bodies']),
                      '%.3f' % row['gap'], '%.3f' % row['mountgap'], 'yes' if row['threat'] else 'no', {True: 'yes', False: 'no', None: '?'}[row['rule']], row['why'] or '-']) + '\n')


if __name__ == '__main__':
    main(*sys.argv[1:3])
