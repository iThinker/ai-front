import hashlib
import json
import shutil
import sys
from pathlib import Path

root = Path(sys.argv[1]).resolve()
destination = Path(sys.argv[2]).resolve() if len(sys.argv) > 2 else root / '.local/unity-aifront-libraries'
destination.mkdir(parents=True, exist_ok=True)
for relative in ['src/AIFront.Core', 'src/AIFront.Providers.Cli', 'transports/dotnet/GameChat.Cli']:
    project = root / relative
    for library in (project / 'bin/Release/netstandard2.1').glob('*.dll'):
        shutil.copy2(library, destination / library.name)
assets = json.loads((root / 'src/AIFront.Core/obj/project.assets.json').read_text())
packages = Path(next(iter(assets['packageFolders'])))
# Other System.* dependencies are supplied by Unity's .NET Standard 2.1 profile.
required = {'Markdig', 'System.Text.Json', 'System.Text.Encodings.Web'}
for name, package in assets['targets']['.NETStandard,Version=v2.1'].items():
    if name.split('/')[0] not in required:
        continue
    for relative in package.get('runtime', {}):
        if relative.endswith('.dll'):
            source = packages / assets['libraries'][name]['path'] / relative
            shutil.copy2(source, destination / source.name)
notices = destination / 'Notices'
notices.mkdir(exist_ok=True)
shutil.copy2(root / 'docs/licenses/Markdig-1.6.0.txt', notices / 'Markdig-1.6.0.txt')
for package in ['system.text.json/8.0.6', 'system.text.encodings.web/8.0.0']:
    for filename in ['LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT']:
        shutil.copy2(packages / package / filename, notices / (package.replace('/', '-') + '-' + filename))
licenses = {'Markdig': 'BSD-2-Clause', 'System.Text.Json': 'MIT', 'System.Text.Encodings.Web': 'MIT'}
manifest = {
    'targetFramework': 'netstandard2.1',
    'runtimeIncluded': False,
    'packages': [
        {'id': name.split('/')[0], 'version': name.split('/')[1], 'license': licenses[name.split('/')[0]]}
        for name in assets['targets']['.NETStandard,Version=v2.1'] if name.split('/')[0] in required
    ],
    'assemblies': [
        {'file': library.name, 'sha256': hashlib.sha256(library.read_bytes()).hexdigest()}
        for library in sorted(destination.glob('*.dll'))
    ]
}
(destination / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
print(f'Staged compatible libraries, manifest and dependency notices in {destination}')
