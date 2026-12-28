using System;
using System.Collections.Generic;
using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    // The level's elements and ground, drawn only inside the camera window from per-kind pools sized on load.
    public sealed class WorldView : MonoBehaviour
    {
        static readonly int KindCount = Enum.GetValues(typeof(ElementKind)).Length;

        struct Item
        {
            public Element Element;
            public BeatSpan Span;
            public int Aux;
            public ElementView View;
        }

        struct GroundItem
        {
            public BeatSpan Span;
            public GroundView View;
        }

        ViewContext _ctx;
        Item[] _items = new Item[0];
        GroundItem[] _ground = new GroundItem[0];
        ElementView[][] _free;
        int[] _freeCount;
        int[] _poolSize;
        int[] _active;
        GroundView[] _groundFree = new GroundView[0];
        int _groundFreeCount;
        int _groundPool;
        int _activeGround;

        public int ActiveGround => _activeGround;
        public int ActiveCount(ElementKind kind) => _active[(int)kind];
        public int PoolSize(ElementKind kind) => _poolSize[(int)kind];

        public void Setup(SpriteLibrary sprites, Material material, GameConfig config)
        {
            _ctx = new ViewContext(sprites, material, config, transform);
            _free = new ElementView[KindCount][];
            _freeCount = new int[KindCount];
            _poolSize = new int[KindCount];
            _active = new int[KindCount];
            for (int k = 0; k < KindCount; k++) _free[k] = new ElementView[0];
        }

        public void Load(LevelData level)
        {
            ReleaseAll();
            var elements = level.Elements;
            _items = new Item[elements.Length];
            int blossom = 0;
            for (int i = 0; i < elements.Length; i++)
            {
                var e = elements[i];
                _items[i] = new Item
                {
                    Element = e,
                    Span = ViewMath.Extent(e),
                    Aux = e.Kind == ElementKind.Blossom ? blossom++ : 0,
                };
            }

            var spans = new List<BeatSpan>[KindCount];
            for (int k = 0; k < KindCount; k++) spans[k] = new List<BeatSpan>();
            foreach (var item in _items) spans[(int)item.Element.Kind].Add(item.Span);
            for (int k = 0; k < KindCount; k++) Prewarm(k, ViewMath.MaxConcurrent(spans[k], _ctx.View));

            int ripples = 0;
            foreach (var e in elements)
                if (e.Kind == ElementKind.Fog)
                    ripples = Math.Max(ripples, FogView.ObstaclesInside(e, elements, _ctx.Physics.ThornWidth, null));
            var fogs = _free[(int)ElementKind.Fog];
            for (int i = 0; i < _freeCount[(int)ElementKind.Fog]; i++)
            {
                var fog = (FogView)fogs[i];
                fog.Level = elements;
                fog.EnsureRipples(ripples);
            }

            int hanging = 0;
            foreach (var e in elements)
                if (e.Kind == ElementKind.Ceil) hanging = Math.Max(hanging, CeilView.ThornsFor(e, _ctx.Physics.ThornWidth));
            var ceils = _free[(int)ElementKind.Ceil];
            for (int i = 0; i < _freeCount[(int)ElementKind.Ceil]; i++) ((CeilView)ceils[i]).EnsureThorns(hanging);

            var ground = ViewMath.GroundSpans(elements, level.Beats);
            _ground = new GroundItem[ground.Count];
            for (int i = 0; i < ground.Count; i++) _ground[i] = new GroundItem { Span = ground[i] };
            PrewarmGround(ViewMath.MaxConcurrent(ground, _ctx.View));
        }

        public void Sync(double cameraX, double beat, int blossomMask)
        {
            var window = ViewMath.Window(cameraX, _ctx.View);
            for (int i = 0; i < _items.Length; i++)
            {
                ref Item item = ref _items[i];
                bool visible = ViewMath.Visible(item.Span, window);
                if (visible)
                {
                    if (item.View == null)
                    {
                        item.View = Take((int)item.Element.Kind);
                        item.View.Bind(item.Element, item.Aux);
                        item.View.SetActive(true);
                    }
                    item.View.Sync(beat, blossomMask);
                }
                else if (item.View != null)
                {
                    Give((int)item.Element.Kind, item.View);
                    item.View = null;
                }
            }

            for (int i = 0; i < _ground.Length; i++)
            {
                ref GroundItem g = ref _ground[i];
                bool visible = ViewMath.Visible(g.Span, window);
                if (visible && g.View == null)
                {
                    g.View = TakeGround();
                    g.View.Bind(g.Span);
                    g.View.SetActive(true);
                }
                else if (!visible && g.View != null)
                {
                    GiveGround(g.View);
                    g.View = null;
                }
            }
        }

        void ReleaseAll()
        {
            for (int i = 0; i < _items.Length; i++)
                if (_items[i].View != null)
                {
                    Give((int)_items[i].Element.Kind, _items[i].View);
                    _items[i].View = null;
                }
            for (int i = 0; i < _ground.Length; i++)
                if (_ground[i].View != null)
                {
                    GiveGround(_ground[i].View);
                    _ground[i].View = null;
                }
        }

        void Prewarm(int kind, int count)
        {
            while (_poolSize[kind] < count) Give(kind, Create(kind), false);
        }

        ElementView Create(int kind)
        {
            var view = ElementView.Create((ElementKind)kind, _ctx);
            _poolSize[kind]++;
            if (view is FogView fog && _freeCount[kind] > 0)
            {
                var sample = (FogView)_free[kind][0];
                fog.Level = sample.Level;
                fog.EnsureRipples(sample.RippleCapacity);
            }
            if (view is CeilView ceil && _freeCount[kind] > 0) ceil.EnsureThorns(((CeilView)_free[kind][0]).ThornCapacity);
            return view;
        }

        ElementView Take(int kind)
        {
            _active[kind]++;
            if (_freeCount[kind] == 0) return Create(kind);
            return _free[kind][--_freeCount[kind]];
        }

        void Give(int kind, ElementView view, bool wasActive = true)
        {
            if (wasActive) _active[kind]--;
            view.SetActive(false);
            if (_freeCount[kind] == _free[kind].Length) Array.Resize(ref _free[kind], Math.Max(4, _free[kind].Length * 2));
            _free[kind][_freeCount[kind]++] = view;
        }

        void PrewarmGround(int count)
        {
            while (_groundPool < count)
            {
                _groundPool++;
                GiveGround(new GroundView(_ctx), false);
            }
        }

        GroundView TakeGround()
        {
            _activeGround++;
            if (_groundFreeCount > 0) return _groundFree[--_groundFreeCount];
            _groundPool++;
            return new GroundView(_ctx);
        }

        void GiveGround(GroundView view, bool wasActive = true)
        {
            if (wasActive) _activeGround--;
            view.SetActive(false);
            if (_groundFreeCount == _groundFree.Length) Array.Resize(ref _groundFree, Math.Max(4, _groundFree.Length * 2));
            _groundFree[_groundFreeCount++] = view;
        }
    }
}
