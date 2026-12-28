namespace Inkleap.Game
{
    public interface IHapticsDriver
    {
        void Vibrate(long milliseconds, int amplitude);
    }
}
