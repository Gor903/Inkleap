using System;

namespace Inkleap.Game
{
    // The player can switch haptics off, so the toggle is read on every buzz rather than held here.
    public sealed class Haptics
    {
        readonly Func<bool> _isEnabled;
        readonly IHapticsDriver _driver;

        public Haptics(Func<bool> isEnabled, IHapticsDriver driver)
        {
            _isEnabled = isEnabled ?? throw new ArgumentNullException(nameof(isEnabled));
            _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        }

        public void Buzz(long milliseconds, int amplitude)
        {
            if (!_isEnabled()) return;
            _driver.Vibrate(milliseconds, amplitude);
        }
    }
}
