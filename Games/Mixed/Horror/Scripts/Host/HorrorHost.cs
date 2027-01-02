using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using GameHub.Platform;
using Godot;
using NumericsVector3 = System.Numerics.Vector3;

namespace GameHub.Horror
{
    public sealed partial class HorrorHost : Node3D, IHushStage
    {
        private const float FeetOffset = 0.5f;
        private const float NearClip = 0.05f;

        [ExportGroup("Scene References")]
        [Export] private FirstPersonController player = null!;
        [Export] private WorldEnvironment world = null!;

        private Node3D run = null!;
        private HushPlay play = null!;
        private HushHouse house = null!;
        private AtmosphereRig rig = null!;
        private HushSounds sounds = null!;
        private MonsterBody monster = null!;
        private FigureRig apparition = null!;
        private Camera3D camera = null!;
        private Godot.Environment environment = null!;
        private SpotLight3D? lantern;
        private bool lanternWasOn;
        private bool navigationBaked;
        private bool cursorShown;

        public NumericsVector3 PlayerFeet => (player.GlobalPosition - (Vector3.Up * FeetOffset)).ToNumerics();

        public float PlayerYaw => player.GlobalRotation.Y;

        public NumericsVector3 MonsterFeet => monster.GlobalPosition.ToNumerics();

        public override void _Ready()
        {
            CameraCapture.Set(this, true);

            camera = player.GetNode<Camera3D>("CameraRoot/Camera");
            camera.Near = NearClip;
            lantern = player.GetNodeOrNull<SpotLight3D>("CameraRoot/FlashLight");
            environment = world.Environment;
            StartRun();
        }

        public override void _ExitTree()
        {
            CameraCapture.Set(this, false);
            play.Close();
        }

        public override void _Process(double delta)
        {
            float deltaTime = (float)delta;
            play.Update(deltaTime);
            rig.Apply(play.Atmosphere, play.Dread, deltaTime);
            if (play.IsOver && !cursorShown)
            {
                cursorShown = true;
                PointerInput.ShowCursor(true);
            }
        }

        public override void _PhysicsProcess(double delta)
        {
            if (!navigationBaked)
            {
                navigationBaked = BakeNavigation();
                return;
            }

            play.UpdatePhysics((float)delta);
        }

        public bool MonsterSeesPlayer() => monster.CanSee(camera.GlobalPosition, player.GetRid());

        public float ClearDistanceAhead(float maxDistance)
        {
            Vector3 from = camera.GlobalPosition;
            Vector3 to = from + (HushLevel.Forward(PlayerYaw).ToGodot() * maxDistance);
            PhysicsRayQueryParameters3D query = PhysicsRayQueryParameters3D.Create(from, to);
            query.Exclude = new Godot.Collections.Array<Rid> { player.GetRid() };
            Godot.Collections.Dictionary hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            return hit.Count > 0 ? from.DistanceTo((Vector3)hit["position"]) : maxDistance;
        }

        public void MovePlayer(NumericsVector3 feet, float yaw)
        {
            player.Teleport(feet.ToGodot() + (Vector3.Up * FeetOffset));
            player.Rotation = new Vector3(0f, yaw, 0f);
        }

        public void FreezePlayer(bool frozen)
        {
            player.ProcessMode = frozen ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
            if (lantern == null)
                return;

            if (frozen)
                lanternWasOn = lantern.Visible;
            lantern.Visible = !frozen && lanternWasOn;
        }

        public void ShowCursor(bool shown) => PointerInput.ShowCursor(shown);

        public void PlaceMonster(NumericsVector3 feet) => monster.Place(feet.ToGodot());

        public void DriveMonster(NumericsVector3 target, float speed, float deltaTime)
        {
            monster.Drive(new Vector3(target.X, monster.GlobalPosition.Y, target.Z), speed, deltaTime);
        }

        public void ShowApparition(NumericsVector3 feet, bool visible)
        {
            Node3D figure = apparition.Root;
            figure.Visible = visible;
            if (!visible)
                return;

            Vector3 from = camera.GlobalPosition;
            figure.GlobalPosition = feet.ToGodot();
            figure.LookAt(new Vector3(from.X, figure.GlobalPosition.Y, from.Z), Vector3.Up);
        }

        public void PoseMonster(IReadOnlyList<NumericsVector3> pose) => monster.Pose(pose);

        public void PoseApparition(IReadOnlyList<NumericsVector3> pose) => apparition.Pose(pose);

        public void MonsterBreath(float volume) => monster.Breathe(volume);

        public void RemoveProp(HushProp prop) => house.Remove(prop);

        public void Play(string cue, float volume = 1f) => sounds.Play(cue, volume);

        public void PlayAt(string cue, NumericsVector3 position, float volume = 1f) => sounds.PlayAt(cue, position.ToGodot(), volume);

        public void Growl(float volume) => monster.Growl(volume);

        public void Blackout(float seconds) => rig.Blackout(seconds);

        public void PowerOn()
        {
            rig.PowerOn();
            house.FuseBoxLight.LightColor = HushPalette.PowerOn.ToColor();
        }

        public void Restart()
        {
            play.Close();
            run.QueueFree();
            if (player.ProcessMode == ProcessModeEnum.Disabled)
                FreezePlayer(false);
            StartRun();
        }

        private void StartRun()
        {
            cursorShown = false;
            navigationBaked = false;
            run = new Node3D { Name = "Run" };
            AddChild(run);

            HushLevel level = HushLevel.House;
            house = new HushHouse(run, level);
            sounds = new HushSounds(run);
            monster = MonsterBody.Create(run, sounds, level.MonsterHome.ToGodot());
            apparition = new FigureRig("Apparition");
            apparition.Root.Visible = false;
            run.AddChild(apparition.Root);

            rig = new AtmosphereRig(run, house.Lights, lantern, environment, sounds.Get(HushCue.Dread));
            MovePlayer(level.Spawn, level.SpawnYaw);

            play = new HushPlay(this, new GodotUiLayers(UiKit.Shared, run), new LiveAffectSource(HubServices.UFeel), OS.GetCmdlineUserArgs(), OS.IsDebugBuild());
        }

        private bool BakeNavigation()
        {
            NavigationRegion3D navigation = house.Navigation;

            // A mesh assigned while the region's first update is still running is dropped by the engine.
            if (NavigationServer3D.RegionGetIterationId(navigation.GetRid()) == 0)
                return false;

            NavigationMesh baked = (NavigationMesh)navigation.NavigationMesh.Duplicate();
            NavigationMeshSourceGeometryData3D source = new();
            NavigationServer3D.ParseSourceGeometryData(baked, source, navigation);
            NavigationServer3D.BakeFromSourceGeometryData(baked, source);
            if (baked.GetPolygonCount() == 0)
                return false;

            navigation.NavigationMesh = baked;
            return true;
        }
    }
}
