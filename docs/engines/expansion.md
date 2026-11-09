# Engine expansion

This is a feasibility survey, not a market-share ranking. No comparable current adoption dataset was established. The provider, consent, and entitlement obstacles remain common across engines, regardless of extension mechanism.

| Engine or platform | Integration route | Status and next consideration |
| --- | --- | --- |
| Unity | [Package Manager packages](https://docs.unity3d.com/Manual/Packages.html) | Source-only in-game panel/session and offline demo tested in EditMode and PlayMode. Legacy companion launcher is labelled separately. Real provider access remains open. |
| Godot | [Editor plugins](https://docs.godotengine.org/en/stable/tutorials/plugins/editor/making_plugins.html) and GDScript | Source addon and offline demo; real provider and target qualification remain. |
| Unreal Engine | [Runtime plugin](https://dev.epicgames.com/documentation/en-us/unreal-engine/plugins-in-unreal-engine) and [UMG](https://dev.epicgames.com/documentation/unreal-engine/umg-best-practices-in-unreal-engine) | Source foundation; compile and test with a licensed local engine installation before claiming support. |
| GameMaker | [Extensions](https://manual.gamemaker.io/monthly/en/The_Asset_Editors/Extensions.htm) | Candidate after a provider flow is validated; native extension options differ by target. |
| Defold | [Native extensions](https://defold.com/manuals/extensions/) and Lua | Candidate; native builds use the configured build service, which sends extension code to it. |
| Cocos Creator | [Native plugins](https://docs.cocos.com/creator/3.6/manual/en/advanced-topics/native-plugins/brief.html) | Candidate; validate JavaScript/native bindings and target-specific auth. |
| Roblox | [In-experience HTTP](https://create.roblox.com/docs/cloud-services/http-service) | A hosted experience platform rather than a standalone engine distribution; server-side HTTP and platform constraints require separate investigation. |

No listed integration establishes a usable player subscription login or commercial distribution permission. Verify those per provider and target before investing in additional adapters.
