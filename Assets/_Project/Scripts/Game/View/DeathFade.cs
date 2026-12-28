using UnityEngine;

namespace Inkleap.Game
{
    // Paper eased over the page after a death, under the continue offer; a new try or a continue clears it.
    public sealed class DeathFade : MonoBehaviour
    {
        ViewContext _ctx;
        SpritePart _paper;
        float _alpha;

        public float Alpha => _alpha;

        public void Setup(ViewContext ctx)
        {
            _ctx = ctx;
            _paper = new SpritePart(ctx, transform, SpriteKeys.Paper, ViewLayout.OrderFade);
            Clear();
        }

        public void Clear()
        {
            _alpha = 0f;
            _paper.Show(false);
        }

        // A paused death (the continue ad) holds the fade where it was.
        public void Sync(RunController run, double cameraX, double lift, float aspect)
        {
            if (run.State == RunState.Dead)
                _alpha = ViewMath.DeathFade(run.SecondsDead, _ctx.Timing.fadeSeconds, _ctx.View.deathFadeAlpha);
            else if (run.State != RunState.Paused)
                _alpha = 0f;
            _paper.Show(_alpha > 0f);
            if (_alpha <= 0f) return;
            var v = _ctx.View;
            float h = ViewMath.ViewHeight(v, aspect);
            var centre = new Vector2((float)cameraX + v.viewBeats / 2f, ViewMath.CentreY(v, aspect, lift));
            _paper.Place(centre, new Vector2(v.viewBeats + ViewLayout.FadeMargin, h + ViewLayout.FadeMargin));
            _paper.Alpha(_alpha);
        }
    }
}
