using System;
using System.Collections.Generic;
using GameHub.Platform;

namespace GameHub.Horror
{
    public sealed class FearLevel
    {
        private const string SelectedKey = "GameHub.Hush.Fear";
        private const int Default = 1;

        private FearLevel(string name)
        {
            Name = name;
        }

        public static FearLevel Low { get; } = new("Low")
        {
            HeartRange = 35f,
            ScareInterval = 1f,
            ScareMargin = 0.15f,
        };

        public static FearLevel Medium { get; } = new("Medium")
        {
            HeartRange = 25f,
            TensionShare = 0.5f,
            LeastAggression = 0.35f,
            ScareInterval = 0.8f,
            ScareMargin = 0.05f,
        };

        public static FearLevel High { get; } = new("High")
        {
            HeartRange = 18f,
            TensionShare = 0.8f,
            LeastAggression = 0.7f,
            ScareInterval = 0.55f,
            ScareMargin = -0.1f,
        };

        public static IReadOnlyList<FearLevel> All { get; } = new[] { Low, Medium, High };

        public static int Selected => Math.Clamp(HubServices.Preferences.GetInt(SelectedKey, Default), 0, All.Count - 1);

        public string Name { get; }

        public float HeartRange { get; private init; }

        public float TensionShare { get; private init; }

        public float LeastAggression { get; private init; }

        public float ScareInterval { get; private init; }

        public float ScareMargin { get; private init; }

        public static void Select(int index)
        {
            HubServices.Preferences.SetInt(SelectedKey, index);
            HubServices.Preferences.Save();
        }
    }
}
