using System.Diagnostics;
using System.Reflection;
using System.Text;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Locales;
using SPTarkov.Server.Core.Utils.Json;

namespace StartCollectorEarly;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.mattdokn.startcollectorearly";
    public string Name { get; init; } = "StartCollectorEarly";
    public string Author { get; init; } = "Mattdokn";
    public List<string>? Contributors { get; init; } = ["ScrewTSW (4.1.2 port)", "SPT 5.0 port"];
    public SemanticVersioning.Version Version { get; init; } = new("2.0.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; } = "https://github.com/m-barneto/StartCollectorEarly";
    public string License { get; init; } = "MIT";
}

[Injectable(TypePriority = OnLoadOrder.PostLoad + 1)]
public class StartCollectorEarly(
    ISptLogger<StartCollectorEarly> logger,
    ModHelper modHelper,
    TemplateTable templateTable,
    LocaleTable localeTable,
    LocaleService localeService) : IOnLoad
{
    private readonly SeededRandom _seededRandom = new(1);

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        var pathToMod = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
        var config = modHelper.GetJsonDataFromFile<ModConfig>(pathToMod, "config.jsonc");

        var localeDb = localeService.GetLocaleDb();
        var quest = templateTable.Quests[QuestTpl.COLLECTOR];
        Dictionary<string, string> localesToAdd = new();

        if (config.PrerequisiteQuestCompletionRequired)
        {
            List<QuestCondition> conditions = new();
            var originalStartConditions = quest.Conditions.AvailableForStart!;
            string? previousConditionId = null;
            List<VisibilityCondition> visConditionsEmpty = new();

            foreach (var origCondition in originalStartConditions)
            {
                // 1.3.5 Collector also gates on trader loyalty, standing and level. Those are not
                // quests, so they cannot become "complete quest X" finish conditions.
                if (origCondition.ConditionType != "Quest")
                {
                    continue;
                }

                List<VisibilityCondition> prevConditionVis =
                [
                    new VisibilityCondition
                    {
                        Id = _seededRandom.NextMongoId(),
                        Target = previousConditionId ?? string.Empty,
                        OneSessionOnly = false,
                        ConditionType = "CompleteCondition"
                    }
                ];

                var visConditions = (previousConditionId == null || !config.PrerequisiteQuestCompletionVisibility)
                    ? visConditionsEmpty
                    : prevConditionVis;

                var newCondition = new QuestCondition
                {
                    Id = origCondition.Id,
                    DynamicLocale = false,
                    ConditionType = "Quest",
                    Status = [QuestStatusEnum.Success],
                    Target = origCondition.Target,
                    VisibilityConditions = visConditions
                };

                conditions.Add(newCondition);

                string? targetQuestId = origCondition.Target?.IsItem == true
                    ? origCondition.Target.Item
                    : origCondition.Target?.List?.FirstOrDefault();

                if (targetQuestId != null && localeDb.TryGetValue($"{targetQuestId} name", out var questName))
                {
                    localesToAdd[origCondition.Id.ToString()!] = "Complete quest " + questName;
                }

                previousConditionId = origCondition.Id.ToString();
            }

            foreach (var condition in conditions)
            {
                quest.Conditions.AvailableForFinish!.Add(condition);
            }
        }

        if (config.HideFindItemTasks)
        {
            quest.Conditions.AvailableForFinish!.RemoveAll(c => c.ConditionType == "FindItem");
        }

        if (config.RemoveFoundInRaidRequirement)
        {
            foreach (var condition in quest.Conditions.AvailableForFinish!)
            {
                if (condition.ConditionType == "HandoverItem")
                {
                    condition.OnlyFoundInRaid = false;
                    var condId = condition.Id.ToString()!;
                    if (localeDb.TryGetValue(condId, out var localeText))
                    {
                        localesToAdd[condId] = localeText.Replace("found in raid item: ", "");
                    }
                }
            }
        }

        var startCondition = new QuestCondition
        {
            Id = new MongoId("5d777f5d86f7742fa901bc77"),
            DynamicLocale = false,
            ConditionType = "Level",
            CompareMethod = ">=",
            Value = config.StartingLevel
        };
        quest.Conditions.AvailableForStart = [startCondition];

        foreach (var (_, localeKvP) in localeTable.Global)
        {
            localeKvP.AddTransformer(lazyloadedLocaleData =>
            {
                if (lazyloadedLocaleData != null)
                {
                    foreach (var kvp in localesToAdd)
                    {
                        lazyloadedLocaleData[kvp.Key] = kvp.Value;
                    }
                }
                return lazyloadedLocaleData;
            });
        }

        sw.Stop();
        logger.Success($"[Start Collector Early] Loaded in {sw.ElapsedMilliseconds}ms");
        return Task.CompletedTask;
    }
}

public class SeededRandom(int seed)
{
    private int _seed = seed <= 0 ? seed + 2147483646 : seed;

    public int Next() => _seed = _seed * 16807 % 2147483647;

    public float NextFloat() => (Next() - 1) / 2147483646f;

    public string NextMongoId()
    {
        int timestamp = (int)Math.Floor((decimal)Next());
        string timestampHex = timestamp.ToString("x8");

        var sb = new StringBuilder("xxxxxxxxxxxxxxxx");
        for (int i = 0; i < sb.Length; i++)
        {
            int value = (int)Math.Floor(NextFloat() * 16);
            sb[i] = value.ToString("x")[0];
        }

        return timestampHex + sb.ToString().ToLower();
    }
}

public class ModConfig
{
    public int StartingLevel { get; set; }
    public bool HideFindItemTasks { get; set; }
    public bool RemoveFoundInRaidRequirement { get; set; }
    public bool PrerequisiteQuestCompletionRequired { get; set; }
    public bool PrerequisiteQuestCompletionVisibility { get; set; }
}
