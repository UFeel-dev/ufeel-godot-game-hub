using Godot;

namespace GameHub.Survivor
{
    public partial class Blinker : SurvivorEnemyBase
    {
        private static readonly Color SlashColor = new(0.35f, 0.95f, 1f);
        private static readonly Color FadedColor = new(1f, 1f, 1f, 0.35f);

        [Export] private Node2D body = null!;
        [Export] private float speed = 80f;
        [Export] private float blinkInterval = 4f;
        [Export] private float blinkRange = 450f;
        [Export] private float warning = 0.8f;
        [Export] private float landOffset = 40f;
        [Export] private float slashRadius = 60f;
        [Export] private int slashDamage = 1;

        private float cooldown;
        private bool blinking;

        protected override bool ValidateArchetypeConfiguration()
        {
            return body != null && speed > 0f && blinkInterval > warning && blinkRange > 0f &&
                   warning >= SurvivorTelegraphField.MinimumWarning && landOffset >= 0f && slashRadius > 0f && slashDamage > 0;
        }

        protected override void OnSpawned()
        {
            cooldown = (float)GD.RandRange(1.0, blinkInterval);
        }

        protected override Vector2 Steer(float deltaTime)
        {
            body.Rotation += deltaTime * (blinking ? 12f : 2f);
            if (blinking)
                return Vector2.Zero;

            Vector2 toTarget = Target.GlobalPosition - GlobalPosition;
            cooldown -= deltaTime;
            if (cooldown <= 0f && !Statuses.BlocksAttacks && toTarget.LengthSquared() < blinkRange * blinkRange)
            {
                Blink();
                return Vector2.Zero;
            }

            return toTarget.LengthSquared() < 1f ? Vector2.Zero : toTarget.Normalized() * speed;
        }

        private void Blink()
        {
            blinking = true;
            Modulate = FadedColor;
            Vector2 landing = SurvivorArena.ClampInside(Target.GlobalPosition + (Vector2.FromAngle((float)GD.RandRange(0.0, Mathf.Tau)) * landOffset), BodyRadius);
            SurvivorSounds.PlayAt(SurvivorSound.Blink, GlobalPosition);
            SurvivorTelegraphField.Circle(landing, slashRadius, warning, SlashColor, () => Slash(landing));
        }

        private void Slash(Vector2 landing)
        {
            if (!IsInstanceValid(this) || !IsAlive || Manager == null)
                return;

            blinking = false;
            cooldown = blinkInterval;
            Modulate = Colors.White;
            GlobalPosition = landing;
            SurvivorSounds.PlayAt(SurvivorSound.Blink, landing);
            SurvivorAreaAttack.Strike(Manager, landing, slashRadius, ScaledDamage(slashDamage), SlashColor, false);
        }
    }
}
