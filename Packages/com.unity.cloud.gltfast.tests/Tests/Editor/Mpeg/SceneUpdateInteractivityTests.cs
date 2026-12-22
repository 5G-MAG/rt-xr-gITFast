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

namespace GLTFast.Mpeg.Editor.Tests
{
    // MPEG_scene_dynamic and the interactivity: references after an update (5.2.4) and what changes for the
    // behaviors (8.2.3, Figure 13).
    public class SceneUpdateInteractivityTests
    {
        // Three nodes. A collision trigger between nodes 1 and 2, an action on node 2, one behavior. Node 1 has a
        // node-level collision trigger. Node 0 has no interactivity.
        const string k_Base = @"{
            ""asset"": {""version"": ""2.0""},
            ""scene"": 0,
            ""scenes"": [{""nodes"": [0, 1, 2], ""extensions"": {""MPEG_scene_interactivity"": {
                ""triggers"": [{""type"": 0, ""nodes"": [1, 2]}],
                ""actions"": [{""type"": 0, ""activationStatus"": 1, ""nodes"": [2]}],
                ""behaviors"": [{""triggers"": [0], ""actions"": [0], ""triggersCombinationControl"": ""#0"",
                                 ""triggersActivationControl"": 1, ""actionsControl"": 0, ""priority"": 0}]
            }}}],
            ""nodes"": [
                {""name"": ""a""},
                {""name"": ""b"", ""extensions"": {""MPEG_node_interactivity"": {""triggers"": [{""type"": 0, ""collider"": 0, ""usePhysics"": true}]}}},
                {""name"": ""c""}
            ]
        }";

        static object Parse(string json)
        {
            object doc;
            Assert.IsTrue(MiniJson.TryParse(json, out doc), "test JSON");
            return doc;
        }

        static object Update(object baseDoc, string patch, out int[] origin)
        {
            object result;
            int discarded;
            Assert.IsTrue(MpegSceneDynamicController.ApplyPatch(baseDoc, Parse(patch), out result, out origin, out discarded), "patch applies");
            MpegSceneDynamicController.StripMarkers(result);
            return result;
        }

        static object Interactivity(object doc)
        {
            var scenes = (List<object>)((Dictionary<string, object>)doc)["scenes"];
            var ext = (Dictionary<string, object>)((Dictionary<string, object>)scenes[0])["extensions"];
            return ext["MPEG_scene_interactivity"];
        }

        static string Path(object doc, params object[] path)
        {
            object v = doc;
            foreach (var p in path)
            {
                if (p is string) v = ((Dictionary<string, object>)v)[(string)p];
                else v = ((List<object>)v)[(int)p];
            }
            return MiniJson.Serialize(v);
        }

        [Test]
        public void RemovingANodeRenumbersTheInteractivityReferences()
        {
            int[] origin;
            var result = Update(Parse(k_Base), @"[{""op"": ""remove"", ""path"": ""/nodes/0""}]", out origin);
            var ext = Interactivity(result);
            Assert.AreEqual("[0,1]", Path(ext, "triggers", 0, "nodes"));
            Assert.AreEqual("[1]", Path(ext, "actions", 0, "nodes"));
            Assert.AreEqual("[0,1]", Path(result, "scenes", 0, "nodes"));
            Assert.IsTrue(MpegSceneDynamicController.IsConsistent(result));
        }

        [Test]
        public void ReorderingNodesRenumbersTheInteractivityReferences()
        {
            int[] origin;
            // node 2 moves to the front: 2 -> 0, 0 -> 1, 1 -> 2
            var result = Update(Parse(k_Base), @"[{""op"": ""move"", ""from"": ""/nodes/2"", ""path"": ""/nodes/0""}]", out origin);
            CollectionAssert.AreEqual(new[] { 2, 0, 1 }, origin);
            var ext = Interactivity(result);
            Assert.AreEqual("[2,0]", Path(ext, "triggers", 0, "nodes"));
            Assert.AreEqual("[0]", Path(ext, "actions", 0, "nodes"));
            Assert.IsTrue(MpegSceneDynamicController.IsConsistent(result));
        }

        [Test]
        public void RemovingAReferencedNodeMakesTheUpdateInconsistent()
        {
            int[] origin;
            var result = Update(Parse(k_Base), @"[{""op"": ""remove"", ""path"": ""/nodes/2""}]", out origin);
            Assert.IsFalse(MpegSceneDynamicController.IsConsistent(result));
        }

        [TestCase(@"[{""op"": ""replace"", ""path"": ""/scenes/0/extensions/MPEG_scene_interactivity/behaviors/0/triggers"", ""value"": [3]}]")]
        [TestCase(@"[{""op"": ""replace"", ""path"": ""/scenes/0/extensions/MPEG_scene_interactivity/behaviors/0/actions"", ""value"": [1]}]")]
        [TestCase(@"[{""op"": ""add"", ""path"": ""/scenes/0/extensions/MPEG_scene_interactivity/behaviors/0/interruptAction"", ""value"": 4}]")]
        [TestCase(@"[{""op"": ""replace"", ""path"": ""/scenes/0/extensions/MPEG_scene_interactivity/triggers/0/nodes"", ""value"": [1, 7]}]")]
        [TestCase(@"[{""op"": ""add"", ""path"": ""/scenes/0/extensions/MPEG_scene_interactivity/triggers/0/referenceNode"", ""value"": 9}]")]
        [TestCase(@"[{""op"": ""add"", ""path"": ""/scenes/0/extensions/MPEG_scene_interactivity/actions/0/animation"", ""value"": 0}]")]
        public void OutOfRangeInteractivityReferencesAreInconsistent(string patch)
        {
            int[] origin;
            var result = Update(Parse(k_Base), patch, out origin);
            Assert.IsFalse(MpegSceneDynamicController.IsConsistent(result));
        }

        [Test]
        public void TheBaseDocumentIsConsistent()
        {
            Assert.IsTrue(MpegSceneDynamicController.IsConsistent(Parse(k_Base)));
        }

        [Test]
        public void AnUnrelatedUpdateDoesNotChangeTheInteractivity()
        {
            int[] origin;
            var baseDoc = Parse(k_Base);
            var result = Update(baseDoc, @"[{""op"": ""replace"", ""path"": ""/nodes/0/name"", ""value"": ""renamed""}]", out origin);
            var change = MpegSceneDynamicController.AnalyseInteractivity(baseDoc, result, origin, 0);
            Assert.IsFalse(change.changed);
            Assert.IsEmpty(change.changedNodes);
        }

        [Test]
        public void RenumberingAloneDoesNotChangeTheInteractivity()
        {
            int[] origin;
            var baseDoc = Parse(k_Base);
            var result = Update(baseDoc, @"[{""op"": ""remove"", ""path"": ""/nodes/0""}]", out origin);
            var change = MpegSceneDynamicController.AnalyseInteractivity(baseDoc, result, origin, 0);
            Assert.IsFalse(change.changed);
            CollectionAssert.AreEqual(new[] { -1, 0, 1 }, change.nodeMap);
        }

        [Test]
        public void AddingABehaviorChangesTheInteractivity()
        {
            int[] origin;
            var baseDoc = Parse(k_Base);
            var result = Update(baseDoc, @"[{""op"": ""add"", ""path"": ""/scenes/0/extensions/MPEG_scene_interactivity/behaviors/-"",
                ""value"": {""triggers"": [0], ""actions"": [0], ""triggersActivationControl"": 2, ""actionsControl"": 0}}]", out origin);
            Assert.IsTrue(MpegSceneDynamicController.IsConsistent(result));
            Assert.IsTrue(MpegSceneDynamicController.AnalyseInteractivity(baseDoc, result, origin, 0).changed);
        }

        [Test]
        public void ChangingANodeLevelTriggerIsReportedForThatNode()
        {
            int[] origin;
            var baseDoc = Parse(k_Base);
            var result = Update(baseDoc, @"[{""op"": ""remove"", ""path"": ""/nodes/0""},
                {""op"": ""replace"", ""path"": ""/nodes/0/extensions/MPEG_node_interactivity/triggers/0/usePhysics"", ""value"": false}]", out origin);
            var change = MpegSceneDynamicController.AnalyseInteractivity(baseDoc, result, origin, 0);
            Assert.IsTrue(change.changed);
            CollectionAssert.AreEqual(new[] { 0 }, change.changedNodes);
        }

        [Test]
        public void AddingANodeWithNodeLevelInteractivityChangesTheInteractivity()
        {
            int[] origin;
            var baseDoc = Parse(k_Base);
            var result = Update(baseDoc, @"[{""op"": ""add"", ""path"": ""/nodes/-"",
                ""value"": {""name"": ""d"", ""extensions"": {""MPEG_node_interactivity"": {""triggers"": [{""type"": 0, ""collider"": 0}]}}}},
                {""op"": ""add"", ""path"": ""/scenes/0/nodes/-"", ""value"": 3}]", out origin);
            Assert.IsTrue(MpegSceneDynamicController.IsConsistent(result));
            var change = MpegSceneDynamicController.AnalyseInteractivity(baseDoc, result, origin, 0);
            Assert.IsTrue(change.changed);
            Assert.IsEmpty(change.changedNodes, "a new node is built, not reconfigured");
        }

        [Test]
        public void StillDefinedBehaviorsAreMatchedOnce()
        {
            var texts = new List<string> { "A", "B", "A" };
            var taken = new List<int>();
            Assert.AreEqual(2, MpegSceneDynamicController.MatchBehavior(texts, "A", 2, taken), "the same index first");
            Assert.AreEqual(0, MpegSceneDynamicController.MatchBehavior(texts, "A", 1, taken), "then the first identical one");
            taken.Add(0);
            Assert.AreEqual(2, MpegSceneDynamicController.MatchBehavior(texts, "A", 0, taken), "a behavior matches one old behavior only");
            Assert.AreEqual(-1, MpegSceneDynamicController.MatchBehavior(texts, "C", 0, taken), "a modified behavior is no more defined");
        }

        [Test]
        public void TheUpdatedDocumentReadsBackIntoTheSchema()
        {
            int[] origin;
            var result = Update(Parse(k_Base), @"[{""op"": ""remove"", ""path"": ""/nodes/0""}]", out origin);
            var root = new GltfJsonUtilityParser().ParseJson(MiniJson.Serialize(result)) as Schema.Root;
            Assert.IsNotNull(root);
            Assert.AreEqual(2, root.nodes.Length);
            var ext = root.scenes[0].extensions.MPEG_scene_interactivity;
            Assert.IsNotNull(ext);
            CollectionAssert.AreEqual(new[] { 0, 1 }, ext.triggers[0].nodes);
            CollectionAssert.AreEqual(new[] { 1 }, ext.actions[0].nodes);
            CollectionAssert.AreEqual(new[] { 0 }, ext.behaviors[0].triggers);
            Assert.IsNotNull(NodeInteractivityLookup.Find(root.nodes[0], Schema.TriggerType.TRIGGER_COLLISION));
        }
    }
}
