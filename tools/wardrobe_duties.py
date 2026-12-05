"""Map direct duty drops and loot-coffer contents to InstanceContent IDs.

Only container provenance is inherited. Trade currencies, recipes, model aliases
and augmentation do not unlock another item. Runtime filters to supported duties.
"""
import json


def classify_duties(directory):
    extracts = json.loads((directory / 'extracts.json').read_text(encoding='utf-8'))
    duties, containers = {}, {}
    for row in extracts.values():
        item = row['id']
        if not 0 < item <= 0xFFFFFFFF:
            continue
        duties[item] = set()
        for source in row['sources']:
            if source['type'] == 6:
                duties[item].update(d for d in source['data'] if 0 < d <= 0xFFFFFFFF)
            elif source['type'] == 13:
                containers.setdefault(item, set()).update(source['data'])
    while True:
        changed = False
        for item, parents in containers.items():
            before = len(duties[item])
            for parent in parents:
                duties[item].update(duties.get(parent, ()))
            changed |= len(duties[item]) != before
        if not changed:
            break
    return {str(item): sorted(ids) for item, ids in sorted(duties.items()) if ids}
