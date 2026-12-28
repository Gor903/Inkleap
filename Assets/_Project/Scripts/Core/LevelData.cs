using System;
using System.Collections.Generic;
using System.Linq;

namespace Inkleap.Core
{
    public readonly struct Element
    {
        public ElementKind Kind { get; }
        public double X { get; }
        public double A { get; }
        public double B { get; }

        public Element(ElementKind kind, double x, double a, double b)
        {
            Kind = kind;
            X = x;
            A = a;
            B = b;
        }
    }

    public sealed class LevelData
    {
        public int Number { get; private set; }
        public string Name { get; private set; }
        public string Adds { get; private set; }
        public double Bpm { get; private set; }
        public double Beats { get; private set; }
        public double Seconds { get; private set; }
        public TempoMap Tempo { get; private set; }
        public string[] Phrases { get; private set; }
        public Element[] Elements { get; private set; }
        public double[] SolutionTaps { get; private set; }
        public double[] PlayTaps { get; private set; }
        public double[] BlossomTaps { get; private set; }
        public int TightestWindowMs { get; private set; }
        public int MedianWindowMs { get; private set; }

        public static LevelData FromDto(LevelDto dto)
        {
            var changes = new List<(double, double)>();
            if (dto.tempo != null)
                foreach (var t in dto.tempo) changes.Add((t.beat, t.bpm));
            if (changes.Count == 0) changes.Add((0, dto.bpm));

            var elements = new List<Element>();
            if (dto.elements != null)
                foreach (var e in dto.elements)
                {
                    if (!Enum.TryParse(e.kind, true, out ElementKind kind) || !Enum.IsDefined(typeof(ElementKind), kind))
                        throw new ArgumentException($"Unknown element kind '{e.kind}' in level {dto.num}.");
                    elements.Add(new Element(kind, e.x, e.a, e.b));
                }

            return new LevelData
            {
                Number = dto.num,
                Name = dto.name,
                Adds = dto.adds,
                Bpm = dto.bpm,
                Beats = dto.beats,
                Seconds = dto.seconds,
                Tempo = new TempoMap(changes),
                Phrases = (dto.phrases ?? new string[0]).ToArray(),
                Elements = elements.ToArray(),
                SolutionTaps = (dto.solutionTaps ?? new double[0]).ToArray(),
                PlayTaps = (dto.playTaps ?? new double[0]).ToArray(),
                BlossomTaps = (dto.blossomTaps ?? new double[0]).ToArray(),
                TightestWindowMs = dto.tightestWindowMs,
                MedianWindowMs = dto.medianWindowMs,
            };
        }
    }
}
