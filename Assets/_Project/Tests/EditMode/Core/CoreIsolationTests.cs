using Inkleap.Core;
using NUnit.Framework;

namespace Inkleap.Tests.Core
{
    public class CoreIsolationTests
    {
        // Core must stay engine-free so physics, solver and generator parity run without Unity.
        [Test]
        public void CoreDoesNotReferenceUnity()
        {
            foreach (var reference in typeof(PhysicsConfig).Assembly.GetReferencedAssemblies())
                StringAssert.DoesNotStartWith("Unity", reference.Name);
        }
    }
}
