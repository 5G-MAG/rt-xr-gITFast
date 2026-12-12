/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

#if UNITY_ANDROID
namespace GLTFast.Mpeg.Editor.Tests
{
    // TRACKABLE_FLOOR on a headset (no AR session): the floor frame is at the origin of the tracking space until the application
    // places it with AnchorPlacement.TryPlacePose, as it places a floor on a phone; it then faces the viewer.
    public class HeadsetFloorTests
    {
        GameObject m_TrackingSpace;
        GameObject m_FloorObject;
        GameObject m_CameraObject;
        Transform m_Frame;
        readonly List<Camera> m_OtherCameras = new List<Camera>();

        [SetUp]
        public void SetUp()
        {
            AnchorPlacement.Clear();
            AnchorPlacement.PlaceOnAnySurface = false;
            m_TrackingSpace = new GameObject("TestTrackingSpace");
            ARUtilities.HeadsetTrackingSpace = m_TrackingSpace.transform;
            // the test scene may have a main camera of its own: only the test camera counts for Camera.main
            m_OtherCameras.Clear();
            foreach (var other in Camera.allCameras)
            {
                if (other.enabled) { other.enabled = false; m_OtherCameras.Add(other); }
            }
            m_CameraObject = new GameObject("TestCamera");
            m_CameraObject.tag = "MainCamera";
            m_CameraObject.AddComponent<Camera>();
            m_FloorObject = new GameObject("TestFloor");
            m_FloorObject.AddComponent<TrackableFloor>().Init();
            m_Frame = m_TrackingSpace.transform.Find("MpegHeadsetFloor");
            Assert.IsNotNull(m_Frame, "the headset floor frame is a child of the tracking space");
        }

        [TearDown]
        public void TearDown()
        {
            AnchorPlacement.Clear();
            ARUtilities.HeadsetTrackingSpace = null;
            Object.DestroyImmediate(m_FloorObject);
            Object.DestroyImmediate(m_CameraObject);
            Object.DestroyImmediate(m_TrackingSpace);
            foreach (var other in m_OtherCameras) if (other != null) other.enabled = true;
        }

        static void AssertFacing(Vector3 front, Vector3 expected)
        {
            Assert.Greater(Vector3.Dot(front.normalized, expected.normalized), 0.999f, "the front is " + front + ", expected " + expected);
        }

        [Test]
        public void FrameIsTheOriginOfTheTrackingSpaceUntilTheApplicationPlacesIt()
        {
            Assert.AreEqual(Vector3.zero, m_Frame.localPosition);
            Assert.Less(Quaternion.Angle(ARUtilities.GltfViewTurn, m_Frame.localRotation), 0.01f);
        }

        [Test]
        public void TheApplicationCanPlaceTheFrameLikeAFloorOnAPhone()
        {
            m_CameraObject.transform.position = new Vector3(0f, 1.6f, 0f);
            Assert.IsTrue(AnchorPlacement.TryPlacePose(new Pose(new Vector3(0f, 0f, 1.6f), Quaternion.identity), false, true));
            Assert.AreEqual(new Vector3(0f, 0f, 1.6f), m_Frame.position);
            // the front of a glTF asset is +Z of its own space: it points at the viewer
            AssertFacing(m_Frame.forward, new Vector3(0f, 0f, -1f));
        }

        [Test]
        public void ContentFacesAViewerWhoIsNotAtTheOrigin()
        {
            // seen on a Meta Quest 3: the viewer at (-0.97, 0.98, 0.67), the floor content at the origin showed its back
            m_CameraObject.transform.position = new Vector3(-0.97f, 0.98f, 0.67f);
            Assert.IsTrue(AnchorPlacement.TryPlacePose(new Pose(new Vector3(-0.97f, 0f, -0.93f), Quaternion.identity), false, true));
            AssertFacing(m_Frame.forward, new Vector3(0f, 0f, 1f));
        }

        [Test]
        public void TheFrameFacesTheViewerWhateverTheTrackingSpaceIs()
        {
            m_TrackingSpace.transform.SetPositionAndRotation(new Vector3(5f, 0f, -3f), Quaternion.Euler(0f, 30f, 0f));
            var viewer = new Vector3(5.5f, 1.5f, -2.5f);
            m_CameraObject.transform.position = viewer;
            var spot = new Vector3(6.5f, 0f, -0.5f);
            Assert.IsTrue(AnchorPlacement.TryPlacePose(new Pose(spot, Quaternion.identity), false, true));
            Assert.Less((m_Frame.position - spot).magnitude, 0.001f);
            AssertFacing(m_Frame.forward, new Vector3(viewer.x - spot.x, 0f, viewer.z - spot.z));
        }

        [Test]
        public void ContentStaysUprightWhateverTheViewerHeight()
        {
            m_CameraObject.transform.position = new Vector3(0f, 1.7f, 0f);
            AnchorPlacement.TryPlacePose(new Pose(new Vector3(0f, 0f, 0.4f), Quaternion.identity), false, true);
            AssertFacing(m_Frame.up, Vector3.up);
        }

        [Test]
        public void AWallIsNotTheFloorUnlessAnySurfaceIsAllowed()
        {
            var before = m_Frame.position;
            Assert.IsFalse(AnchorPlacement.TryPlacePose(new Pose(new Vector3(0f, 1f, 2f), Quaternion.identity), true, true));
            Assert.AreEqual(before, m_Frame.position);
        }
    }
}
#endif
