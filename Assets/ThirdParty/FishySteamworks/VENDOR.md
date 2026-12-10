# FishySteamworks (vendored)

- Source: https://github.com/FirstGearGames/FishySteamworks tag `4.1.1` (BSD 2-Clause, see `LICENSE.txt`).
- Why vendored: the upstream package has no asmdef, so it cannot be referenced from `SushiRun.Runtime` when installed as a package.
- Local changes (search `SushiRun:`):
  - `FishySteamworks.asmdef` added (refs `FishNet.Runtime`, `com.rlabrecque.steamworks.net`).
  - `FishySteamworks.PeerToPeer` public setter, so the transport can be created from code.
- Removed: `SteamManager.unitypackage` (we init Steam in `SushiRun.Runtime.SteamSession`).
