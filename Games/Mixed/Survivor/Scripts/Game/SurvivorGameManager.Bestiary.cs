using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GameHub.Common;
using Godot;
using UFeel;

namespace GameHub.Survivor
{
    public partial class SurvivorGameManager
    {
        private const float DefaultPreviewRadius = 16f;
        private const float BossPreviewScale = 0.9f;

        private static readonly SurvivorEnemyTier[] BestiaryTiers = { SurvivorEnemyTier.Fodder, SurvivorEnemyTier.Regular, SurvivorEnemyTier.Heavy };

        private void OpenBestiary(Action back, bool revealAll = false, int page = 0)
        {
            SurvivorBestiaryScreen screen = new(UiKit.Shared, this, BestiaryPages(revealAll), page);
            OpenScreen(screen, _ => back());
            reopenScreen = () => OpenBestiary(back, revealAll, screen.Page);
        }

        private string BestiaryProgress()
        {
            List<string> ids = BestiaryEnemies().Select(enemy => enemy.Id).Concat(Enum.GetValues<SurvivorEliteModifier>().Select(EliteId)).ToList();
            int known = ids.Count(SurvivorMetaProgress.HasMet);
            return $"{known.ToString(CultureInfo.InvariantCulture)}/{ids.Count.ToString(CultureInfo.InvariantCulture)}";
        }

        private IEnumerable<SurvivorEnemyDefinition> BestiaryEnemies()
        {
            HashSet<string> seen = new();
            IEnumerable<SurvivorEnemyDefinition> bosses = stageCatalog.Stages.SelectMany(stage => stage.BossCycle.Prepend(stage.Boss)).OfType<SurvivorEnemyDefinition>();
            return spawnDirector.EnemyTypes.Concat(spawnDirector.SummonedTypes).Concat(bosses).Where(enemy => seen.Add(enemy.Id));
        }

        private List<SurvivorBestiaryPage> BestiaryPages(bool revealAll)
        {
            SpeechLanguage language = UFeelAPI.SpeechToText.Language;
            List<SurvivorEnemyDefinition> enemies = BestiaryEnemies().ToList();
            List<SurvivorBestiaryPage> pages = new();
            foreach (SurvivorEnemyTier tier in BestiaryTiers)
            {
                List<SurvivorBestiaryEntry> entries = enemies.Where(enemy => enemy.Tier == tier).Select(enemy => EnemyEntry(enemy, language, revealAll)).ToList();
                if (entries.Count > 0)
                    pages.Add(new SurvivorBestiaryPage(TierTitle(tier), entries));
            }

            PackedScene? eliteBase = spawnDirector.EnemyTypes.Count > 0 ? spawnDirector.EnemyTypes[0].Scene : null;
            List<SurvivorBestiaryEntry> elites = Enum.GetValues<SurvivorEliteModifier>().Select(modifier => EliteEntry(modifier, eliteBase, revealAll)).ToList();
            pages.Add(new SurvivorBestiaryPage(SurvivorLocalization.Text("Elites", "Élites"), elites));
            List<SurvivorBestiaryEntry> bosses = enemies.Where(enemy => enemy.Tier == SurvivorEnemyTier.Boss).Select(enemy => EnemyEntry(enemy, language, revealAll)).ToList();
            pages.Add(new SurvivorBestiaryPage(SurvivorLocalization.Text("Bosses", "Boss"), bosses));
            return pages;
        }

        private static string TierTitle(SurvivorEnemyTier tier)
        {
            return tier switch
            {
                SurvivorEnemyTier.Fodder => SurvivorLocalization.Text("Swarm", "Nuée"),
                SurvivorEnemyTier.Regular => SurvivorLocalization.Text("Regular", "Standard"),
                _ => SurvivorLocalization.Text("Heavy", "Lourds"),
            };
        }

        private static SurvivorBestiaryEntry EnemyEntry(SurvivorEnemyDefinition enemy, SpeechLanguage language, bool revealAll)
        {
            string name = enemy.DisplayNameFor(language);
            if (!revealAll && !SurvivorMetaProgress.HasMet(enemy.Id))
                return new SurvivorBestiaryEntry(name, false, string.Empty, string.Empty, Array.Empty<(string, string, Color)>(), null, 1f);

            List<(string Caption, string Value, Color Tint)> tiles = new();
            float radius = DefaultPreviewRadius;
            if (enemy.Scene?.Instantiate() is Node root)
            {
                SurvivorHealth? health = root.GetChildren().OfType<SurvivorHealth>().FirstOrDefault();
                if (health != null)
                    tiles.Add((SurvivorLocalization.Text("Health", "Vie"), Whole(health.Get("maxHealth")), UiTheme.Accent));

                tiles.Add((SurvivorLocalization.Text("Damage", "Dégâts"), Whole(root.Get("contactDamage")), UiTheme.Danger));
                Variant speed = root.Get("speed");
                if (speed.VariantType == Variant.Type.Nil)
                    speed = root.Get("approachSpeed");

                if (speed.VariantType != Variant.Type.Nil)
                    tiles.Add((SurvivorLocalization.Text("Speed", "Vitesse"), Whole(speed), UiTheme.Text));

                int armor = root.Get("armor").AsInt32();
                if (armor > 0)
                    tiles.Add((SurvivorLocalization.Text("Armor", "Armure"), Whole(armor), UiTheme.Text));

                tiles.Add(("XP", Whole(root.Get("experienceReward")), UiTheme.Warning));
                radius = PreviewRadius(root);
                root.Free();
            }

            tiles.Add((SurvivorLocalization.Text("Kills", "Éliminations"), Whole(SurvivorMetaProgress.KillsOf(enemy.Id)), UiTheme.Text));
            return new SurvivorBestiaryEntry(name, true, enemy.AbilityFor(language), enemy.CounterFor(language), tiles, enemy.Scene, enemy.Tier == SurvivorEnemyTier.Boss ? BossPreviewScale : Mathf.Clamp(100f / radius, 0.8f, 5f));
        }

        private static SurvivorBestiaryEntry EliteEntry(SurvivorEliteModifier modifier, PackedScene? scene, bool revealAll)
        {
            string name = SurvivorElites.Name(modifier);
            string id = EliteId(modifier);
            if (!revealAll && !SurvivorMetaProgress.HasMet(id))
                return new SurvivorBestiaryEntry(name, false, string.Empty, string.Empty, Array.Empty<(string, string, Color)>(), null, 1f);

            (string ability, string counter) = modifier switch
            {
                SurvivorEliteModifier.Swift => (SurvivorLocalization.Text("50% faster than other elites.", "50 % plus rapide que les autres élites."), string.Empty),
                SurvivorEliteModifier.Armored => (SurvivorLocalization.Text("+2 armor. Barely knocked back.", "+2 d'armure. Presque insensible au recul."), SurvivorLocalization.Text("High-damage hits.", "Coups puissants.")),
                SurvivorEliteModifier.Vampiric => (SurvivorLocalization.Text("Regenerates 3% health per second once hurt.", "Régénère 3 % de sa vie par seconde une fois blessé."), SurvivorLocalization.Text("Burst it down.", "Abattez-le d'un coup.")),
                SurvivorEliteModifier.Volatile => (SurvivorLocalization.Text("Explodes on death after a short warning.", "Explose à sa mort après un court avertissement."), SurvivorLocalization.Text("Leave the ring.", "Sortez du cercle.")),
                SurvivorEliteModifier.Splitting => (SurvivorLocalization.Text("Splits into 2 copies on death.", "Se divise en 2 copies à sa mort."), SurvivorLocalization.Text("Area spells.", "Sorts de zone.")),
                _ => (SurvivorLocalization.Text("Below half health, faster and hits twice as often.", "Sous la moitié de sa vie, plus rapide et frappe deux fois plus souvent."), SurvivorLocalization.Text("Finish it fast.", "Achevez-le vite.")),
            };
            float speed = SurvivorElites.SpeedMultiplier * (modifier == SurvivorEliteModifier.Swift ? 1.5f : 1f);
            List<(string Caption, string Value, Color Tint)> tiles = new()
            {
                (SurvivorLocalization.Text("Health", "Vie"), $"x{Whole(SurvivorElites.HealthMultiplier)}", UiTheme.Accent),
                (SurvivorLocalization.Text("Damage", "Dégâts"), $"+{Whole(SurvivorElites.ExtraDamage)}", UiTheme.Danger),
                (SurvivorLocalization.Text("Speed", "Vitesse"), $"x{speed.ToString("0.##", CultureInfo.InvariantCulture)}", UiTheme.Text),
                ("XP", $"x{Whole(SurvivorElites.ExperienceMultiplier)}", UiTheme.Warning),
                (SurvivorLocalization.Text("Drop", "Butin"), SurvivorLocalization.Text("Chest", "Coffre"), UiTheme.Warning),
                (SurvivorLocalization.Text("Kills", "Éliminations"), Whole(SurvivorMetaProgress.KillsOf(id)), UiTheme.Text),
            };
            return new SurvivorBestiaryEntry(name, true, ability, counter, tiles, scene, 2.5f, SurvivorElites.Color(modifier));
        }

        private static float PreviewRadius(Node root)
        {
            foreach (Node child in root.GetChildren())
            {
                if (child is CollisionShape2D { Shape: CircleShape2D circle })
                    return Mathf.Max(4f, circle.Radius);
            }

            return DefaultPreviewRadius;
        }

        private static string Whole(Variant value) => Mathf.RoundToInt(value.AsDouble()).ToString(CultureInfo.InvariantCulture);
    }
}
