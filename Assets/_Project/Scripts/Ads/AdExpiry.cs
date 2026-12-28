using System;

namespace Inkleap.Ads
{
    public static class AdExpiry
    {
        // A loaded ad that can no longer show is destroyed and let go; true means the caller should ask for a fresh one.
        public static bool Drop<T>(ref T ad, Func<T, bool> canShow, Action<T> destroy) where T : class
        {
            if (ad == null || canShow(ad)) return false;
            destroy(ad);
            ad = null;
            return true;
        }
    }
}
