# Changelog

## 2.0.0 - SPT 5.0

- Ported to SPT 5.0. The server mod now builds against `SPTushonka.*` 5.0.1 and targets .NET 10.
- Collector start conditions on EFT 1.3.5 include trader loyalty, standing, level and a handful of quests. Only the quest prerequisites are moved onto the finish list when that option is on.
- Collector finish conditions are handover tasks only, so hiding Find Item tasks is a no-op on this client and remains in config for older databases.
- `SptVersion` is now `~5.0.0`.
