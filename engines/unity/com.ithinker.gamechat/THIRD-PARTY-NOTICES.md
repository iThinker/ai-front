# Third-party notices

Unity Package Manager supplies the declared Unity engine modules and Newtonsoft.Json dependency under their included terms. The exported package includes portable managed dependencies:

- Markdig 1.6.0 — BSD 2-Clause; full notice in `Runtime/Plugins/Notices/`.
- Microsoft.IdentityModel 8.23.0 — MIT; pinned upstream license in `Runtime/Plugins/Notices/IdentityModel-8.23.0-LICENSE.txt` (NuGet repository commit `8b16f418b3d587416d293e9ba34c5d310781cdb3`).
- Microsoft.Bcl.TimeProvider, Microsoft.Bcl.Cryptography, System.Formats.Asn1, System.Net.Http.Json, System.Text.Json and System.Text.Encodings.Web — MIT; full Microsoft package notices in `Runtime/Plugins/Notices/`.

The staging script copies the exact resolved compatible assemblies and their license texts. Unity's own .NET Standard profile supplies its system assemblies; no separate AI-front executable or .NET runtime is bundled. Official provider clients are installed separately and retain their provider-specific terms.

These notices neither choose a license for this repository nor establish application/provider distribution rights. The historical companion is excluded from the native AI-front package.
