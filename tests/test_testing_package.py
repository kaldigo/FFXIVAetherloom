import json
from pathlib import Path
import struct
import tempfile
import unittest
import zipfile
from tools.package_release import package

class TestingPackageTests(unittest.TestCase):
    def fixture(self,root):
        (root/'build').mkdir();(root/'assets').mkdir();(root/'docs').mkdir()
        (root/'release-config.json').write_text(json.dumps(dict(internal_name='Aetherloom',repository='kaldigo/FFXIVAetherloom',build='build',required_dlls=['Aetherloom.dll','AetherglassUI.dll'],licenses={'LICENSE':'LICENSE'})))
        (root/'build/Aetherloom.json').write_text(json.dumps(dict(InternalName='Aetherloom',AssemblyVersion='0.1.0.69',DalamudApiLevel=15)))
        for name in ['Aetherloom.dll','AetherglassUI.dll']:(root/'build'/name).write_bytes(b'fixture')
        (root/'assets/icon.png').write_bytes(b'\x89PNG\r\n\x1a\n'+b'0'*8+struct.pack('>II',1,1))
        (root/'LICENSE').write_text('fixture license');(root/'docs/publishing.md').write_text('fixture policy')
        (root/'pluginmaster.json').write_bytes(b'unchanged stable source')

    def test_testing_preserves_stable_and_matches_archive(self):
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);self.fixture(root)
            archive=package(root,'testing-v0.1.0.69','testing notes',testing=True)
            self.assertEqual((root/'pluginmaster.json').read_bytes(),b'unchanged stable source')
            self.assertFalse((root/'artifacts/pluginmaster.json').exists())
            manifest=json.loads((archive.parent/'testing-release.json').read_text())
            self.assertEqual(manifest['AssemblyVersion'],'0.1.0.69')
            self.assertIn('/testing-v0.1.0.69/',manifest['DownloadLinkTesting'])
            with zipfile.ZipFile(archive) as zipped:self.assertEqual(json.loads(zipped.read('Aetherloom.json')),manifest)

    def test_release_modes_reject_each_others_tags(self):
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);self.fixture(root)
            with self.assertRaises(ValueError):package(root,'v0.1.0.69',testing=True)
            with self.assertRaises(ValueError):package(root,'testing-v0.1.0.69')
            self.assertFalse((root/'artifacts').exists())

    def test_version_mismatch_cannot_produce_candidate(self):
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);self.fixture(root)
            with self.assertRaises(ValueError):package(root,'testing-v0.1.0.70',testing=True)
            self.assertFalse((root/'artifacts').exists())

    def test_stable_mode_keeps_its_existing_output_contract(self):
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);self.fixture(root)
            archive=package(root,'v0.1.0.69')
            feed=json.loads((root/'pluginmaster.json').read_text())
            self.assertEqual(feed[0]['AssemblyVersion'],'0.1.0.69')
            self.assertEqual(archive.parent,root/'artifacts')
            self.assertFalse((archive.parent/'testing-release.json').exists())
