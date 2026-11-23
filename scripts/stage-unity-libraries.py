"""Stage Unity-compatible managed libraries and their actual package notices."""
import hashlib
import json
import shutil
import sys
from pathlib import Path

root = Path(sys.argv[1]).resolve()
destination = Path(sys.argv[2]).resolve() if len(sys.argv) > 2 else root / '.local/unity-aifront-libraries'
destination.mkdir(parents=True, exist_ok=True)
projects = ['src/AIFront.Core', 'src/AIFront.Providers.Cli', 'transports/dotnet/GameChat.Cli',
            'src/AIFront.Credentials', 'src/AIFront.Providers.ChatGpt']
for relative in projects:
    for library in (root / relative / 'bin/Release/netstandard2.1').glob('*.dll'):
        shutil.copy2(library, destination / library.name)
# Unity supplies the remaining System.* dependencies in its .NET Standard 2.1 profile.
required = {'Markdig', 'System.Text.Json', 'System.Text.Encodings.Web', 'System.Net.Http.Json',
            'Microsoft.IdentityModel.Abstractions', 'Microsoft.IdentityModel.Logging',
            'Microsoft.IdentityModel.Tokens', 'Microsoft.IdentityModel.JsonWebTokens',
            'Microsoft.Bcl.TimeProvider', 'Microsoft.Bcl.Cryptography', 'System.Formats.Asn1'}
notices = destination / 'Notices'
notices.mkdir(exist_ok=True)
packages_used = {}
for project in ['src/AIFront.Core', 'src/AIFront.Providers.ChatGpt']:
    assets = json.loads((root / project / 'obj/project.assets.json').read_text())
    packages = Path(next(iter(assets['packageFolders'])))
    for name, package in assets['targets']['.NETStandard,Version=v2.1'].items():
        package_id, version = name.split('/')
        if package_id not in required:
            continue
        directory = packages / assets['libraries'][name]['path']
        for relative in package.get('runtime', {}):
            if relative.endswith('.dll'):
                source = directory / relative
                shutil.copy2(source, destination / source.name)
        if package_id == 'Markdig':
            shutil.copy2(root / 'docs/licenses/Markdig-1.6.0.txt', notices / 'Markdig-1.6.0.txt')
        else:
            candidates = [p for p in directory.iterdir() if p.is_file() and ('license' in p.name.lower() or 'third-party-notices' in p.name.lower())]
            if package_id.startswith('Microsoft.IdentityModel.'):
                source = root / 'engines/unity/com.ithinker.gamechat/Runtime/Plugins/Notices/IdentityModel-8.23.0-LICENSE.txt'
                if source.resolve() != (notices / source.name).resolve():
                    shutil.copy2(source, notices / source.name)
                candidates = []
            elif package_id in {'Microsoft.Bcl.Cryptography', 'System.Formats.Asn1'}:
                source = root / 'engines/unity/com.ithinker.gamechat/Runtime/Plugins/Notices/DotNet-10.0.2-LICENSE.TXT'
                if source.resolve() != (notices / source.name).resolve():
                    shutil.copy2(source, notices / source.name)
            if not candidates:
                if not package_id.startswith('Microsoft.IdentityModel.'):
                    raise SystemExit('Missing dependency license: ' + name)
            for source in candidates:
                target = notices / (package_id.lower() + '-' + version + '-' + source.name)
                if source.resolve() != target.resolve():
                    shutil.copy2(source, target)
        packages_used[package_id] = {'id': package_id, 'version': version, 'license': 'BSD-2-Clause' if package_id == 'Markdig' else 'MIT'}
manifest = {
    'targetFramework': 'netstandard2.1',
    'runtimeIncluded': False,
    'packages': sorted(packages_used.values(), key=lambda p: p['id']),
    'assemblies': [{'file': library.name, 'sha256': hashlib.sha256(library.read_bytes()).hexdigest()}
                   for library in sorted(destination.glob('*.dll'))]
}
(destination / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
print(f'Staged compatible libraries, manifest and dependency notices in {destination}')
