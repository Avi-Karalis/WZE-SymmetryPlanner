using System.Linq;

namespace Domain.Entities {
    public class ForceList : BaseEntity {
        public string Name { get; set; }
        public string Faction { get; set; }
        public Allegiance Allegiance { get; set; }
        public sbyte MaxDp { get; set; }
        public sbyte MaxSp { get; set; }
        public int? CurrentDp { get; set; }
        public sbyte? CurrentSp { get; set; }
        public Guid UserId { get; set; }
        public User User { get; set; }
        public long Revision { get; set; }
        public Guid? LastMutationId { get; set; }
        public ICollection<ForceListAsset> ForceListAssets { get; set; } = new List<ForceListAsset>();
        public ICollection<ForceListUnit> ForceListUnits { get; set; } = new List<ForceListUnit>();
        private static readonly string[] AllyDesignations ={"Advisor","Seconding","Dark Cult"};
        private static readonly HashSet<string> DarkLegionForbiddenAllyFactions = new(StringComparer.OrdinalIgnoreCase)
        {
            "Cartel", "Mishima", "Bauhaus", "Capitol", "Brotherhood", "Imperial", "Cybertronic"
        };

        private IEnumerable<Unit> Units =>
            ForceListUnits.Select(flu => flu.Unit);
        public bool Validate(out List<string> errors) {
            errors = new List<string>();

            ValidateLeaderRequirement(errors);
            ValidateUniqueUnits(errors);
            ValidateAllyLegality(errors);
            ValidateLeaderAndSpecialistTrooperConsumption(errors);
            ValidateSupportPoints(errors);
            ValidateDeploymentPoints(errors);
            ValidateAllyDpLimit(errors);
            ValidateAssets(errors);

            return errors.Count == 0;
        }
        private bool IsAlly(Unit u) =>
            !string.Equals(u.Faction, Faction, StringComparison.OrdinalIgnoreCase) &&
            u.Designation.Any(d => AllyDesignations.Any(a => string.Equals(d, a, StringComparison.OrdinalIgnoreCase)));

        private bool HasEffectiveDesignation(Unit u, string designation) {
            if (IsAlly(u)) return designation.Contains("Trooper", StringComparison.OrdinalIgnoreCase);
            return u.Designation.Any(d => d.Equals(designation, StringComparison.OrdinalIgnoreCase));
        }

        private bool IsDarkLegionFaction(string faction) =>
            faction.Contains("Dark Legion", StringComparison.OrdinalIgnoreCase);

        private bool HasDarkLegionForceOrDarkCultUnit() =>
            IsDarkLegionFaction(Faction) || Units.Any(unit =>
                IsDarkLegionFaction(unit.Faction) ||
                unit.Designation.Any(designation => designation.Equals("Dark Cult", StringComparison.OrdinalIgnoreCase)));

        private void ValidateLeaderRequirement(List<string> errors) {
            int leaders = Units.Count(unit => HasEffectiveDesignation(unit, "Leader"));
            int replacedCenturions = GetCenturionTrooperConversions().Values.Sum();
            if (leaders <= replacedCenturions)
                errors.Add("Force must include at least one Leader.");
        }
        private void ValidateAssets(List<string> errors) {
            var duplicateAssets = ForceListAssets.Where(fla => fla.Asset != null)
                .GroupBy(fla => fla.Asset!.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);
            foreach(string dupe in duplicateAssets)
                errors.Add($"Asset '{dupe}' appears more than once in the Force.");
        }
        private void ValidateUniqueUnits(List<string> errors) {
            var duplicateUniques = Units
                .Where(u => HasEffectiveDesignation(u, "Unique"))
                .GroupBy(u => u.UnitType, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key);

            foreach (string dupe in duplicateUniques)
                errors.Add($"Unique unit '{dupe}' appears more than once in the Force.");
        }

        private void ValidateAllyLegality(List<string> errors) {
            foreach (Unit ally in Units.Where(IsAlly)) {
                bool hasSeconding = ally.Designation.Any(d => d.Equals("Seconding", StringComparison.OrdinalIgnoreCase));
                bool hasDarkCult = ally.Designation.Any(d => d.Equals("Dark Cult", StringComparison.OrdinalIgnoreCase));
                bool hasAdvisor = ally.Designation.Any(d => d.Equals("Advisor", StringComparison.OrdinalIgnoreCase));

                if (hasSeconding) {
                    if (!Allegiance.Name.Equals("Agents of Light", StringComparison.OrdinalIgnoreCase))
                        errors.Add("Seconding Allies require Agents of Light allegiance.");

                    if (Faction.Equals("Brotherhood", StringComparison.OrdinalIgnoreCase))
                        errors.Add("Brotherhood Forces may not take Seconding Allies.");
                }

                if (hasDarkCult) {
                    if (!Allegiance.Name.Equals("Servants of Darkness", StringComparison.OrdinalIgnoreCase))
                        errors.Add("Dark Cult Allies require Servants of Darkness allegiance.");

                    if (Faction.Equals("Brotherhood", StringComparison.OrdinalIgnoreCase))
                        errors.Add("Brotherhood Forces may not take Dark Cult Allies.");

                    if (IsDarkLegionFaction(Faction))
                        errors.Add("Dark Legion Forces may not take Dark Cult Allies.");
                }

                if (hasAdvisor && HasDarkLegionForceOrDarkCultUnit())
                    errors.Add("Advisor Allies may not be included in a Force with Dark Legion or Dark Cult units.");

                if (IsDarkLegionFaction(Faction) && DarkLegionForbiddenAllyFactions.Contains(ally.Faction))
                    errors.Add($"Dark Legion Forces may not take allies from {ally.Faction}.");

                if (!hasSeconding && !hasDarkCult && !hasAdvisor)
                    errors.Add($"Unit '{ally.UnitType}' has an unrecognised ally designation.");
            }
        }


        private void ValidateLeaderAndSpecialistTrooperConsumption(List<string> errors) {
            Dictionary<string, int> replacedCenturions = GetCenturionTrooperConversions();

            // Pool: only units with "Trooper" designation, keyed by (UnitType, "Trooper") so a
            // Venusian Ranger Trooper and a Blitzer Trooper are counted separately.
            var trooperPool = Units
                .Where(u => HasEffectiveDesignation(u, "Trooper"))
                .GroupBy(u => u.UnitType, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
            foreach (var conversion in replacedCenturions)
                trooperPool[conversion.Key] = trooperPool.GetValueOrDefault(conversion.Key) + conversion.Value;

            // Leaders and Specialists are checked independently against the same pool
            // (one Trooper can satisfy both a Leader AND a Specialist of the same type).
            // Within each role, every unit counts toward the required Trooper total.
            foreach (string role in new[] { "Leader", "Specialist" }) {
                var groups = Units
                    .Where(u => HasEffectiveDesignation(u, role)
                             && !string.IsNullOrWhiteSpace(u.DesignationTypeLimit)
                             && u.DesignationLimitValue > 0)
                    .GroupBy(u => (
                        UnitType: u.UnitType.ToLowerInvariant(),
                        TrooperType: u.DesignationTypeLimit!.ToLowerInvariant(),
                        LimitValue: (int)u.DesignationLimitValue));

                foreach (var group in groups) {
                    int unitCount = group.Count();
                    Unit sample = group.First();
                    if (role == "Leader" && replacedCenturions.TryGetValue(sample.UnitType, out int replacedCount))
                        unitCount -= replacedCount;
                    if (unitCount <= 0)
                        continue;

                    int required = unitCount * group.Key.LimitValue;

                    // Preserve original casing for error messages
                    string unitType = sample.UnitType;
                    string trooperType = sample.DesignationTypeLimit!;

                    // Troopers must match both UnitType (via DesignationTypeLimit) AND
                    // have the "Trooper" designation (enforced by the pool filter above).

                    bool allowCenturionLeaders = unitType.Equals("Nassal Alpha", StringComparison.OrdinalIgnoreCase);
                    int available = CountAvailableTroopers(
                        trooperPool,
                        trooperType,
                        allowCenturionLeaders,
                        replacedCenturions.Values.Sum());
                    if (available < required)
                        errors.Add(
                            $"{unitCount} {unitType} {role}(s) require {required} '{trooperType}' Trooper(s), but only {available} available.");
                }
            }
        }

        private Dictionary<string, int> GetCenturionTrooperConversions() {
            var conversions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            bool hasAsset = ForceListAssets.Any(link =>
                string.Equals(link.Asset?.Name, "Centurion Special Forces", StringComparison.OrdinalIgnoreCase));
            if (!hasAsset)
                return conversions;

            int remaining = Units.Count(unit => unit.UnitType.Equals("Nassal Alpha", StringComparison.OrdinalIgnoreCase)) * 2;
            foreach (var group in Units
                .Where(unit => UnitTypeMatches(unit.UnitType, "Centurion") && HasEffectiveDesignation(unit, "Leader"))
                .GroupBy(unit => unit.UnitType, StringComparer.OrdinalIgnoreCase)
                .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase)) {
                if (remaining == 0)
                    break;

                int converted = Math.Min(remaining, group.Count());
                conversions[group.Key] = converted;
                remaining -= converted;
            }

            return conversions;
        }

        private int CountAvailableTroopers(
            Dictionary<string, int> pool,
            string type,
            bool allowCenturionLeaders,
            int replacedCenturionCount) {
            string[] allowedTypes = type.Split(',').Select(t => t.Trim()).ToArray();
            int available = type.Equals("Any", StringComparison.OrdinalIgnoreCase)
                ? pool.Values.Sum()
                : pool.Where(entry => allowedTypes.Any(allowedType => UnitTypeMatches(entry.Key, allowedType)))
                    .Sum(entry => entry.Value);

            if (allowCenturionLeaders && (type.Equals("Any", StringComparison.OrdinalIgnoreCase) ||
                allowedTypes.Any(allowedType => UnitTypeMatches("Centurion", allowedType)))) {
                int centurionLeaders = Units.Count(unit => UnitTypeMatches(unit.UnitType, "Centurion")
                    && HasEffectiveDesignation(unit, "Leader")
                    && !HasEffectiveDesignation(unit, "Trooper"));
                available += Math.Max(0, centurionLeaders - replacedCenturionCount);
            }

            return available;
        }

        private bool UnitTypeMatches(string unitType, string type) =>
            unitType.Equals(type, StringComparison.OrdinalIgnoreCase) ||
            unitType.StartsWith(type + " ", StringComparison.OrdinalIgnoreCase);

        private void ValidateSupportPoints(List<string> errors) {
            int spBudget = Units.Where(u => u.SPCost > 0).Sum(u => (int)u.SPCost); // SP granted by leaders
            int spUsed = Units.Where(u => u.SPCost < 0).Sum(u => -(int)u.SPCost); // SP consumed by support units
            if (spUsed > spBudget)
                errors.Add($"Support point total ({spUsed}) exceeds the allowed SP limit ({spBudget}).");
        }

        private void ValidateDeploymentPoints(List<string> errors) {
            int totalDP = Units.Sum(u => u.DPCost)
                + ForceListAssets.Sum(fla => fla.Asset?.DpCost ?? 0);
            if (totalDP > MaxDp)
                errors.Add($"Deployment Point limit exceeded: {totalDP}/{MaxDp} DP used.");
        }

        private void ValidateAllyDpLimit(List<string> errors) {
            int totalDP = Units.Sum(u => u.DPCost);
            int allyDP = Units.Where(IsAlly).Sum(u => u.DPCost);

            if (totalDP > 0 && allyDP > totalDP * 0.2)
                errors.Add($"Allies consume {allyDP} DP ({(double)allyDP / totalDP:P0}), exceeding the 20% DP limit.");
        }
    }
}
