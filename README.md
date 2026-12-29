# Start Collector Early

Lets you start the Collector quest before the usual late-game gates.

## Install

Copy the built mod folder into `SPT_Runtime/user/mods/StartCollectorEarly`. Made for SPT 5.0.

## Config

Edit `config.jsonc` in the mod folder:

- `StartingLevel` — player level required to start Collector
- `HideFindItemTasks` — drop Find Item finish conditions when the quest still has them
- `RemoveFoundInRaidRequirement` — allow handover items that were not found in raid
- `PrerequisiteQuestCompletionRequired` — keep the original quest prerequisites, moved onto the finish list
- `PrerequisiteQuestCompletionVisibility` — show those quest finish conditions one at a time

On SPT 5.0, Collector also starts behind trader loyalty, standing and level checks. Those start gates are replaced by `StartingLevel`. Only the quest prerequisites are carried over as finish conditions.

## Changelog

See [CHANGELOG.md](CHANGELOG.md).
