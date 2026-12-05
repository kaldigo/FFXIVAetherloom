"""Gear-browser route labels; duty names/types are joined against game data at runtime."""
import json


def classify_gear_sources(directory, masks, currency_names):
    extracts = json.loads((directory / 'extracts.json').read_text(encoding='utf-8'))
    result = {}
    for row in extracts.values():
        item = row['id']
        if not 0 < item <= 0xFFFFFFFF:
            continue
        labels = set()
        for source in row['sources']:
            kind, data = source['type'], source['data']
            if kind == 1:
                labels.add('Crafting')
            elif kind == 18:
                labels.add('Quests')
            elif kind == 3 and any(v['npcId'] not in {1006004, 1006005, 1006006, 1025913, 1017613, 1017614, 1017615} and not v.get('festival') for v in data):
                labels.add('Gil vendors')
            elif kind == 2:
                for shop in data:
                    for trade in shop['trades']:
                        for currency in trade['currencies']:
                            name = currency_names.get(currency['id'], '')
                            if 'Tomestone' in name:
                                labels.add('Tomestones')
                            if 'Scrip' in name:
                                labels.add('Scrips')
                            if currency['id'] in {27, 10307, 26533}:
                                labels.add('Hunts')
        mask = masks.get(str(item), 0)
        for bit, label in [(1, 'Online Store'), (2, 'Seasonal events'), (4, 'PvP')]:
            if mask & bit:
                labels.add(label)
        if labels:
            result[str(item)] = sorted(labels)
    return result
