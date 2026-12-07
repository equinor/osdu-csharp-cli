# Changelog

## [0.24.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.23.0...v0.24.0) (2026-12-07)


### Features

* **auth:** sign in to Keycloak and other OpenID Connect providers ([#106](https://github.com/equinor/osdu-csharp-cli/issues/106)) ([16f35bf](https://github.com/equinor/osdu-csharp-cli/commit/16f35bf96aa33c85c7542d52bd7d32e24a270ba0))


### Dependencies

* bump the github-actions group with 3 updates ([#105](https://github.com/equinor/osdu-csharp-cli/issues/105)) ([6badd2c](https://github.com/equinor/osdu-csharp-cli/commit/6badd2cd79aaa2a95592b63154ee209bd6a2802a))

## [0.23.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.22.0...v0.23.0) (2026-12-01)


### Features

* **wellbore:** save bulk data as Parquet files ([#103](https://github.com/equinor/osdu-csharp-cli/issues/103)) ([89f1cfd](https://github.com/equinor/osdu-csharp-cli/commit/89f1cfd194977e313f2941a7face646e8d06fea2))

## [0.22.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.21.1...v0.22.0) (2026-11-27)


### Features

* add `index status`, counting per kind the records indexed with a problem ([#101](https://github.com/equinor/osdu-csharp-cli/issues/101)) ([f434d84](https://github.com/equinor/osdu-csharp-cli/commit/f434d84fa756759c810c0b5356a5e7661a02bf78))

## [0.21.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.21.0...v0.21.1) (2026-11-25)


### Bug Fixes

* have `index gaps --reindex` remove records Storage no longer has ([#99](https://github.com/equinor/osdu-csharp-cli/issues/99)) ([d9adfaa](https://github.com/equinor/osdu-csharp-cli/commit/d9adfaa00a9f8c0e92f24d503c78a603dfda22dc))

## [0.21.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.20.6...v0.21.0) (2026-11-25)


### Features

* add `index gaps` to find records Search has not indexed ([#96](https://github.com/equinor/osdu-csharp-cli/issues/96)) ([650ea8d](https://github.com/equinor/osdu-csharp-cli/commit/650ea8d673a3b8aef59790b223f80fbf8aea944c))

## [0.20.6](https://github.com/equinor/osdu-csharp-cli/compare/v0.20.5...v0.20.6) (2026-11-25)


### Dependencies

* move to Equinor.OsduCsharpClient 4.0.0 ([#94](https://github.com/equinor/osdu-csharp-cli/issues/94)) ([4b4fb4d](https://github.com/equinor/osdu-csharp-cli/commit/4b4fb4db6698956c50deb5362ac75020117c8d4f))

## [0.20.5](https://github.com/equinor/osdu-csharp-cli/compare/v0.20.4...v0.20.5) (2026-11-24)


### Dependencies

* bump the github-actions group across 1 directory with 4 updates ([#91](https://github.com/equinor/osdu-csharp-cli/issues/91)) ([7f439f5](https://github.com/equinor/osdu-csharp-cli/commit/7f439f567bf7b5f3b693e0bccabbdfb0da9bd5f6))
* bump the OSDU C# client to 3.0.3 and target .NET 11 ([#93](https://github.com/equinor/osdu-csharp-cli/issues/93)) ([1f31c7a](https://github.com/equinor/osdu-csharp-cli/commit/1f31c7ab559a9d6e97e2d77bd5643645b8d1116c))

## [0.20.4](https://github.com/equinor/osdu-csharp-cli/compare/v0.20.3...v0.20.4) (2026-11-09)


### Dependencies

* bump the github-actions group with 3 updates ([#88](https://github.com/equinor/osdu-csharp-cli/issues/88)) ([7f6966b](https://github.com/equinor/osdu-csharp-cli/commit/7f6966bb952c3700502f1f40a9918129aec389be))

## [0.20.3](https://github.com/equinor/osdu-csharp-cli/compare/v0.20.2...v0.20.3) (2026-11-02)


### Dependencies

* bump actions/setup-python from 7.0.0 to 7.1.0 in the github-actions group ([#85](https://github.com/equinor/osdu-csharp-cli/issues/85)) ([219b369](https://github.com/equinor/osdu-csharp-cli/commit/219b3694bc8be4c6b660133019c8d720143dba81))
* move to Equinor.OsduCsharpClient 3.0.1 ([#86](https://github.com/equinor/osdu-csharp-cli/issues/86)) ([b8bc1c4](https://github.com/equinor/osdu-csharp-cli/commit/b8bc1c4da35f4ae59feeff78cd7a0d62a5973b1c))

## [0.20.2](https://github.com/equinor/osdu-csharp-cli/compare/v0.20.1...v0.20.2) (2026-10-31)


### Dependencies

* bump the github-actions group across 1 directory with 4 updates ([#82](https://github.com/equinor/osdu-csharp-cli/issues/82)) ([9c7ab94](https://github.com/equinor/osdu-csharp-cli/commit/9c7ab943b6c0daa09770563ba8f9249486eb8359))

## [0.20.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.20.0...v0.20.1) (2026-10-17)


### Bug Fixes

* show the reason for every refusal and stop escaping JSON output ([#79](https://github.com/equinor/osdu-csharp-cli/issues/79)) ([5534ede](https://github.com/equinor/osdu-csharp-cli/commit/5534ede1ac25389eb593be0fc453ce953bc7c176))

## [0.20.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.19.0...v0.20.0) (2026-10-17)


### Features

* show the roles each command needs in --help and the command reference ([#77](https://github.com/equinor/osdu-csharp-cli/issues/77)) ([c5dce89](https://github.com/equinor/osdu-csharp-cli/commit/c5dce89d5633bdc0b7af82fe02155a144603fa0f))

## [0.19.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.18.0...v0.19.0) (2026-10-16)


### Features

* **wellbore:** write well log, trajectory, PPFG and pressure test bulk data ([#75](https://github.com/equinor/osdu-csharp-cli/issues/75)) ([d8a38ee](https://github.com/equinor/osdu-csharp-cli/commit/d8a38ee5b135f382c33c6f84707914d71f012cbe))

## [0.18.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.17.0...v0.18.0) (2026-10-16)


### Features

* **register:** add notification subscription, topic, DDMS and action commands ([#72](https://github.com/equinor/osdu-csharp-cli/issues/72)) ([d90dd8c](https://github.com/equinor/osdu-csharp-cli/commit/d90dd8c7ff73b1d5baf82390ff33279d25573a83))

## [0.17.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.16.0...v0.17.0) (2026-10-15)


### Features

* **group:** list every group in the data partition with group list --all ([#70](https://github.com/equinor/osdu-csharp-cli/issues/70)) ([e2d6c0e](https://github.com/equinor/osdu-csharp-cli/commit/e2d6c0eba2a55d730290932b988bcbea95b22073))

## [0.16.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.15.0...v0.16.0) (2026-10-15)


### Features

* **record:** add replay, purge and version purge, and ask before every delete ([#68](https://github.com/equinor/osdu-csharp-cli/issues/68)) ([f93a303](https://github.com/equinor/osdu-csharp-cli/commit/f93a30356ed743a7849e2d80f411d67594549e69))

## [0.15.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.14.0...v0.15.0) (2026-10-14)


### Features

* **index:** add Indexer commands behind a confirm guard ([#66](https://github.com/equinor/osdu-csharp-cli/issues/66)) ([92b456a](https://github.com/equinor/osdu-csharp-cli/commit/92b456abd83765504d39b00b663afcc8e1e3fc14))

## [0.14.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.13.0...v0.14.0) (2026-10-09)


### Features

* **file:** upload and download files through the File service's signed URLs ([#64](https://github.com/equinor/osdu-csharp-cli/issues/64)) ([4aded08](https://github.com/equinor/osdu-csharp-cli/commit/4aded08387818f8f077a625857ca8e461eb84195))

## [0.13.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.12.1...v0.13.0) (2026-10-09)


### Features

* **search:** page past 1000 results with a larger --limit or --all ([#62](https://github.com/equinor/osdu-csharp-cli/issues/62)) ([55b12d5](https://github.com/equinor/osdu-csharp-cli/commit/55b12d56755266ebac74fd7b4c03481f110eadbd))

## [0.12.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.12.0...v0.12.1) (2026-10-09)


### Bug Fixes

* explain status failures, add -l for --limit, correct --offset and --valid help ([#60](https://github.com/equinor/osdu-csharp-cli/issues/60)) ([ff48c2d](https://github.com/equinor/osdu-csharp-cli/commit/ff48c2df5eb7c7ab548eb7c248a22611d5d4685b))

## [0.12.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.11.2...v0.12.0) (2026-10-09)


### Features

* **record:** add record add to create or update records of any kind ([#58](https://github.com/equinor/osdu-csharp-cli/issues/58)) ([05c2e4e](https://github.com/equinor/osdu-csharp-cli/commit/05c2e4e2534055968b07898b13bde7c31248512b))

## [0.11.2](https://github.com/equinor/osdu-csharp-cli/compare/v0.11.1...v0.11.2) (2026-10-08)


### Bug Fixes

* **search:** split comma-separated --returned-fields and --excluded-fields ([#55](https://github.com/equinor/osdu-csharp-cli/issues/55)) ([ad6c7b2](https://github.com/equinor/osdu-csharp-cli/commit/ad6c7b236e2a9840cb52ef06d9572b3b641208cd))

## [0.11.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.11.0...v0.11.1) (2026-10-08)


### Bug Fixes

* **output:** show search fields returned as keys with dots in them ([#54](https://github.com/equinor/osdu-csharp-cli/issues/54)) ([28c9226](https://github.com/equinor/osdu-csharp-cli/commit/28c92263e33af84a73a392f3d812455d19ea4478))


### Dependencies

* bump the github-actions group with 3 updates ([#52](https://github.com/equinor/osdu-csharp-cli/issues/52)) ([ed78bc5](https://github.com/equinor/osdu-csharp-cli/commit/ed78bc5c399b25f790ea697fe0144c00c37565e5))

## [0.11.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.10.0...v0.11.0) (2026-10-04)


### Features

* **config:** sign in through Azure for azure profiles ([#49](https://github.com/equinor/osdu-csharp-cli/issues/49)) ([5e25637](https://github.com/equinor/osdu-csharp-cli/commit/5e256373f8524c01047d7a0aae972a65a5eb96c8))

## [0.10.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.9.0...v0.10.0) (2026-10-02)


### Features

* **config:** sign in with a client secret for msal_non_interactive profiles ([#47](https://github.com/equinor/osdu-csharp-cli/issues/47)) ([a21ce15](https://github.com/equinor/osdu-csharp-cli/commit/a21ce15533e979adfa7ff4a3f561fa677ee86e1c))

## [0.9.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.8.0...v0.9.0) (2026-10-01)


### Features

* **cli:** name an unknown command word and suggest the command meant ([#45](https://github.com/equinor/osdu-csharp-cli/issues/45)) ([8fa8b4b](https://github.com/equinor/osdu-csharp-cli/commit/8fa8b4b250b2e02c90e9e4793452b9886f71ecf4))

## [0.8.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.7.3...v0.8.0) (2026-09-14)


### Features

* **config:** create JSON profiles and keep out of the Python CLI's files ([d490836](https://github.com/equinor/osdu-csharp-cli/commit/d490836416e201a2a125aa4e011c88330c91d3de))
* **config:** create JSON profiles and keep out of the Python CLI's files ([c3691e8](https://github.com/equinor/osdu-csharp-cli/commit/c3691e8e20f954a29097e691ffd39a0ecd9918da))


### Bug Fixes

* **config:** no recursion on blank selections; honour env and path casing ([943841f](https://github.com/equinor/osdu-csharp-cli/commit/943841fc469e3143b8a838a196a2750d167c7f2f))
* **config:** refuse device names, drop blank values, and survive unreadable state ([1dd5790](https://github.com/equinor/osdu-csharp-cli/commit/1dd579013a78dea66296e8ea70b108aa145748f0))
* **config:** treat a selection whose profile is gone as no selection ([852be4f](https://github.com/equinor/osdu-csharp-cli/commit/852be4f384732bf6ba3e5252f034fefa799f2154))
* **help:** list a noun's verbs under Commands, not Core resources ([332658e](https://github.com/equinor/osdu-csharp-cli/commit/332658e6fa6485acf263648b864b15c380d6ec69))
* **help:** list a noun's verbs under Commands, not Core resources ([89f9066](https://github.com/equinor/osdu-csharp-cli/commit/89f9066144cf507d99609c2c16d9dfab9fd17021))

## [0.7.3](https://github.com/equinor/osdu-csharp-cli/compare/v0.7.2...v0.7.3) (2026-09-13)


### Bug Fixes

* **generator:** emit fixed strings exactly and range-check fixed integers ([f0966d6](https://github.com/equinor/osdu-csharp-cli/commit/f0966d65e5f2c6d5a352b575ff155408ad9260a5))
* **generator:** refuse fixed body values that could silently not be sent ([4dfc5d4](https://github.com/equinor/osdu-csharp-cli/commit/4dfc5d4192a548fa9dcfa0f2430fb27436273c41))
* **release:** stop a failed hash from publishing an empty checksum ([3270109](https://github.com/equinor/osdu-csharp-cli/commit/327010940fad9b7841de8b385ad5c3f4bcea3f37))
* **search:** send limit 1 from record aggregate and map list records to it ([4a80ba1](https://github.com/equinor/osdu-csharp-cli/commit/4a80ba1fe4e3352fa85296f4df789cd5e5bf72ad))
* **search:** send limit 1 from record aggregate and map list records to it ([e6b25b3](https://github.com/equinor/osdu-csharp-cli/commit/e6b25b359143ce8e970e16aef8f85ec37961cc67))

## [0.7.2](https://github.com/equinor/osdu-csharp-cli/compare/v0.7.1...v0.7.2) (2026-09-09)


### Bug Fixes

* **cli:** accept enum option values in any casing ([1356179](https://github.com/equinor/osdu-csharp-cli/commit/135617942a8ddb8f049147e4df9f5f51417f74fe))
* **cli:** accept enum option values in any casing ([5f60ad2](https://github.com/equinor/osdu-csharp-cli/commit/5f60ad26905f849ae85820ba02613f01f89d5bcd))
* fail closed on an unreadable pin and cover fetch itself with tests ([f6cab4a](https://github.com/equinor/osdu-csharp-cli/commit/f6cab4a6d69d4fc63e6d10650548744ad3e2a882))
* **help:** document --type NONE and mark spec-required options as required ([60137ad](https://github.com/equinor/osdu-csharp-cli/commit/60137aded046ecabb051e961da42ca7002c51d02))
* **help:** document --type NONE and mark spec-required options as required ([c8f63d0](https://github.com/equinor/osdu-csharp-cli/commit/c8f63d0dfee851ca40183f2e3be4bde435344289))
* refuse to generate against fetched specs stamped with a different ref ([9c31a1b](https://github.com/equinor/osdu-csharp-cli/commit/9c31a1bf6c7f1be2fde4515501832d4f290d3832))

## [0.7.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.7.0...v0.7.1) (2026-09-08)


### Bug Fixes

* **config:** accept user as well as username for the default account ([ec12d5e](https://github.com/equinor/osdu-csharp-cli/commit/ec12d5ece44a2e9be0437c358921d26ecd72bfe9))
* **config:** finish the user rename across output, docs and tests ([9337332](https://github.com/equinor/osdu-csharp-cli/commit/9337332f978fc6e965be5633ba35d6ad45a980db))
* **config:** read the default account from user, matching the flag ([c2f600c](https://github.com/equinor/osdu-csharp-cli/commit/c2f600c8c3213d47e59405f149639c24cb3768b2))
* **config:** read the default account from user, matching the flag ([0825931](https://github.com/equinor/osdu-csharp-cli/commit/08259314bb1b6a2bbd7ade54b5080e4d380ea95c))
* **errors:** read the nested body when a service error has no message ([f82f297](https://github.com/equinor/osdu-csharp-cli/commit/f82f2977310501ee5f993878541eab9cd4749cdb))
* **schema:** send the schema on add and surface nested service errors ([14bdbb9](https://github.com/equinor/osdu-csharp-cli/commit/14bdbb9af808df6687279220da2bd1e5a9311e63))
* **schema:** take client 2.2.1 so schema add sends the schema ([621c8b6](https://github.com/equinor/osdu-csharp-cli/commit/621c8b6e09700e3f4c5c3cc0dabbde24731caed9))

## [0.7.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.6.3...v0.7.0) (2026-09-08)


### Features

* **errors:** name the missing role when an endpoint refuses ([d9ebff2](https://github.com/equinor/osdu-csharp-cli/commit/d9ebff23f1e75ef460369f8c0a43e4c98897065d))
* **errors:** name the missing role when an endpoint refuses ([5d1a694](https://github.com/equinor/osdu-csharp-cli/commit/5d1a6947f85a5429e01577aae49da68468330e23))


### Bug Fixes

* **errors:** keep the 403 guidance under --debug and tighten role matching ([394334f](https://github.com/equinor/osdu-csharp-cli/commit/394334f530b66d8ce40ae66acf2198e743b3171f))
* **errors:** only treat service and users prefixed tokens as roles ([c3fe8c8](https://github.com/equinor/osdu-csharp-cli/commit/c3fe8c8416bf3e3dfd3d851d045a77b2eee1ea94))

## [0.6.3](https://github.com/equinor/osdu-csharp-cli/compare/v0.6.2...v0.6.3) (2026-09-08)


### Bug Fixes

* **storage:** render the record ids that record list returns ([74a4750](https://github.com/equinor/osdu-csharp-cli/commit/74a4750cc805c7a0e962e211e42665dda63cd5ed))
* **storage:** render the record ids that record list returns ([53a31a9](https://github.com/equinor/osdu-csharp-cli/commit/53a31a93965ec0839da6709b402c72de1a6f73d8))

## [0.6.2](https://github.com/equinor/osdu-csharp-cli/compare/v0.6.1...v0.6.2) (2026-09-08)


### Bug Fixes

* **auth:** follow the client's MSAL namespace to 2.2.0 ([5279e7d](https://github.com/equinor/osdu-csharp-cli/commit/5279e7d07a9175f173dd1ddbdb76eaec1552eb60))
* **auth:** follow the client's MSAL namespace to 2.2.0 ([e2ab73a](https://github.com/equinor/osdu-csharp-cli/commit/e2ab73a70a919ff0aeaa25bf982f58f503ff59ac))
* **auth:** follow the client's MSAL namespace to 3.0.0 ([8ce5142](https://github.com/equinor/osdu-csharp-cli/commit/8ce514264053450d83baf593049d12255e53a27c))

## [0.6.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.6.0...v0.6.1) (2026-09-06)


### Bug Fixes

* **help:** list config under The CLI itself, not among the resources ([948b8e8](https://github.com/equinor/osdu-csharp-cli/commit/948b8e842eed55e3048ae27635fd17fd77a523a8))
* **help:** list config under The CLI itself, not among the resources ([b646cae](https://github.com/equinor/osdu-csharp-cli/commit/b646caeddc9b69a01d4d21a8de8b95d7b8aba7df))

## [0.6.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.5.1...v0.6.0) (2026-09-06)


### Features

* **config:** add config list, use and show ([a9dde34](https://github.com/equinor/osdu-csharp-cli/commit/a9dde3459ebd1f96f530be4417c28964050c4799))
* **config:** add config list, use and show ([6859622](https://github.com/equinor/osdu-csharp-cli/commit/68596225c930f487f80189bfbab831e451bda729))

## [0.5.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.5.0...v0.5.1) (2026-09-05)


### Bug Fixes

* **help:** `osducs` on its own now prints the help instead of reporting a parse failure ([feafc95](https://github.com/equinor/osdu-csharp-cli/commit/feafc95348a11a212f6addd18ff96bc9812d42f6))
* **help:** `--user` is listed under Common Options, not among each command's own flags ([8621675](https://github.com/equinor/osdu-csharp-cli/commit/86216758818e6bd6a1857404514a364aa439a495))
* **help:** root sections are named for what they contain — `Core resources`, `Wellbore DDMS`, `The CLI itself` ([24c5cb4](https://github.com/equinor/osdu-csharp-cli/commit/24c5cb4581dc4e6c7c83e21a733627f87cfec21c))

## [0.5.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.4.1...v0.5.0) (2026-09-04)


### Features

* **auth:** add --user to choose between signed-in accounts ([22696d4](https://github.com/equinor/osdu-csharp-cli/commit/22696d410ba0ba6765893060bc876be7c58560ba))

## [0.4.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.4.0...v0.4.1) (2026-08-27)


### Dependencies

* upgrade to client 2.0.0 and select the MSAL provider explicitly ([6fa16d4](https://github.com/equinor/osdu-csharp-cli/commit/6fa16d40e2f27e8b7dfa149a179dae39a7c40998))

  Client 2.0.0 made its core package authentication-agnostic: it no longer bundles MSAL, and
  `OsduClient` takes an `ITokenProvider` instead of defaulting to one. The CLI now references
  `Equinor.OsduCsharpClient.Msal` and selects `MsalInteractiveTokenProvider`, which is what
  the old default did. Nothing changes for users of this CLI — same commands, same flags,
  same config, and cached sign-ins survive the upgrade.

## [0.4.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.3.1...v0.4.0) (2026-08-27)


### Features

* **help:** group root commands into named sections ([2f235b7](https://github.com/equinor/osdu-csharp-cli/commit/2f235b71087fcc6a0debac9b03867a41e5fd6584))
* **wellbore:** add bulk data reads for the four bulk-carrying types ([c94d8d3](https://github.com/equinor/osdu-csharp-cli/commit/c94d8d38c2088787a3016094be6fdad58034d69f))
* **wellbore:** cover every DDMS record type, excluding bulk data ([eb4df33](https://github.com/equinor/osdu-csharp-cli/commit/eb4df331dd10a3c1af07b3fe1682c0292d1b1c96))

## [0.3.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.3.0...v0.3.1) (2026-08-26)


### Bug Fixes

* **status:** probe all twelve services, not ten ([920188d](https://github.com/equinor/osdu-csharp-cli/commit/920188d86cb671c69932a694f112094cad1a5a45))

## [0.3.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.2.1...v0.3.0) (2026-08-26)


### Features

* add excluded-fields and reject it alongside returned-fields ([ff1ee46](https://github.com/equinor/osdu-csharp-cli/commit/ff1ee46b0da7e0a3b6e56a47363134e8de9f5b36))
* add record aggregate for distinct-value counts from search ([8611406](https://github.com/equinor/osdu-csharp-cli/commit/861140648bf0f1d99574f806994c5f152ddc1bb3))
* add record headers for the lightweight multi-id header fetch ([e3f33ab](https://github.com/equinor/osdu-csharp-cli/commit/e3f33abce2774867ffe8dc0b7ca2010e4b31ebb1))
* add require-one-of so mutually-optional params fail before the network ([f0d5c6a](https://github.com/equinor/osdu-csharp-cli/commit/f0d5c6af1491b481e8d57b2e316a798602bf7bd9))
* add sort and track-total-count to search, with nested body fields ([73b5fc7](https://github.com/equinor/osdu-csharp-cli/commit/73b5fc7a95567b5a62ecb7af3e8d8d9ecc28cc5c))
* add spatial filtering to search with bbox and radius flags ([53891d1](https://github.com/equinor/osdu-csharp-cli/commit/53891d17fea9a2ec973c4ea794bffabc94e7903e))
* default to the profile the Python CLI has selected ([9d88792](https://github.com/equinor/osdu-csharp-cli/commit/9d88792bf697e0510b466b940a6e008edec5a31f))
* project search results with returned-fields and follow them as columns ([2ac19e0](https://github.com/equinor/osdu-csharp-cli/commit/2ac19e092c4586fd2d95e34a4c515b8b1996da39))
* reject unknown manifest keys, and recover help text a YAML comma had eaten ([1eb7e0e](https://github.com/equinor/osdu-csharp-cli/commit/1eb7e0e7317dafe0e34e26d691569a8ee4076594))
* show HTTP request and response detail under --debug ([6ce72a2](https://github.com/equinor/osdu-csharp-cli/commit/6ce72a2769f3288eb85b14eef06f8c8e74fd8109))


### Bug Fixes

* replace search examples that returned nothing against a real instance ([8831498](https://github.com/equinor/osdu-csharp-cli/commit/8831498da75cc6870ed70c2760030aaf11b54152))
* signpost where search lives and keep line breaks indented in help ([b5f9edd](https://github.com/equinor/osdu-csharp-cli/commit/b5f9edd0814d969f32f175cfd79a8ea8a3661a56))


### Dependencies

* bump the client to 1.1.8 for the bodiless-request content type ([cbbe0b2](https://github.com/equinor/osdu-csharp-cli/commit/cbbe0b2dc3b9f91721b1f7d96fbc8ed6ca180b83))
* bump the client to 1.1.9 so record reads return data ([885c66f](https://github.com/equinor/osdu-csharp-cli/commit/885c66f56524d808d6c9d2ef09385c7e3e5905d4))

## [0.2.1](https://github.com/equinor/osdu-csharp-cli/compare/v0.2.0...v0.2.1) (2026-08-24)


### Bug Fixes

* force bash for the NuGet auth step so it works on Windows runners ([52cef35](https://github.com/equinor/osdu-csharp-cli/commit/52cef35888dd7890201652b4e681baf941957103))
* resolve the release tag from path_tag_names so assets attach ([90b4c1f](https://github.com/equinor/osdu-csharp-cli/commit/90b4c1f30c0888cea7409fdc6d9ee99bbbdd9699))

## [0.2.0](https://github.com/equinor/osdu-csharp-cli/compare/v0.1.0...v0.2.0) (2026-08-24)


### Features

* add shell completion scripts and a working candidate builder ([cb79e98](https://github.com/equinor/osdu-csharp-cli/commit/cb79e98ca4f61de1d3316849b8613ddfcc41a7b0))
* manifest-driven OSDU CLI covering 12 core services ([56a5b93](https://github.com/equinor/osdu-csharp-cli/commit/56a5b93b9f3bf660c33f2eaeb85932f15465f26c))
* read Python osducli profiles and resolve --config by profile name ([dbe84f5](https://github.com/equinor/osdu-csharp-cli/commit/dbe84f515342ac9a3001f8ccb863aecb4b567211))
* rename the binary to osducs to avoid colliding with osducli ([a4261b7](https://github.com/equinor/osdu-csharp-cli/commit/a4261b759ca56e01d8bf9556d320ab2c63436336))
