/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Nils Duval (MotionSpell)
 * Copyright: (C) 2026 MotionSpell
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace GLTFast.Mpeg.Editor.Tests
{
    // MediaImport.GetAccessorAttributeTypeMap: the timed accessors read by the scene extensions get ATTRIB_METADATA, so that
    // the media pipeline sets up a metadata decoder for their buffer (the players are created before the extensions register)
    public class TimedMetadataAccessorTests
    {
        // one mesh whose POSITION is accessor 0; the extensions use accessors from 1 on
        const string k_Mesh = "\"meshes\":[{\"primitives\":[{\"attributes\":{\"POSITION\":0}}]}]";

        static Dictionary<int, maf.AttributeType> Map(string members)
        {
            var root = JsonUtility.FromJson<Schema.Root>("{" + members + "}");
            Assert.IsNotNull(root);
            return MediaImport.GetAccessorAttributeTypeMap(root);
        }

        static void AssertMetadata(Dictionary<int, maf.AttributeType> map, params int[] accessors)
        {
            foreach (var a in accessors)
            {
                Assert.IsTrue(map.ContainsKey(a), "accessor " + a + " is not mapped");
                Assert.AreEqual(maf.AttributeType.ATTRIB_METADATA, map[a], "accessor " + a);
            }
        }

        [Test]
        public void AnimationTimingAccessor()
        {
            var map = Map(k_Mesh + ",\"scenes\":[{\"extensions\":{\"MPEG_animation_timing\":{\"accessor\":1}}}]");
            AssertMetadata(map, 1);
        }

        [Test]
        public void ViewportRecommendedAccessorsInBothShapes()
        {
            // flat (Table 19) and the viewports array of the registry schema
            var map = Map(k_Mesh + ",\"scenes\":[{\"extensions\":{\"MPEG_viewport_recommended\":{"
                + "\"translation\":1,\"rotation\":2,\"parameters\":3,"
                + "\"viewports\":[{\"translation\":4,\"rotation\":5,\"parameters\":6}]}}}]");
            AssertMetadata(map, 1, 2, 3, 4, 5, 6);
        }

        [Test]
        public void MeshLinkingAccessors()
        {
            // the shadow mesh index is a mesh, not an accessor
            var map = Map("\"meshes\":[{\"primitives\":[{\"attributes\":{\"POSITION\":0}}],"
                + "\"extensions\":{\"MPEG_mesh_linking\":{\"correspondence\":1,\"mesh\":7,\"pose\":2,\"weights\":3}}}]");
            AssertMetadata(map, 1, 2, 3);
            Assert.IsFalse(map.ContainsKey(7));
        }

        [Test]
        public void LightsPunctualAccessors()
        {
            var map = Map(k_Mesh + ",\"extensions\":{\"MPEG_lights_punctual\":{\"light\":0,"
                + "\"color_accessor\":1,\"intensity_accessor\":2,\"range_accessor\":3}}");
            AssertMetadata(map, 1, 2, 3);
        }

        [Test]
        public void LightsTextureBasedAccessors()
        {
            var map = Map(k_Mesh + ",\"extensions\":{\"MPEG_lights_texture_based\":{\"lights\":["
                + "{\"rotationAccessor\":1,\"intensityAccessor\":2,\"irradianceAccessor\":3},"
                + "{\"intensityAccessor\":4}]}}");
            AssertMetadata(map, 1, 2, 3, 4);
        }

        [Test]
        public void OtherAccessorsKeepTheirAttribute()
        {
            var map = Map(k_Mesh + ",\"scenes\":[{\"extensions\":{\"MPEG_animation_timing\":{\"accessor\":1}}}]");
            Assert.AreEqual(maf.AttributeType.ATTRIB_POSITION, map[0]);
            Assert.AreEqual(2, map.Count);
        }

        [Test]
        public void AbsentMembersAddNothing()
        {
            // only rotation is given: the members left out (-1) are not mapped
            var map = Map(k_Mesh + ",\"scenes\":[{\"extensions\":{\"MPEG_viewport_recommended\":{\"rotation\":2}}}]");
            AssertMetadata(map, 2);
            Assert.IsFalse(map.ContainsKey(-1));
            Assert.AreEqual(2, map.Count);
        }

        [Test]
        public void SceneWithoutTimedMetadataExtensions()
        {
            var map = Map(k_Mesh + ",\"scenes\":[{\"nodes\":[]}]");
            Assert.AreEqual(1, map.Count);
            Assert.AreEqual(maf.AttributeType.ATTRIB_POSITION, map[0]);
        }
    }
}
