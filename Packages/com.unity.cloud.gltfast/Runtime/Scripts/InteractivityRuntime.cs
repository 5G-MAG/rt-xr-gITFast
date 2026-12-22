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
using System.Runtime.CompilerServices;
using UnityEngine;

namespace GLTFast
{
    /// <summary>
    /// An action that can stop what it started (animation, media, block) when its
    /// behavior is interrupted.
    /// </summary>
    public interface IMpegInteractivityStoppable
    {
        void Stop();
    }

    /// <summary>
    /// Remembers the nodes each action modifies, so that behaviors in concurrence for the
    /// same node(s) can be arbitrated by priority (ISO/IEC 23090-14:2024, Table 42).
    /// </summary>
    internal static class ActionAffectedNodes
    {
        private static readonly ConditionalWeakTable<object, int[]> s_Nodes
            = new ConditionalWeakTable<object, int[]>();

        public static void Register(IMpegInteractivityAction instance, Schema.Action action)
        {
            if (instance == null || action == null || action.nodes == null) return;
            switch (action.type)
            {
                case Schema.ActionType.ACTION_ACTIVATE:
                case Schema.ActionType.ACTION_TRANSFORM:
                case Schema.ActionType.ACTION_BLOCK:
                case Schema.ActionType.ACTION_MANIPULATE:
                case Schema.ActionType.ACTION_SET_MATERIAL:
                    s_Nodes.Remove(instance);
                    s_Nodes.Add(instance, action.nodes);
                    break;
            }
        }

        public static int[] Get(IMpegInteractivityAction instance)
        {
            int[] nodes;
            if (instance != null && s_Nodes.TryGetValue(instance, out nodes)) return nodes;
            return null;
        }
    }

    /// <summary>
    /// Selects, among the behaviors activated in one frame, those that may run: when several
    /// behaviors affect the same node, only the one with the highest priority value is processed
    /// (Table 42). Equal priorities are resolved in the order of the behaviors array.
    /// </summary>
    internal static class BehaviorArbiter
    {
        public static void Select(List<IMpegInteractivityBehavior> activated, List<IMpegInteractivityBehavior> result)
        {
            result.Clear();
            // Stable insertion sort, highest priority first.
            var ordered = new List<IMpegInteractivityBehavior>(activated.Count);
            for (int i = 0; i < activated.Count; i++)
            {
                int pos = ordered.Count;
                while (pos > 0 && ordered[pos - 1].Priority < activated[i].Priority) pos--;
                ordered.Insert(pos, activated[i]);
            }

            var claimed = new HashSet<int>();
            for (int i = 0; i < ordered.Count; i++)
            {
                int[] nodes = ordered[i].AffectedNodes;
                bool conflict = false;
                if (nodes != null)
                {
                    for (int n = 0; n < nodes.Length; n++)
                    {
                        if (claimed.Contains(nodes[n])) { conflict = true; break; }
                    }
                }
                if (conflict) continue;
                if (nodes != null)
                {
                    for (int n = 0; n < nodes.Length; n++) claimed.Add(nodes[n]);
                }
                result.Add(ordered[i]);
            }
        }
    }
}

namespace GLTFast
{
    /// <summary>
    /// ISO/IEC 23090-14:2024, 8.2.1: a node whose MPEG_node_interactivity has a TRIGGER_COLLISION
    /// that no scene-level TRIGGER_COLLISION references is not used for collision detection, only
    /// by the physics engine. This gives such nodes their collider and rigid body, without targets.
    /// </summary>
    /// <summary>
    /// The interactivity runtime of the loaded scene (8.2): the triggers, actions and behaviors built from
    /// MPEG_scene_interactivity, and the collision detectors of physics-only nodes. It owns every object it creates and
    /// what those objects add to the node game objects, so that it can be disposed and built again, e.g. after a scene
    /// update (MPEG_scene_dynamic).
    /// </summary>
    public static class InteractivityScene
    {
        static readonly List<IMpegInteractivityTrigger> s_Triggers = new List<IMpegInteractivityTrigger>();
        static readonly List<IMpegInteractivityAction> s_Actions = new List<IMpegInteractivityAction>();
        static readonly List<CollisionNodeTrigger> s_PhysicsOnly = new List<CollisionNodeTrigger>();
        static BehaviorController s_Controller;

        /// <summary>The controller that evaluates the behaviors of the scene each physics step.</summary>
        public static BehaviorController Controller
        {
            get
            {
                if (s_Controller == null)
                {
                    s_Controller = new GameObject("BehaviorController").AddComponent<BehaviorController>();
                    s_Controller.Init();
                }
                return s_Controller;
            }
        }

        /// <summary>
        /// Builds the interactivity of a scene (8.2.3): the triggers, then the actions, then the behaviors of its
        /// MPEG_scene_interactivity extension, registered in VirtualSceneGraph under their indices, then the collision
        /// detectors of the nodes whose node-level collision trigger no scene trigger references.
        /// </summary>
        public static void Build(Schema.Root root, Schema.Scene scene)
        {
            var ext = scene?.extensions?.MPEG_scene_interactivity;
            if (ext != null)
            {
                if (ext.triggers != null)
                    for (int i = 0; i < ext.triggers.Length; i++) CreateTrigger(ext.triggers[i], i);
                if (ext.actions != null)
                    for (int i = 0; i < ext.actions.Length; i++) CreateAction(ext.actions[i], i);
                if (ext.behaviors != null)
                    for (int i = 0; i < ext.behaviors.Length; i++) CreateBehavior(ext.behaviors[i], i);
            }
            // 8.2.1: node-level collision triggers not referenced by a scene trigger are for the physics engine only
            PhysicsOnlyNodes.Apply(root, scene, s_PhysicsOnly);
        }

        public static IMpegInteractivityTrigger CreateTrigger(Schema.Trigger trigger, int index)
        {
            GameObject go = new GameObject($"{trigger.type} - {index}");
            IMpegInteractivityTrigger triggerIf = null;
            switch (trigger.type)
            {
                case Schema.TriggerType.TRIGGER_COLLISION: triggerIf = go.AddComponent<CollisionSceneTrigger>(); break;
                case Schema.TriggerType.TRIGGER_PROXIMITY: triggerIf = go.AddComponent<ProximitySceneTrigger>(); break;
                case Schema.TriggerType.TRIGGER_USER_INPUT: triggerIf = go.AddComponent<UserInputSceneTrigger>(); break;
                case Schema.TriggerType.TRIGGER_VISIBILITY: triggerIf = go.AddComponent<VisibilitySceneTrigger>(); break;
            }
            if (triggerIf == null)
            {
                Object.Destroy(go);
                throw new System.NotImplementedException($"Couldn't create trigger, type not recognized: {trigger.type}");
            }
            triggerIf.Init(trigger);
            VirtualSceneGraph.AssignTriggerToIndex(triggerIf, index);
            s_Triggers.Add(triggerIf);
            return triggerIf;
        }

        public static IMpegInteractivityAction CreateAction(Schema.Action action, int index)
        {
            GameObject go = new GameObject($"{action.type} - {index}");
            IMpegInteractivityAction actionIf = null;
            switch (action.type)
            {
                case Schema.ActionType.ACTION_ACTIVATE: actionIf = go.AddComponent<ActionActivate>(); break;
                case Schema.ActionType.ACTION_TRANSFORM: actionIf = go.AddComponent<ActionTransform>(); break;
                case Schema.ActionType.ACTION_BLOCK: actionIf = go.AddComponent<ActionBlock>(); break;
                case Schema.ActionType.ACTION_ANIMATION: actionIf = go.AddComponent<ActionAnimation>(); break;
                case Schema.ActionType.ACTION_MEDIA: actionIf = go.AddComponent<ActionMedia>(); break;
                case Schema.ActionType.ACTION_MANIPULATE: actionIf = go.AddComponent<ActionManipulate>(); break;
                case Schema.ActionType.ACTION_SET_MATERIAL: actionIf = go.AddComponent<ActionSetMaterial>(); break;
                case Schema.ActionType.ACTION_SET_HAPTIC: actionIf = go.AddComponent<ActionSetHaptic>(); break;
                case Schema.ActionType.ACTION_SET_AVATAR: actionIf = go.AddComponent<ActionSetAvatar>(); break;
            }
            if (actionIf == null)
            {
                Object.Destroy(go);
                throw new System.NotImplementedException($"Couldn't create action, type not recognized: {action.type} : {index}");
            }
            actionIf.Init(action);
            ActionAffectedNodes.Register(actionIf, action);
            VirtualSceneGraph.AssignActionToIndex(actionIf, index);
            s_Actions.Add(actionIf);
            return actionIf;
        }

        public static IMpegInteractivityBehavior CreateBehavior(Schema.Behavior bhv, int index)
        {
            var bhvIf = NewBehavior(bhv, index);
            Controller.AddBehavior(bhvIf);
            return bhvIf;
        }

        static IMpegInteractivityBehavior NewBehavior(Schema.Behavior bhv, int index)
        {
            GameObject go = new GameObject($"Behavior - {index}");
            IMpegInteractivityBehavior bhvIf = go.AddComponent<Behavior>();
            bhvIf.InitializeBehavior(bhv);
            VirtualSceneGraph.AssignBehaviorIndexToBehavior(bhvIf, index);
            return bhvIf;
        }

        /// <summary>
        /// After an update that renumbers nodes without changing the interactivity: the running behaviors follow the
        /// new numbering for the nodes they affect (priority arbitration, Table 42). map[old index] = new index.
        /// </summary>
        public static void RemapNodes(int[] nodeMap)
        {
            if (s_Controller == null || s_Controller.Behaviors == null) return;
            foreach (var b in s_Controller.Behaviors)
            {
                var behavior = b as Behavior;
                if (behavior != null) behavior.RemapAffectedNodes(nodeMap);
            }
        }

        /// <summary>Counts of one <see cref="Rebuild"/>, for the diagnostics.</summary>
        public struct RebuildCounts
        {
            public int kept, built, disposed;
        }

        /// <summary>
        /// Applies the interactivity of an updated scene description (8.2.3, Figure 13, "apply the new scene
        /// description"). <paramref name="kept"/> maps the index in the new behaviors array of each on-going behavior
        /// that is still defined to its running instance: it continues with its state, pending delays and launched
        /// plays, and with the trigger and action instances it runs. Every other behavior, and every trigger and
        /// action of the new document, is built from <paramref name="scene"/>; the previous ones that are not kept
        /// are disposed afterwards, so that node components still used (collision detectors, rigid bodies) are not
        /// recreated. <paramref name="nodeMap"/> maps an index of the previous document to the new one (-1: removed).
        /// The collision detectors of the nodes in <paramref name="changedNodes"/> (new indices: nodes whose
        /// MPEG_node_interactivity the update changed) take the new node-level parameters.
        /// </summary>
        public static RebuildCounts Rebuild(Schema.Root root, Schema.Scene scene, IDictionary<int, IMpegInteractivityBehavior> kept, int[] nodeMap, ICollection<int> changedNodes)
        {
            var counts = new RebuildCounts();
            var keptSet = new HashSet<IMpegInteractivityBehavior>(kept.Values);
            var retainedTriggers = new HashSet<IMpegInteractivityTrigger>();
            var retainedActions = new HashSet<IMpegInteractivityAction>();
            foreach (var b in keptSet)
            {
                var behavior = b as Behavior;
                if (behavior == null) continue;
                if (behavior.TriggerInstances != null) foreach (var t in behavior.TriggerInstances) if (t != null) retainedTriggers.Add(t);
                if (behavior.ActionInstances != null) foreach (var a in behavior.ActionInstances) if (a != null) retainedActions.Add(a);
                if (behavior.InterruptActionInstance != null) retainedActions.Add(behavior.InterruptActionInstance);
                behavior.RemapAffectedNodes(nodeMap);
            }

            var oldTriggers = new List<IMpegInteractivityTrigger>(s_Triggers);
            var oldActions = new List<IMpegInteractivityAction>(s_Actions);
            var oldPhysics = new List<CollisionNodeTrigger>(s_PhysicsOnly);
            var oldBehaviors = s_Controller != null && s_Controller.Behaviors != null
                ? new List<IMpegInteractivityBehavior>(s_Controller.Behaviors) : new List<IMpegInteractivityBehavior>();
            s_Triggers.Clear();
            s_Actions.Clear();
            s_PhysicsOnly.Clear();
            VirtualSceneGraph.ClearInteractivity();

            // the new document: triggers, actions, then the behaviors in the order of the array
            var behaviors = new List<IMpegInteractivityBehavior>();
            var ext = scene?.extensions?.MPEG_scene_interactivity;
            if (ext != null)
            {
                if (ext.triggers != null)
                    for (int i = 0; i < ext.triggers.Length; i++)
                    {
                        try { CreateTrigger(ext.triggers[i], i); }
                        catch (System.Exception e) { Debug.LogException(e); }
                    }
                if (ext.actions != null)
                    for (int i = 0; i < ext.actions.Length; i++)
                    {
                        try { CreateAction(ext.actions[i], i); }
                        catch (System.Exception e) { Debug.LogException(e); }
                    }
                if (ext.behaviors != null)
                    for (int i = 0; i < ext.behaviors.Length; i++)
                    {
                        IMpegInteractivityBehavior b;
                        if (kept.TryGetValue(i, out b) && b != null)
                        {
                            VirtualSceneGraph.AssignBehaviorIndexToBehavior(b, i);
                            var mb = b as MonoBehaviour;
                            if (mb != null) mb.gameObject.name = $"Behavior - {i}";
                            behaviors.Add(b);
                            counts.kept++;
                            continue;
                        }
                        try
                        {
                            behaviors.Add(NewBehavior(ext.behaviors[i], i));
                            counts.built++;
                        }
                        catch (System.Exception e) { Debug.LogException(e); }
                    }
            }
            Controller.Replace(behaviors);
            PhysicsOnlyNodes.Apply(root, scene, s_PhysicsOnly);
            if (changedNodes != null && root != null && root.nodes != null)
            {
                foreach (int i in changedNodes)
                {
                    if (i < 0 || i >= root.nodes.Length) continue;
                    var go = VirtualSceneGraph.TryGetGameObjectFromIndex(i);
                    var detector = go != null ? go.GetComponent<CollisionNodeTrigger>() : null;
                    if (detector != null) detector.Reconfigure(NodeInteractivityLookup.Find(root.nodes[i], Schema.TriggerType.TRIGGER_COLLISION));
                }
            }

            // the previous objects: those the kept behaviors run stay owned here, the others are disposed
            foreach (var b in oldBehaviors)
            {
                if (b == null || keptSet.Contains(b)) continue;
                b.Dispose();
                counts.disposed++;
            }
            foreach (var t in oldTriggers)
            {
                if (t == null) continue;
                if (retainedTriggers.Contains(t)) s_Triggers.Add(t);
                else t.Dispose();
            }
            foreach (var a in oldActions)
            {
                if (a == null) continue;
                if (retainedActions.Contains(a)) s_Actions.Add(a);
                else a.Dispose();
            }
            foreach (var d in oldPhysics) if (d != null) d.Release();
            return counts;
        }

        /// <summary>
        /// Disposes every trigger, action and behavior, with what they added to the node game objects, and the
        /// physics-only collision detectors, and forgets them in VirtualSceneGraph. Global physics settings stay.
        /// </summary>
        public static void DisposeAll()
        {
            if (s_Controller != null)
            {
                s_Controller.Dispose();
                s_Controller = null;
            }
            foreach (var t in s_Triggers) if (t != null) t.Dispose();
            s_Triggers.Clear();
            foreach (var a in s_Actions) if (a != null) a.Dispose();
            s_Actions.Clear();
            foreach (var d in s_PhysicsOnly) if (d != null) d.Release();
            s_PhysicsOnly.Clear();
            VirtualSceneGraph.ClearInteractivity();
        }
    }

    internal static class PhysicsOnlyNodes
    {
        public static void Apply(Schema.Root root, Schema.Scene scene, List<CollisionNodeTrigger> created)
        {
            if (root == null || root.nodes == null || scene == null || scene.nodes == null) return;

            var referenced = new HashSet<int>();
            var triggers = scene.extensions?.MPEG_scene_interactivity?.triggers;
            if (triggers != null)
            {
                for (int i = 0; i < triggers.Length; i++)
                {
                    if (triggers[i] == null || triggers[i].type != Schema.TriggerType.TRIGGER_COLLISION || triggers[i].nodes == null) continue;
                    for (int n = 0; n < triggers[i].nodes.Length; n++) referenced.Add(triggers[i].nodes[n]);
                }
            }

            var visited = new HashSet<int>();
            var stack = new Stack<int>();
            foreach (var id in scene.nodes) stack.Push((int)id);
            while (stack.Count > 0)
            {
                int index = stack.Pop();
                if (index < 0 || index >= root.nodes.Length || !visited.Add(index)) continue;
                var node = root.nodes[index];
                if (node.children != null)
                {
                    foreach (var child in node.children) stack.Push((int)child);
                }

                if (referenced.Contains(index)) continue;
                var nodeTrigger = NodeInteractivityLookup.Find(node, Schema.TriggerType.TRIGGER_COLLISION);
                if (nodeTrigger == null) continue;

                GameObject go = VirtualSceneGraph.TryGetGameObjectFromIndex(index);
                if (go == null) continue;
                // a detector that is already there (built for the previous scene description) is shared, so that the
                // rigid body keeps its motion across a scene update
                var detector = go.GetComponent<CollisionNodeTrigger>();
                if (detector == null)
                {
                    detector = go.AddComponent<CollisionNodeTrigger>();
                    detector.InitExtension(nodeTrigger);
                }
                detector.Acquire();
                created.Add(detector);
            }
        }
    }
}
