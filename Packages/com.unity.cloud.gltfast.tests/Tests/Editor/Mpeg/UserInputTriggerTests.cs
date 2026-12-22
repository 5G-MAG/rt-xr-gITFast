/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using NUnit.Framework;
using UnityEngine;

namespace GLTFast.Mpeg.Editor.Tests
{
    // UserInputSceneTrigger: input paths and the press on the trigger's nodes
    public class UserInputTests
    {
        [TestCase("/Mouse/leftButton", "<Pointer>/press")]
        [TestCase("/mouse", "<Pointer>/press")]
        [TestCase("/Mouse/rightButton", "<Mouse>/rightButton")]
        [TestCase("/Touchscreen/press", "<Touchscreen>/primaryTouch/press")]
        [TestCase("/Touchscreen/position", "<Touchscreen>/primaryTouch/position")]
        [TestCase("/Keyboard/space", "<Keyboard>/space")]
        public void Bindings(string path, string binding)
        {
            Assert.AreEqual(binding, UserInputSceneTrigger.GetBindingFromUserInputDescription(path));
        }

        [Test]
        public void RayOnANodeMeetsIt()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                cube.transform.position = new Vector3(0, 0, 5);
                var targets = new[] { cube };
                Assert.IsTrue(UserInputSceneTrigger.RayHitsTargets(new Ray(Vector3.zero, Vector3.forward), targets));
                Assert.IsFalse(UserInputSceneTrigger.RayHitsTargets(new Ray(Vector3.zero, Vector3.up), targets));
                Assert.IsFalse(UserInputSceneTrigger.RayHitsTargets(new Ray(new Vector3(3, 0, 0), Vector3.forward), targets));
            }
            finally { Object.DestroyImmediate(cube); }
        }

        [Test]
        public void RayOnAChildOfTheNodeMeetsIt()
        {
            var node = new GameObject("node");
            var child = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                child.transform.SetParent(node.transform, false);
                child.transform.position = new Vector3(0, 0, 5);
                Assert.IsTrue(UserInputSceneTrigger.RayHitsTargets(new Ray(Vector3.zero, Vector3.forward), new[] { node }));
            }
            finally { Object.DestroyImmediate(node); }
        }

        [Test]
        public void NoTargetsAreNeverMet()
        {
            Assert.IsFalse(UserInputSceneTrigger.RayHitsTargets(new Ray(Vector3.zero, Vector3.forward), null));
        }

        [Test]
        public void ATapBetweenTwoPhysicsStepsMeetsTheNextStepOnly()
        {
            var press = new PressLatch();
            Assert.IsFalse(press.Read(true, 1.00f), "no tap yet");
            press.Press();                                   // pressed and released in a frame without a physics step
            Assert.IsTrue(press.Read(false, 1.00f), "held for readers outside the physics step");
            Assert.IsTrue(press.Read(true, 1.02f), "first behaviour of the next step");
            Assert.IsTrue(press.Read(true, 1.02f), "second behaviour of the same step");
            Assert.IsFalse(press.Read(true, 1.04f), "the step after");
            Assert.IsFalse(press.Read(false, 1.04f), "consumed");
        }

        [Test]
        public void EachTapIsSeenOnce()
        {
            var press = new PressLatch();
            press.Press();
            press.Press();                                   // two taps before the step count as one press
            Assert.IsTrue(press.Read(true, 2.00f));
            Assert.IsFalse(press.Read(true, 2.02f));
            press.Press();
            Assert.IsTrue(press.Read(true, 2.04f));
        }
    }
}
