# Native plugin publishing preparation

Reviewed **2026-11-15** against the official sources linked below. This is an account and release checklist, not store approval or authorization to enroll, accept agreements, upload or publish. The [expansion plan](../engines/expansion-plan.md), [provider framework](../research/provider-framework.md) and [Unity release gates](asset-store.md) remain separate acceptance boundaries.

The owner selected the [MIT License](../../LICENSE) for the project on 2026-11-27. Package/listing terms, third-party licenses and provider permissions still require separate review.

## Accounts to create or reuse

Use existing owner-controlled accounts where possible. Prepare a consistent publisher name, support email and professional website/contact page before enrollment; do not purchase a plan merely to reserve a publishing identity.

| Destination | Basic account | Later publishing or payment setup |
| --- | --- | --- |
| Unity Asset Store | [Unity ID](https://id.unity.com/) | Publisher profile in the [Publisher Portal](https://publisher.unity.com/); payout/tax setup for sales. CLI dependency remains a technical eligibility blocker. |
| Godot Asset Store | [Store login](https://store.godotengine.org/) using an existing GitHub/GitLab login or a dedicated store account | Publisher name/slug and asset submission. Current beta accepts free assets; no paid-store payout account is needed now. |
| Unreal Engine via Fab | Epic Games account used to sign in to [Fab](https://www.fab.com/) | Full Fab publisher onboarding, agreement, Creator Code, trader status and regional tax/payout setup. An ordinary Epic account is not a publisher enrollment. |
| Roblox Creator Store | Roblox account used for [Creator Hub](https://create.roblox.com/) and Studio | Distribution eligibility; separate seller/Stripe application only for paid models/plugins. This is distinct from publishing a player experience or selling avatar items. |

The following sections supply the source and qualifications for each row. None of these accounts supplies AI inference entitlement or grants provider redistribution rights. No account, purchase or external submission was performed for this research.

## Unity

The [publisher-profile instructions](https://docs.unity.com/en-us/asset-store/publishing/create-account), sections “Create a publisher profile” and “Set up a publisher profile,” require Unity ID plus publisher profile for drafts/uploads. Prepare a logo, publisher name, professional website or portfolio with a contact page, support-page URL, support email and private business contact. Review the linked Provider Agreement before enrollment.

For paid sales, the organization's owner configures a payout profile and tax information; two-factor authentication is mandatory for payout creation/payment. Unity documents PayPal or bank-transfer payout routes. This is later revenue setup, not a reason to buy a Unity subscription or create a new bank account before choosing the selling entity. [Collect revenue](https://docs.unity.com/en-us/asset-store/publishing/asset-packages/revenue/payouts), “Set up a payout profile.”

The installed official provider CLI still presents the executable-dependency issue in [the Unity release plan](asset-store.md). Native runtime success and an optional-provider label do not establish marketplace acceptance. Resolve that gate before spending effort on a submission-ready listing.

## Godot: use the new Asset Store, distinguish the old Asset Library

The official **Godot Asset Store is in beta** and succeeds the Asset Library. The old library remains online; assets do not migrate automatically. New store authors must submit again. [About the Asset Store](https://docs.godotengine.org/en/stable/community/asset_store/what_is_asset_store.html), “The old Asset library.”

Store login supports existing GitHub/GitLab accounts or a dedicated account; browsing/downloading requires no login. [Using the website](https://docs.godotengine.org/en/stable/community/asset_store/using_asset_store_website.html), “Registering and logging in.” Submission creates/selects a publisher and requires terms acceptance, a functional versioned asset, matching repository/listing license, license text/copyright, and AI-use disclosure when applicable. Prepare an addon ZIP, supported Godot version, changelog and media. Source hosting on GitHub is a recommendation; do not infer that a GitHub account or a public GitHub repository is mandatory. [Submission guide](https://docs.godotengine.org/en/stable/community/asset_store/submitting_to_asset_store.html), “Requirements,” “Submitting,” and “Management pages.”

**Paid assets are not currently available**, according to the [store FAQ](https://docs.godotengine.org/en/stable/community/asset_store/faq.html), “Can I charge money for my assets?” Donation links are supported. The [terms](https://store.godotengine.org/terms/), “Providers of software and assets” and “Financial aspects,” anticipate payments if enabled; they do not establish that paid onboarding has launched. They also require legal capacity, content rights, platform/user license grants and customer support. No specific payout provider/account is recommended now.

The **legacy Asset Library** explicitly accepts free, open-source assets. [Legacy overview](https://docs.godotengine.org/en/stable/community/asset_library/what_is_assetlib.html). Do not carry that statement over as an unsupported blanket public-source requirement for the new store: its website describes a source link “if applicable.” The owner must still decide source visibility and reconcile package/repository/listing terms before any release. If choosing the old library for older-editor compatibility, apply its own account/submission rules separately.

## Unreal Engine: Fab publisher, not Epic Games Store or UEFN enrollment

Fab onboarding starts with an Epic/Fab login, then the Fab Distribution Agreement, publisher profile, unique Creator Code and trader-verification step; tax/payout details vary by region and a third-party payment provider is used. Complete this when ready for publisher enrollment, rather than treating bank/tax entry as necessary to investigate Unreal. [Publisher Get Started](https://dev.epicgames.com/documentation/fab/publisher-get-started-in-fab), “Signing Up for Fab” and “Payout.”

Trader status must reflect the owner's actual activity; it is not automatically determined by whether one plugin is free. Prepare legal name/entity, address, contact information and requested verification documents. Epic's disclosure rules distinguish traders from non-traders and restrict EU distribution if no status is declared. Fab support email is public. [Marketplace disclosure requirements](https://legal.epicgames.com/epicgames/marketplace-disclosure-requirements), updated 2026-08-28. Review the [Fab legal documents](https://www.fab.com/legal) with the owner; no incorporation, enrollment fee or guaranteed approval is asserted here.

A native Unreal runtime product belongs under **Unreal Engine Code Plugins**: at least one code module, `.uplugin`, source/content/config structure, accessible unencrypted ZIP and successful builds for each selected engine version. The plugin must provide base functionality with inherent standalone value; extra subscription functionality is conditional on that requirement. For AI-front, sufficient standalone value and declared official-client dependencies need review rather than assuming an offline fixture proves compliance. [File-format requirements](https://dev.epicgames.com/documentation/fab/asset-file-format-and-structure-requirements-in-fab), “Unreal Engine Code Plugins.”

Fab's [publishing workflow](https://dev.epicgames.com/documentation/fab/publishing-assets-for-sale-or-free-download-in-fab) separately covers review/publication and UEFN Source uploads. A native desktop C++ plugin is not thereby a UEFN/Fortnite product. No Epic Games Store game listing or Fortnite creator program is required merely to prepare this Fab plugin; those are different deployment scopes. The [technical-requirements landing page](https://www.fab.com/o/technical-requirements) is dated 2026-09-21, but its detailed expandable rules were not exposed by the research reader. Check the full current rules in the owner’s publishing flow before submission; this is not exhaustive eligibility review.

## Roblox: free distribution first, paid seller setup only if chosen

Distribution requires an account at least two days old, no recent ban and age-check or government-ID verification. Paid models/plugins require age 18+, or 13–17 with guardian consent/information; 2-Step Verification; and supported regional eligibility. Only individually owned assets can be sold. Use Roblox's [Seller Onboarding](https://create.roblox.com/settings/eligibility/priced-assets) Stripe application with banking, identity/contact and applicable tax information. Do not pre-create an unrelated Stripe merchant account. [Creator Store documentation](https://create.roblox.com/docs/production/creator-store), “Account requirements” and “Seller account setup.”

The [Account verification](https://create.roblox.com/docs/production/publishing/account-verification) page explicitly requires **government ID to sell priced assets**; age-check suffices for distribution under the preceding source. Plan on ID for paid selling and confirm onboarding. Regional eligibility is narrower than generic Stripe availability; check the owner's country. Free distribution needs no paid seller account. These sources establish no Premium/DevEx or avatar Marketplace enrollment requirement for Creator Store plugins.

A **Studio plugin is creator-side tooling**; a reusable model/module can be imported by creators into an experience, but that does not supply each player's AI account connection. Preserve the separate [Roblox feasibility boundary](../engines/roblox.md). Store enrollment cannot solve a missing permitted player-entitlement transport.

## Preparation and unresolved release gates

1. Owner chooses publisher identity, individual/company selling entity, source visibility and free/paid strategy. Prepare support/contact/privacy material and accurate AI/client/dependency disclosures locally.
2. Reuse the recorded [Unity qualification](../../engines/unity/QUALIFICATION.md) and [Godot install/export evidence](../../engines/godot/README.md) only within their target/revision limits. New engine/platform claims need their own native package import/build/runtime evidence. Native proof does not equal store eligibility.
3. Resolve Unity executable dependence, Fab standalone-value/full technical review, Godot license/packaging review and Roblox transport/product scope before representing any package as submission-ready. For every advertised provider, separately review workload, user payer, isolation and downstream distribution permission in the [provider dossiers](../providers/README.md).
4. Once those gates are met, the owner can enroll, supply legal/tax/payment information, validate the exact candidate package, review a concrete listing and authorize submission/publication. Recheck volatile rules at that time and within the [research review interval](../research/provider-framework.md) during active evaluation.

Evidence is documentation research plus reused repository evidence; no store draft, logged-in onboarding, validator, external communication or new native/live-provider qualification was performed. Unity's submission guidelines report an update on 2026-10-23; the dated Epic pages are noted above. Other sources did not expose a fixed effective revision in the fetched text; review date is not their effective date. Reopen payment guidance when Godot launches paid assets, eligibility guidance when store policy changes, and release status only when the named package/provider gates have evidence.
