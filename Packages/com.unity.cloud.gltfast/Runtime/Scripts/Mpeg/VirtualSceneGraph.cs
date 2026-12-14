/*
* Copyright (c) 2023 InterDigital
* Licensed under the License terms of 5GMAG software (the "License").
* You may not use this file except in compliance with the License.
* You may obtain a copy of the License at https://www.5g-mag.com/license .
* Unless required by applicable law or agreed to in writing, software distributed under the License is
* distributed on an "AS IS" BASIS,
* WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
* See the License for the specific language governing permissions and limitations under the License.
*/

using System;
using System.Collections.Generic;
using UnityEngine;

namespace GLTFast
{
    using Animation = UnityEngine.Animation;

    /// <summary>
    /// Helper class that maps glTF entities to Unity ones
    /// </summary>
    public static class VirtualSceneGraph
    {
        /// TODO: The use of static members makes it impossible to instantiate multiple glTF assets simultaneously
        private static CustomDictionary<int, GameObject> m_NodeGameObject
            = new CustomDictionary<int, GameObject>();

        private static CustomDictionary<int, UnityEngine.Mesh> m_MeshIndexMesh
            = new CustomDictionary<int, UnityEngine.Mesh>();

        private static CustomDictionary<int, UnityEngine.Material> m_MaterialIndexMaterial
            = new CustomDictionary<int, UnityEngine.Material>();

        private static CustomDictionary<int, UnityEngine.Texture2D> m_TextureIndexTexture
            = new CustomDictionary<int, UnityEngine.Texture2D>();

        private static Transform sceneTransform;
        private static CustomDictionary<int, AnimationClip> m_AnimationIndexAnimationClip
            = new CustomDictionary<int, AnimationClip>();

        private static CustomDictionary<string, Animation> m_AnimationIndexAnimation
            = new CustomDictionary<string, Animation>();

        private static CustomDictionary<int, UnityEngine.Camera> m_CameraIndexCamera
            = new CustomDictionary<int, UnityEngine.Camera>();

        private static CustomDictionary<int, IMpegInteractivityBehavior> m_BehaviorIndexBehavior
            = new CustomDictionary<int, IMpegInteractivityBehavior>();

        private static CustomDictionary<int, IMpegInteractivityTrigger> m_TriggerIndexTrigger
            = new CustomDictionary<int, IMpegInteractivityTrigger>();

        private static CustomDictionary<int, IMpegInteractivityAction> m_ActionIndexAction
            = new CustomDictionary<int, IMpegInteractivityAction>();

        private static CustomDictionary<int, IMpegTrackable> m_TrackableIndexTrackable
            = new CustomDictionary<int, IMpegTrackable>();
        private static CustomDictionary<int, IMpegAnchor>    m_AnchorIndexAnchor 
            = new CustomDictionary<int, IMpegAnchor>();
        private static CustomDictionary<int, Schema.MpegAnchorObject> m_AnchorObjectIndexAnchorObject
            = new CustomDictionary<int, Schema.MpegAnchorObject>();

        private static CustomDictionary<int, MediaPlayer> m_MediaIndexMediaPlayer
            = new CustomDictionary<int, MediaPlayer>();

        public static Schema.Root root;

        public static void SetRoot(Schema.Root _root)
        {
            root = _root;
        }

        // Nodes and game objects
        public static void AssignGameObjectToNode(int nodeIndex, GameObject item, int node)
        {
            m_NodeGameObject.Add(nodeIndex, node, item);
        }

        /// <summary>
        /// Replaces the node to game object map: node index to the game object that represents it. Used after a scene
        /// update (MPEG_scene_dynamic) adds, removes or renumbers nodes, so that lookups by node index or by game object
        /// reflect the live scene. Game objects of removed nodes are dropped from the map.
        /// </summary>
        public static void ReplaceNodeGameObjects(IEnumerable<KeyValuePair<int, GameObject>> nodes)
        {
            m_NodeGameObject.ClearAll();
            foreach (var kv in nodes)
            {
                if (kv.Value != null) m_NodeGameObject.Add(kv.Key, kv.Key, kv.Value);
            }
        }

        public static Schema.Node GetNodeFromNodeIndex(int node)
        {
            return root.nodes[node];
        }

        public static Schema.Node GetNodeFromGameObject(GameObject go)
        {
            int nodeIndex = GetNodeIndexFromGameObject(go);
            return root.nodes[nodeIndex];
        }

        public static int GetNodeIndexFromGameObject(GameObject go)
        {
            return m_NodeGameObject.GetKeyFromValue(go);
        }

        public static GameObject GetGameObjectFromIndex(int node)
        {
            return m_NodeGameObject.GetValueFromKey(node);
        }

        /// <summary>True when the game object was created for a glTF node.</summary>
        public static bool IsNodeGameObject(GameObject go)
        {
            return go != null && m_NodeGameObject.values.IndexOf(go) >= 0;
        }

        public static int GetNodeCount()
        {
            return m_NodeGameObject.values.Count;
        }

        public static GameObject[] GetGameObjectsFromIndexes(int[] nodes)
        {
            GameObject[] targets = new GameObject[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                targets[i] = GetGameObjectFromIndex(nodes[i]);
            }
            return targets;
        }

        // Mesh indexes and meshes

        public static void AssignMeshToMeshIndex(int meshIndex, UnityEngine.Mesh mesh)
        {
            m_MeshIndexMesh.Add(meshIndex, meshIndex, mesh);
        }

        /// <summary>
        /// The Unity mesh of the first primitive of the glTF mesh, or null when that mesh is not
        /// part of the instantiated scene. Meshes are registered by primitive index.
        /// </summary>
        public static UnityEngine.Mesh TryGetMeshOfGltfMesh(int gltfMeshIndex)
        {
            if (root == null || root.meshes == null || gltfMeshIndex < 0 || gltfMeshIndex >= root.meshes.Length) return null;
            int primitiveIndex = 0;
            for (int i = 0; i < gltfMeshIndex; i++)
            {
                var prims = root.meshes[i].primitives;
                primitiveIndex += prims != null ? prims.Length : 0;
            }
            int at = m_MeshIndexMesh.keys.IndexOf(primitiveIndex);
            return at < 0 ? null : m_MeshIndexMesh.values[at];
        }

        /// <summary>
        /// Set by the importer for the scene being instantiated: the Unity meshes of all primitives of a glTF mesh,
        /// whether or not a node uses that mesh.
        /// </summary>
        public static System.Func<int, UnityEngine.Mesh[]> MeshPrimitiveMeshesProvider;

        /// <summary>
        /// The Unity meshes of every primitive of the glTF mesh (an empty array when the mesh does not exist).
        /// Works for meshes that no node references.
        /// </summary>
        public static UnityEngine.Mesh[] GetMeshesOfGltfMesh(int gltfMeshIndex)
        {
            UnityEngine.Mesh[] result = MeshPrimitiveMeshesProvider != null ? MeshPrimitiveMeshesProvider(gltfMeshIndex) : null;
            if (result == null)
            {
                // No provider: only the meshes that a node uses are known
                UnityEngine.Mesh used = TryGetMeshOfGltfMesh(gltfMeshIndex);
                result = used != null ? new UnityEngine.Mesh[] { used } : new UnityEngine.Mesh[0];
            }
            return result;
        }

        public static UnityEngine.Mesh GetMeshFromIndex(int mesh_index)
        {
            return m_MeshIndexMesh.GetValueFromKey(mesh_index);
        }

        // Material indexes and materials
        public static void AssignMaterialIndexToMaterial(int materialIndex, UnityEngine.Material mat)
        {
            m_MaterialIndexMaterial.Add(materialIndex, materialIndex, mat);
        }

        public static UnityEngine.Material GetMaterialFromIndex(int materialIndex)
        {
            return m_MaterialIndexMaterial.GetValueFromKey(materialIndex);
        }

        // Texture indexes and textures
        public static void AssignTextureIndexToTexture(int textureIndex, UnityEngine.Texture2D tex)
        {
            m_TextureIndexTexture.Add(textureIndex, textureIndex, tex);
        }

        public static UnityEngine.Texture2D GetTextureFromIndex(int textureIndex)
        {
            return m_TextureIndexTexture.GetValueFromKey(textureIndex);
        }

        public static void AssignAnimationIndexToAnimationClip(int animationIndex, AnimationClip animation)
        {
            m_AnimationIndexAnimationClip.Add(animationIndex, animationIndex, animation);
        }

        public static void AssignSceneTransform(Transform _sceneTransform)
        {
            sceneTransform = _sceneTransform;
        }

        public static Transform GetSceneTransform()
        {
            return sceneTransform;
        }

        public static AnimationClip GetAnimationClipFromIndex(int animationIndex)
        {
            return m_AnimationIndexAnimationClip.GetValueFromKey(animationIndex);
        }

        public static void AssignAnimationIndexToAnimation(int animationIndex, string clipIndex, Animation animation)
        {
            m_AnimationIndexAnimation.Add(animationIndex, clipIndex, animation);
        }

        public static Animation[] GetAllAnimations()
        {
            return m_AnimationIndexAnimation.GetAllValues();
        }

        public static Animation GetAnimationFromClipIndex(int animationIndex)
        {
            AnimationClip clip = GetAnimationClipFromIndex(animationIndex);
            Animation anim = m_AnimationIndexAnimation.GetValueFromKey(clip.name);
            return anim;
        }
        public static void AssignCameraIndexToCamera(int cameraNode, UnityEngine.Camera camera)
        {
            m_CameraIndexCamera.Add(cameraNode, cameraNode, camera);
        }
        public static UnityEngine.Camera GetCameraByIndex(int cameraNode)
        {
            return m_CameraIndexCamera.GetValueFromKey(cameraNode);
        }

        public static IMpegInteractivityBehavior GetBehaviorByIndex(int index)
        {
            return m_BehaviorIndexBehavior.GetValueFromKey(index);
        }

        /// <summary>The behavior registered under an index, or null when there is none (no error is logged).</summary>
        public static IMpegInteractivityBehavior TryGetBehaviorByIndex(int index)
        {
            int i = m_BehaviorIndexBehavior.keys.IndexOf(index);
            return i >= 0 ? m_BehaviorIndexBehavior.values[i] : null;
        }

        /// <summary>The game object of a node index, or null when the node has none (no error is logged).</summary>
        public static GameObject TryGetGameObjectFromIndex(int node)
        {
            int i = m_NodeGameObject.keys.IndexOf(node);
            return i >= 0 ? m_NodeGameObject.values[i] : null;
        }

        /// <summary>Forgets the triggers, actions and behaviors of the scene (InteractivityScene.DisposeAll).</summary>
        internal static void ClearInteractivity()
        {
            m_TriggerIndexTrigger.ClearAll();
            m_ActionIndexAction.ClearAll();
            m_BehaviorIndexBehavior.ClearAll();
        }

        public static void AssignBehaviorIndexToBehavior(IMpegInteractivityBehavior bhv, int index)
        {
            m_BehaviorIndexBehavior.Add(index, index, bhv);
        }

        public static IMpegInteractivityBehavior[] GetBehaviors()
        {
            return m_BehaviorIndexBehavior.values.ToArray();
        }

        internal static void AssignTriggerToIndex(IMpegInteractivityTrigger trigger, int index)
        {
            m_TriggerIndexTrigger.Add(index, index, trigger);
        }

        public static IMpegInteractivityTrigger GetTriggerFromIndex(int index)
        {
            return m_TriggerIndexTrigger.GetValueFromKey(index);
        }

        internal static void AssignActionToIndex(IMpegInteractivityAction action, int index)
        {
            m_ActionIndexAction.Add(index, index, action);
        }

        public static IMpegInteractivityAction GetActionFromIndex(int index)
        {
            return m_ActionIndexAction.GetValueFromKey(index);
        }

        public static IMpegInteractivityAction[] GetActions()
        {
            return m_ActionIndexAction.GetAllValues();
        }

        internal static void AssignTrackableToIndex(IMpegTrackable track, int index)
        {
            m_TrackableIndexTrackable.Add(index, index, track);
        }
        public static IMpegTrackable GetTrackableFromIndex(int index)
        {
            return m_TrackableIndexTrackable.GetValueFromKey(index);
        }
        internal static void AssignAnchorToIndex(IMpegAnchor anch, int index)
        {
            m_AnchorIndexAnchor.Add(index, index, anch);
        }
        public static IMpegAnchor GetAnchorFromIndex(int index)
        {
            return m_AnchorIndexAnchor.GetValueFromKey(index);
        }
        internal static void AssignAnchorObjectToIndex(Schema.MpegAnchorObject anchorOb, int index)
        {
            m_AnchorObjectIndexAnchorObject.Add(index, index, anchorOb);
        }
        public static Schema.MpegAnchorObject GetAnchorObjectFromIndex(int index)
        {
            return m_AnchorObjectIndexAnchorObject.GetValueFromKey(index);
        }
        public static int GetAnchorObjectCount()
        {
            return m_AnchorObjectIndexAnchorObject.values.Count;
        }
        public static List<int> GetAnchorObjectKeys()
        {
            return m_AnchorObjectIndexAnchorObject.keys;
        }

#if MAF_MEDIA_PIPELINES
        public static int GetMediaPlayerCount()
        {
            return m_MediaIndexMediaPlayer.values.Count;
        }

        public static void AssignMediaPlayerToIndex(MediaPlayer mediaPlayer, int index)
        {
            m_MediaIndexMediaPlayer.Add(index, index, mediaPlayer);
        }

        public static MediaPlayer GetMediaPlayerFromMediaIndex(int index)
        {
            return m_MediaIndexMediaPlayer.GetValueFromKey(index); ;
        }

        /*
        public static MediaPlayer[] GetAllMediaPlayers()
        {
            return m_AnchorObjectIndexAnchorObject.GetAllValues();
        }
        */
        
        public static List<MediaPlayer> GetAllMediaPlayers()
        {
            return m_MediaIndexMediaPlayer.values;
        }
#endif

        public static void ResetAll()
        {
            root = null;
            sceneTransform = null;
            MeshPrimitiveMeshesProvider = null;
            
            m_ActionIndexAction.ClearAll();
            m_TriggerIndexTrigger.ClearAll();
            m_BehaviorIndexBehavior.ClearAll();
            m_CameraIndexCamera.ClearAll();
            m_AnimationIndexAnimation.ClearAll();
            m_AnimationIndexAnimationClip.ClearAll();
            m_TextureIndexTexture.ClearAll();
            m_MaterialIndexMaterial.ClearAll();
            m_MeshIndexMesh.ClearAll();
            m_NodeGameObject.ClearAll();
            m_TrackableIndexTrackable.ClearAll();
            m_AnchorIndexAnchor.ClearAll();
            m_AnchorObjectIndexAnchorObject.ClearAll();
            m_MediaIndexMediaPlayer.ClearAll();
        }
    }

    public class CustomDictionary<T, U>
    {
        // Store the index of each scene description entities (considered as an ID)
        public List<int> indexes;

        // Store the scene description entities
        public List<T> keys;

        // Store the game engine entities
        public List<U> values;

        public CustomDictionary()
        {
            indexes = new List<int>();
            keys = new List<T>();
            values = new List<U>();
        }

        public void Remove(int index)
        {
            // Remove index, keys and value from the list
            indexes.RemoveAt(index);
            keys.RemoveAt(index);
            values.RemoveAt(index);
        }

        public void Add(int index, T key, U value)
        {
            indexes.Add(index);
            keys.Add(key);
            values.Add(value);
        }

        internal T GetKeyFromValue(U item)
        {
            int index = values.IndexOf(item);
            return keys[index];
        }

        internal U GetValueFromKey(T item)
        {
            int index = keys.IndexOf(item);
            if(index == -1)
            {
                Debug.LogError($"Failed getting value from key: {item}");
            }
            return values[index];
        }

        internal U[] GetAllValues()
        {
            return values.ToArray();
        }

        public void ClearAll()
        {
            indexes.Clear();
            values.Clear();
            keys.Clear();
        }
    }
}