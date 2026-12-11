from pathlib import Path
import re
import unittest

ROOT = Path(__file__).resolve().parents[1]
RAW = re.compile(r"\bFile\.(?:WriteAll\w+|AppendAll\w+|Move|Copy|Replace|Create|OpenWrite)\s*\(")

class FileWritePolicyTests(unittest.TestCase):
    def test_runtime_writes_use_publication_or_reviewed_staging(self):
        allowed = {}
        seen = set()
        failures = []
        for folder in ['Aetherloom']:
            for path in (ROOT / folder).rglob('*.cs'):
                if path.name == 'AtomicFile.cs':
                    continue
                relative = path.relative_to(ROOT).as_posix()
                for number, line in enumerate(path.read_text(encoding='utf-8-sig').splitlines(), 1):
                    if not RAW.search(line):
                        continue
                    matches = [key for key in allowed if key[0] == relative and key[1] in line]
                    if matches:
                        seen.update(matches)
                    else:
                        failures.append(f'{relative}:{number}: {line.strip()}')
        self.assertEqual(failures, [], 'Unreviewed direct file writes: ' + '\n'.join(failures))
        self.assertEqual(seen, set(allowed), 'Remove obsolete staging exceptions instead of expanding the allowlist silently.')
