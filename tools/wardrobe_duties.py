"""Map direct duty drops and loot-coffer contents to InstanceContent IDs.

Only container provenance is inherited. Trade currencies, recipes, model aliases
and augmentation do not unlock another item. Runtime filters to supported duties.
"""
import csv
import json


def reviewed_duties(directory, supplemental):
    """Validate reviewed loot against exact game item and duty identities.

    This supplements incomplete upstream drops; item names are validation only,
    never a prefix/model-based rule granting the allowance to unrelated gear.
    """
    def rows(name):
        with (directory / (name + '.csv')).open(encoding='utf-8-sig', newline='') as file:
            return {int(row['#']): row for row in csv.DictReader(file)}

    items, instances, conditions = rows('Item'), rows('InstanceContent'), rows('ContentFinderCondition')
    result = {}
    for record in supplemental:
        duty = record['instance']
        instance = instances.get(duty, {})
        condition = conditions.get(int(instance.get('ContentFinderCondition', 0)), {})
        if duty <= 0 or condition.get('Name') != record['name'] or condition.get('ContentType') not in ('2', '4', '5'):
            raise ValueError('Reviewed duty does not match the game sheets: ' + record['name'])
        for key, name in record['items'].items():
            item = int(key)
            row = items.get(item, {})
            if not 0 < item <= 0xFFFFFFFF or row.get('Name') != name or int(row.get('EquipSlotCategory', 0)) <= 0:
                raise ValueError('Reviewed duty item does not match the game sheets: ' + name)
            result.setdefault(item, set()).add(duty)
    return result


def classify_duties(directory, supplemental=()):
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
    if supplemental:
        for item, ids in reviewed_duties(directory, supplemental).items():
            duties.setdefault(item, set()).update(ids)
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
