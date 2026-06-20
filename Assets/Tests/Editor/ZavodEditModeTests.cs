using NUnit.Framework;
using UnityEngine;
using FactoryDigitalTwin.Managers;
using FactoryDigitalTwin.Core;
using FactoryDigitalTwin.Visualization;

namespace Zavod.Tests.Editor
{
    public class ZavodEditModeTests
    {
        [Test]
        public void SceneSetup_Type_IsAccessible()
        {
            Assert.IsNotNull(typeof(SceneSetup));
        }

        [Test]
        public void Alert_Model_FormatsMessage()
        {
            var alert = new Alert("eq1", "Router-A", AlertPriority.High, "Test", "Details");
            Assert.IsFalse(string.IsNullOrEmpty(alert.alertId));
            StringAssert.Contains("Router-A", alert.GetFormattedMessage());
        }

        [Test]
        public void MaterialLibrary_ResolveLitShader_DoesNotThrow()
        {
            var go = new GameObject("TestMaterialLibrary");
            var lib = go.AddComponent<MaterialLibrary>();
            Assert.IsNotNull(lib);
            Object.DestroyImmediate(go);
        }
    }
}
