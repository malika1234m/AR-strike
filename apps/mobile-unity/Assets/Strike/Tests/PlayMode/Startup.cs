using System.Collections;
using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
namespace Strike.Mobile.Tests
{
    public class Startup
    {
        [UnityTest] public IEnumerator SimulationStartsWithoutCamera()
        {
            var view=new GameObject().AddComponent<Arena>();
            yield return null;
            Assert.IsTrue(view.isActiveAndEnabled);
            Object.Destroy(view.gameObject);
        }
    }
}
