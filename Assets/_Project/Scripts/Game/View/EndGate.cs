using Inkleap.Core;
using UnityEngine;

namespace Inkleap.Game
{
    // The standing enso Pip runs through at the level's last beat.
    public sealed class EndGate : MonoBehaviour
    {
        ViewContext _ctx;
        SpritePart _gate;
        BeatSpan _span;

        public bool Visible { get; private set; }

        public void Setup(ViewContext ctx)
        {
            _ctx = ctx;
            _gate = new SpritePart(ctx, transform, SpriteKeys.EnsoGate, ViewLayout.OrderElement);
            _gate.Show(false);
        }

        public void Load(LevelData level)
        {
            float x = (float)level.Beats + ViewLayout.GateOffset, half = ViewLayout.GateSize / 2f;
            _gate.Place(new Vector2(x, ViewLayout.GateY), new Vector2(ViewLayout.GateSize, ViewLayout.GateSize));
            _span = new BeatSpan(x - half, x + half);
        }

        public void Sync(double cameraX)
        {
            Visible = ViewMath.Visible(_span, ViewMath.Window(cameraX, _ctx.View));
            _gate.Show(Visible);
        }
    }
}
