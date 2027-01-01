using System;
using System.Collections.Generic;

namespace GameHub.Semaphore
{
    public sealed class Harbour
    {
        public const int MaxLosses = 3;
        public const float HoldSeconds = 0.5f;
        public const float LeavingSeconds = 4f;

        private const float SlipSpeed = 2f;
        private const float AbsentSeconds = 1f;
        private const float NextShipSeconds = 1.4f;
        private const float SinkingSeconds = 1.8f;

        private readonly SemaphoreDifficulty difficulty;
        private readonly SignalWords words;
        private readonly List<Ship> ships = new();
        private readonly List<HarbourEvent> events = new();
        private float absent = AbsentSeconds;
        private float nextShip = 0.4f;
        private float letterAge;

        public Harbour(int seed, SemaphoreDifficulty difficulty)
        {
            this.difficulty = difficulty;
            words = new SignalWords(new Random(seed));
        }

        public IReadOnlyList<Ship> Ships => ships;

        public IReadOnlyList<HarbourEvent> Events => events;

        public Ship? Active { get; private set; }

        public int Docked { get; private set; }

        public int Losses { get; private set; }

        public bool IsOver { get; private set; }

        public bool IsWaiting => absent >= AbsentSeconds;

        public float Hold { get; private set; }

        public (bool Left, bool Right) Held { get; private set; }

        public Signal? Target => Active is { } ship ? Signal.Of(ship.Word[ship.Sent]) : null;

        public float HintDelay => difficulty.HintDelay(Docked);

        public bool ShowsHint => Active != null && letterAge >= HintDelay;

        public void Tick(float deltaTime, Arms? arms)
        {
            events.Clear();
            if (IsOver)
                return;

            absent = arms == null ? absent + deltaTime : 0f;
            Leave(deltaTime);
            if (IsWaiting)
                return;

            if (Active == null)
            {
                Arrive(deltaTime);
                return;
            }

            letterAge += deltaTime;
            Read(deltaTime, arms);
            if (Active == null)
                return;

            Active.TimeLeft = MathF.Max(0f, Active.TimeLeft - deltaTime);
            if (Active.TimeLeft <= 0f)
                Lose(Active);
        }

        private void Read(float deltaTime, Arms? arms)
        {
            if (arms is not { } held)
                return;

            Ship ship = Active!;
            Held = Target!.Value.Held(held);
            Hold = Held is (true, true)
                ? MathF.Min(1f, Hold + (deltaTime / HoldSeconds))
                : MathF.Max(0f, Hold - (deltaTime * SlipSpeed / HoldSeconds));
            if (Hold < 1f)
                return;

            ship.Sent++;
            NextLetter();
            events.Add(HarbourEvent.LetterSent);
            if (!ship.IsSignalled)
                return;

            Docked++;
            Finish(ship, ShipState.Docking);
            events.Add(HarbourEvent.ShipDocked);
        }

        private void Lose(Ship ship)
        {
            Losses++;
            Finish(ship, ShipState.Sinking);
            events.Add(HarbourEvent.ShipLost);
        }

        private void Finish(Ship ship, ShipState state)
        {
            ship.State = state;
            Active = null;
            nextShip = NextShipSeconds;
        }

        private void Arrive(float deltaTime)
        {
            nextShip -= deltaTime;
            if (nextShip > 0f || Losses >= MaxLosses)
                return;

            string word = words.Next(Docked + difficulty.SkippedShips);
            Active = new Ship(word, difficulty.Patience + (word.Length * difficulty.LetterSeconds(Docked)));
            ships.Add(Active);
            NextLetter();
        }

        private void NextLetter()
        {
            Hold = 0f;
            Held = default;
            letterAge = 0f;
        }

        private void Leave(float deltaTime)
        {
            for (int i = ships.Count - 1; i >= 0; i--)
            {
                Ship ship = ships[i];
                if (ship.State == ShipState.Sailing)
                    continue;

                ship.StateAge += deltaTime;
                if (Losses >= MaxLosses && ship.State == ShipState.Sinking && ship.StateAge >= SinkingSeconds)
                    IsOver = true;
                if (ship.StateAge >= LeavingSeconds)
                    ships.RemoveAt(i);
            }
        }
    }
}
