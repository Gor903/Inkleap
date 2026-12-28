namespace Inkleap.Core
{
    // Where the back button leads from each screen; during a run it pauses, and from the pause it resumes.
    public static class ScreenNav
    {
        public static ScreenId BackFrom(ScreenId screen)
        {
            switch (screen)
            {
                case ScreenId.Game:
                case ScreenId.ContinueOffer:
                    return ScreenId.Pause;
                case ScreenId.Pause:
                    return ScreenId.Game;
                case ScreenId.Results:
                    return ScreenId.LevelSelect;
                default:
                    return ScreenId.Menu;
            }
        }
    }
}
