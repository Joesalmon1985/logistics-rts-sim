using System.IO;
using System.Linq;
using God.Train.Health;
using NUnit.Framework;

namespace God.Runner.Tests
{
    /// <summary>
    /// <c>god-train health</c> at the tiny size: every check passes on this build, and a deliberately broken comparison (one byte of
    /// the second determinism run's output flipped, <c>--fault determinism</c>) is reported as FAIL while the other checks still pass.
    /// No pinned hash: the health checks compare runs against runs.
    /// </summary>
    [TestFixture]
    public class HealthCommandTests
    {
        [Test]
        public void Health_Tiny_Passes_AndABrokenComparisonFails()
        {
            var dir = TestUtil.TempDir("health");
            try
            {
                var ok = HealthCommand.Run(Path.Combine(dir, "ok"), tiny: true, fault: null, keepWork: false, log: null);
                TestContext.WriteLine(HealthCommand.Text(ok));
                Assert.IsTrue(ok.Pass, HealthCommand.Text(ok));
                Assert.GreaterOrEqual(ok.Checks.Count, 7);
                Assert.IsTrue(File.Exists(Path.Combine(dir, "ok", "health.md")) && File.Exists(Path.Combine(dir, "ok", "health.json")));
                StringAssert.Contains("\"pass\": true", File.ReadAllText(Path.Combine(dir, "ok", "health.json")));

                var bad = HealthCommand.Run(Path.Combine(dir, "bad"), tiny: true, fault: "determinism", keepWork: false, log: null);
                TestContext.WriteLine(HealthCommand.Text(bad));
                Assert.IsFalse(bad.Pass, "a broken comparison must fail the health check");
                var det = bad.Checks.Single(c => c.Name.StartsWith("determinism"));
                Assert.IsFalse(det.Pass);
                StringAssert.Contains("differs", det.Detail);
                Assert.IsTrue(bad.Checks.Where(c => c != det).All(c => c.Pass), "only the broken comparison fails");
                StringAssert.Contains("FAIL", HealthCommand.Text(bad));
                StringAssert.Contains("**FAIL**", File.ReadAllText(Path.Combine(dir, "bad", "health.md")));
            }
            finally { TestUtil.Cleanup(dir); }
        }
    }
}
