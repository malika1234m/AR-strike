using NUnit.Framework;
namespace Strike.Mobile.Tests
{
    public class Badges
    {
        [Test] public void LowContrastIsNeverABadge()
        {
            Assert.IsNull(new BadgeDetector().Observe(new byte[10000],100,100,new[]{"1234"},out _));
        }
        [Test] public void RefusesInsecureRemoteServer()
        {
            Assert.Throws<System.ArgumentException>(()=>new Session("http://example.org"));
        }
    }
}
