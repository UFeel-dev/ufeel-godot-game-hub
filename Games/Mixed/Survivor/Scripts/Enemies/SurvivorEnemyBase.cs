using Godot;

namespace GameHub.Survivor
{
    public abstract partial class SurvivorEnemyBase : CharacterBody2D, ISurvivorDamageable
    {
        [Export] private SurvivorHealth health = null!;
        [Export(PropertyHint.Range, "1,100,1,or_greater")] private int experienceReward = 1;
        [Export(PropertyHint.Range, "1,200,1,or_greater")] private float contactDamageRadius = 36f;

        protected SurvivorGameManager? Manager { get; private set; }

        protected SurvivorPlayerController? Target { get; private set; }

        protected bool CanAct =>
            Manager?.IsPlaying == true &&
            Target != null &&
            GodotObject.IsInstanceValid(Target);

        public override void _Ready()
        {
            Manager = GetTree().GetFirstNodeInGroup(SurvivorGameManager.ManagerGroup) as SurvivorGameManager;
            Target = GetTree().GetFirstNodeInGroup(SurvivorPlayerController.PlayerGroup) as SurvivorPlayerController;
            if (health == null || Manager == null || Target == null || experienceReward <= 0 ||
                !float.IsFinite(contactDamageRadius) || contactDamageRadius <= 0f ||
                !ValidateArchetypeConfiguration())
            {
                GD.PushError($"{GetType().Name} needs valid health, player, manager, and archetype settings.");
                SetPhysicsProcess(false);
                return;
            }

            health.Depleted += OnDepleted;
            OnEnemyReady();
        }

        public override void _ExitTree()
        {
            if (health != null)
                health.Depleted -= OnDepleted;

            OnEnemyExit();
        }

        public void TakeDamage(int amount)
        {
            health.TakeDamage(amount);
        }

        protected virtual bool ValidateArchetypeConfiguration() => true;

        protected virtual void OnEnemyReady() { }

        protected virtual void OnEnemyExit() { }

        protected void ResolveContactDamage(float delta, ref float cooldown, float damageInterval)
        {
            cooldown = Mathf.Max(0f, cooldown - delta);
            if (cooldown > 0f || Manager == null || Target == null ||
                GlobalPosition.DistanceSquaredTo(Target.GlobalPosition) > contactDamageRadius * contactDamageRadius)
                return;

            Manager.DamagePlayer(1, GlobalPosition);
            cooldown = damageInterval;
        }

        private void OnDepleted()
        {
            Manager?.RegisterEnemyDefeated(GlobalPosition, experienceReward);
            QueueFree();
        }
    }
}
