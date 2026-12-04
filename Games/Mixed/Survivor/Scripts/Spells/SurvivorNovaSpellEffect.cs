using Godot;

namespace GameHub.Survivor
{
    [GlobalClass]
    public partial class SurvivorNovaSpellEffect : SurvivorSpellEffect
    {
        [Export] private PackedScene? novaScene;

        public override bool Cast(SurvivorSpellContext context)
        {
            if (novaScene == null)
            {
                GD.PushError($"{nameof(SurvivorNovaSpellEffect)} needs a Nova scene.");
                return false;
            }

            Node instance = novaScene.Instantiate();
            if (instance is not SurvivorNova nova)
            {
                GD.PushError($"Nova scene must have a {nameof(SurvivorNova)} root.");
                instance.Free();
                return false;
            }

            nova.Initialize(context.AreaMultiplier);
            context.SpawnRunEntity(nova, context.Caster.GlobalPosition);
            return true;
        }
    }
}
