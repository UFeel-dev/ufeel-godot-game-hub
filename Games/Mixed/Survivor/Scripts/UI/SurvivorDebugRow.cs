using System;

namespace GameHub.Survivor
{
    public sealed class SurvivorDebugRow
    {
        private SurvivorDebugRow(string label)
        {
            Label = label;
        }

        public string Label { get; }

        public Func<string>? Value { get; private init; }

        public Func<string>? Run { get; private init; }

        public Func<int, string>? Adjust { get; private init; }

        public Action? ResumeAndRun { get; private init; }

        public Func<bool> IsEnabled { get; private init; } = () => true;

        public static SurvivorDebugRow Command(string label, Func<string> run, Func<string>? value = null, Func<bool>? isEnabled = null)
        {
            return new SurvivorDebugRow(label) { Run = run, Value = value, IsEnabled = isEnabled ?? (() => true) };
        }

        public static SurvivorDebugRow Resume(string label, Action action)
        {
            return new SurvivorDebugRow(label) { ResumeAndRun = action };
        }

        public static SurvivorDebugRow Toggle(string label, Func<bool> get, Action<bool> set)
        {
            string Flip()
            {
                set(!get());
                return $"{label} {(get() ? "on" : "off")}";
            }

            return new SurvivorDebugRow(label)
            {
                Value = () => get() ? "On" : "Off",
                Run = Flip,
                Adjust = _ => Flip(),
            };
        }

        public static SurvivorDebugRow Choice(string label, Func<string> value, Func<int, string> adjust, Func<bool>? isEnabled = null)
        {
            return new SurvivorDebugRow(label)
            {
                Value = value,
                Run = () => adjust(1),
                Adjust = adjust,
                IsEnabled = isEnabled ?? (() => true),
            };
        }
    }
}
