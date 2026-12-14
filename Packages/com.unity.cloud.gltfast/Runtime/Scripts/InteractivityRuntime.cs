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
            GameObject go = new GameObject($"Behavior - {index}");
            IMpegInteractivityBehavior bhvIf = go.AddComponent<Behavior>();
            bhvIf.InitializeBehavior(bhv);
            Controller.AddBehavior(bhvIf);
            VirtualSceneGraph.AssignBehaviorIndexToBehavior(bhvIf, index);
            return bhvIf;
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
                if (go == null || go.GetComponent<CollisionNodeTrigger>() != null) continue;
                var detector = go.AddComponent<CollisionNodeTrigger>();
                detector.InitExtension(nodeTrigger);
                detector.Acquire();
                created.Add(detector);
            }
        }
    }
}
