/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Nils Duval (MotionSpell)
 * Copyright: (C) 2025 MotionSpell
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

namespace GLTFast 
{
    using GLTFast;
    using Addons;
    using System;
    using System.Threading.Tasks;
    using System.Collections.Generic;
    using UnityEngine;

    public class MpegGltfImport
    {
        GltfImport m_GltfImport;

        /// <summary>The importer of the loaded document (null before loading).</summary>
        public GltfImport Import => m_GltfImport;

        public MpegGltfImport (){
            ImportAddonRegistry.RegisterImportAddon(new MpegAddon());
        }
        
        public async Task<bool> LoadGltfAsync(string filePath)
        {
            Uri path = new Uri(filePath, UriKind.RelativeOrAbsolute);
                
            if (!path.IsAbsoluteUri){
                path = new Uri(System.IO.Directory.GetCurrentDirectory()+"/"+path);
            }

            try
            {
                m_GltfImport = new GltfImport(logger: new WarningLogger());
                bool res = await m_GltfImport.Load(path);
                ReportMissingFiles(path, res);
                return res;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return false;
            }
        }

        /// <summary>
        /// The errors and warnings of glTFast (a buffer or texture that could not be read, an unsupported extension), in the log.
        /// Its information messages are left out.
        /// </summary>
        class WarningLogger : Logging.ICodeLogger
        {
            public void Error(Logging.LogCode code, params string[] messages) { Debug.LogError("glTFast: " + Logging.LogMessages.GetFullMessage(code, messages)); }
            public void Warning(Logging.LogCode code, params string[] messages) { Debug.LogWarning("glTFast: " + Logging.LogMessages.GetFullMessage(code, messages)); }
            public void Info(Logging.LogCode code, params string[] messages) { }
            public void Log(LogType logType, Logging.LogCode code, params string[] messages)
            {
                if (logType == LogType.Error || logType == LogType.Exception) Error(code, messages);
                else if (logType == LogType.Warning) Warning(code, messages);
            }
            public void Error(string message) { Debug.LogError("glTFast: " + message); }
            public void Warning(string message) { Debug.LogWarning("glTFast: " + message); }
            public void Info(string message) { }
        }

        /// <summary>
        /// Names the local files that the document refers to and that do not exist: buffers and images, which make the load fail,
        /// and the MPEG_media sources, whose media pipeline cannot start without them (a media source given in the app may
        /// replace them, so these are warnings).
        /// </summary>
        void ReportMissingFiles(Uri documentUri, bool loaded)
        {
            if (!documentUri.IsFile) return;
            var root = m_GltfImport?.GetSourceRoot();
            if (root == null) return;
            int missing = 0;
            void Check(string uri, string what, bool error)
            {
                if (string.IsNullOrEmpty(uri) || uri.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return;
                Uri full;
                try { full = new Uri(documentUri, uri); } catch { return; }
                if (!full.IsFile) return;
                string local = Uri.UnescapeDataString(full.LocalPath);
                int fragment = local.IndexOf('#');
                if (fragment >= 0) local = local.Substring(0, fragment);
                if (System.IO.File.Exists(local)) return;
                missing++;
                string text = "glTF: missing file for " + what + ": " + uri + " (" + local + ")";
                if (error) Debug.LogError(text); else Debug.LogWarning(text);
            }
            var buffers = root.Buffers;
            if (buffers != null) for (int i = 0; i < buffers.Count; i++) Check(buffers[i].uri, "buffer " + i, true);
            var images = root.Images;
            if (images != null) for (int i = 0; i < images.Count; i++) Check(images[i].uri, "image " + i, true);
            var media = root.Extensions?.MPEG_media?.media;
            if (media != null)
                for (int m = 0; m < media.Length; m++)
                {
                    var alternatives = media[m]?.alternatives;
                    if (alternatives == null) continue;
                    for (int a = 0; a < alternatives.Length; a++) Check(alternatives[a]?.uri, "MPEG_media " + m + " alternative " + a, false);
                }
            if (!loaded && missing == 0) Debug.LogError("glTF: " + documentUri + " did not load; every file it refers to exists, see the glTFast messages above");
        }

        public bool IsImplicitXrPassthrough()
        {
            var gltfRoot = m_GltfImport.GetSourceRoot();
            if (gltfRoot.Extensions != null && 
                gltfRoot.Extensions.MPEG_anchor != null &&
                gltfRoot.Extensions.MPEG_anchor.trackables != null)
            {
                if(gltfRoot.Extensions.MPEG_anchor.trackables != null)
                {
                    Schema.Trackable[] trackables = gltfRoot.Extensions.MPEG_anchor.trackables;
                    for(int i = 0; i < trackables.Length; i++)
                    {
                        Schema.Trackable trackable = gltfRoot.Extensions.MPEG_anchor.trackables[i];
                        switch (trackable.type ){
                            case Schema.TrackableType.TRACKABLE_FLOOR:
                            // case Schema.TrackableType.TRACKABLE_VIEWER:
                            // case Schema.TrackableType.TRACKABLE_CONTROLLER:
                            case Schema.TrackableType.TRACKABLE_PLANE:
                            case Schema.TrackableType.TRACKABLE_MARKER_2D:
                            case Schema.TrackableType.TRACKABLE_MARKER_3D:
                            // case Schema.TrackableType.TRACKABLE_MARKER_GEO:
                            // case Schema.TrackableType.TRACKABLE_APPLICATION:
                                return true;
                        }
                    }
                }
            }
            return false;
        }

        public async Task<bool> InstantiateMainSceneAsync(Transform parent)
        {
            try
            {
                await m_GltfImport.InstantiateMainSceneAsync(parent);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return false;
            }
        }

        public void Dispose() {
            m_GltfImport.Dispose();
        }

        public class MpegAddon : ImportAddon<MpegAddonInstance> { }
        public class MpegAddonInstance : ImportAddonInstance
        {
            GltfImport m_GltfImport;
            MpegInstantiatorAddon m_goInstantiatorAddon;

            public override void Dispose() {
                if (m_goInstantiatorAddon != null){
                    m_goInstantiatorAddon.Dispose();
                }
            }

            public override void Inject(GltfImportBase gltfImport)
            {
                m_GltfImport = (GltfImport)gltfImport;
                gltfImport.AddImportAddonInstance(this);
            }

            public override void Inject(IInstantiator instantiator)
            {
                var goInstantiator = instantiator as GameObjectInstantiator;
                if (goInstantiator == null){
                    return;
                }
                // A single addon for all MPEG extensions, could be split into multiple instantiator addons ?
                m_goInstantiatorAddon = new MpegInstantiatorAddon(m_GltfImport, goInstantiator);
            }

            public override bool SupportsGltfExtension(string extensionName)
            {
                // extension parsing/serialization is currently implemented in Schema
                switch (extensionName)
                {
                    case GLTFast.ExtensionName.SceneInteractivity:
                    case GLTFast.ExtensionName.NodeInteractivity:
                    case GLTFast.ExtensionName.Anchor:
                    case GLTFast.ExtensionName.Media:
                    case GLTFast.ExtensionName.BufferCircular:
                    case GLTFast.ExtensionName.AccessorTimed:
                    case GLTFast.ExtensionName.TextureVideo:
                    case GLTFast.ExtensionName.SamplerYCbCr:
                    case GLTFast.ExtensionName.SpatialAudio:
                    case GLTFast.ExtensionName.Haptic:
                    case GLTFast.ExtensionName.HapticMaterial:
                    // scene level extensions, lighting and avatar
                    case GLTFast.ExtensionName.MpegAnimationTiming:
                    case GLTFast.ExtensionName.MpegSceneDynamic:
                    case GLTFast.ExtensionName.MpegViewportRecommended:
                    case GLTFast.ExtensionName.MpegMeshLinking:
                    case GLTFast.ExtensionName.MpegLightsPunctual:
                    case GLTFast.ExtensionName.MpegLightsTextureBased:
                    case GLTFast.ExtensionName.MpegNodeAvatar:
                    // G.1.1: a player without V3C reconstruction requests the raw data of the primitive attributes
                    case GLTFast.ExtensionName.MpegPrimitiveV3C:
                        return true;
                    
                    default:
                        return false;
                }
            }
        }
    }

    /// <summary>
    /// Class <c>MpegInstantiatorAddon</c> Instantiation of MPEG_ glTF extensions.
    /// </summary>
    public class MpegInstantiatorAddon 
    {
        GltfImport m_GltfImport;
        GameObjectInstantiator m_Instantiator;

        public MpegInstantiatorAddon(GltfImport gltfImport, GameObjectInstantiator instantiator)
        {
            m_GltfImport = gltfImport;
            m_Instantiator = instantiator;
            m_Instantiator.NodeCreated += OnNodeCreated;
            m_Instantiator.MeshAdded += OnMeshAdded;
            m_Instantiator.EndSceneCompleted += OnEndSceneCompleted;
        }

        void OnEndSceneCompleted()
        {
            try
            {
                UpdateVirtualSceneGraph();
                var scene = m_GltfImport.GetSourceScene(m_GltfImport.DefaultSceneIndex ?? 0);
                if (scene != null){
                    ConfigurePhysics(scene);
                    ProcessMpegSceneInteractivityExtension(scene);
                    // 8.2.1: node-level collision triggers not referenced by a scene trigger are for the physics engine only
                    PhysicsOnlyNodes.Apply(m_GltfImport.GetSourceRoot(), scene);
                    // Annex G.3.4: haptic media with autoplay or startTime is rendered without an action
                    HapticMediaStarter.Apply(m_GltfImport.GetSourceRoot());
                    ProcessMpegAnchorExtension(scene);
#if MAF_MEDIA_PIPELINES
                    ProcessMpegMediaExtensions(scene);
#endif
                    MpegSceneExtensionsRuntime.OnSceneInstantiated(m_GltfImport, m_GltfImport.GetSourceRoot(), m_GltfImport.DefaultSceneIndex ?? 0);
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }            
            m_Instantiator.NodeCreated -= OnNodeCreated;
            m_Instantiator.MeshAdded -= OnMeshAdded;

        }

        /// <summary>Solver iterations when the scene recommends high precision physics (Table 32 states no value).</summary>
        public static int HighPrecisionSolverIterations = 16, HighPrecisionSolverVelocityIterations = 4;

        // Table 32: bounce threshold, high precision physics, gravity and the recommended physics frame rate of the scene
        // (defaults when the extension is absent)
        void ConfigurePhysics(Schema.Scene scene)
        {
            // Collider and visibility meshes may be meshes that no node uses
            VirtualSceneGraph.MeshPrimitiveMeshesProvider = m_GltfImport.GetMeshPrimitiveMeshes;
            var sceneInteractivity = scene.extensions?.MPEG_scene_interactivity;
            Physics.bounceThreshold = sceneInteractivity != null ? sceneInteractivity.bounceThreshold : 1f;
            bool highPrecision = sceneInteractivity != null && sceneInteractivity.recommendedPhysicsHighPrecision;
            // Table 32 gives no number for "a more deterministic and precise physic simulation": the solver iterations used are an
            // implementation setting, overridable here (Unity's own defaults are 6 and 1)
            Physics.defaultSolverIterations = highPrecision ? HighPrecisionSolverIterations : 6;
            Physics.defaultSolverVelocityIterations = highPrecision ? HighPrecisionSolverVelocityIterations : 1;
            Physics.gravity = new Vector3(0f, sceneInteractivity != null ? sceneInteractivity.gravity : -9.81f, 0f);
            Time.fixedDeltaTime = sceneInteractivity != null && sceneInteractivity.recommendedPhysicsFrameRate > 0f
                ? 1f / sceneInteractivity.recommendedPhysicsFrameRate : 0.02f;
        }

        void OnNodeCreated(
            uint nodeIndex, 
            GameObject gameObject
        ){
            VirtualSceneGraph.AssignGameObjectToNode((int)nodeIndex, gameObject, (int)nodeIndex);

            var gltfRoot = m_GltfImport.GetSourceRoot();

            if (VirtualSceneGraph.root != gltfRoot){
                //// IDCC
                VirtualSceneGraph.SetRoot(gltfRoot);
            }

            Schema.NodeBase node = m_GltfImport.GetSourceNode((int)nodeIndex); // as GLTFast.Newtonsoft.Schema.Node;

            if (node.Extensions?.MPEG_audio_spatial != null){
                
                Schema.MpegAudioSpatial ext = node.Extensions.MPEG_audio_spatial;

                if (ext.sources != null && (ext.sources.Length > 0))
                {
                    CreateSpatialAudioSources(gameObject, node);
                }
                if (ext.listener != null && (ext.listener.id >= 0))
                {
                    CreateNodeAudioListener(gameObject);
                }
                if (ext.reverbs != null)
                {
                    Debug.LogWarningFormat("spatial audio reverbs definition is expected on root");
                }
            }

            if (node.Extensions?.MPEG_anchor != null)
            {
                Schema.MpegAnchorObject mpegAnchor = node.Extensions.MPEG_anchor;
                // Initialized at -1 to prevent instantiation of the MPEG_anchor by the parser
                if(mpegAnchor.anchor != -1)
                {
                    Debug.Log("Read node.Extensions");
                    // now retrieve index in VirtualSceneGraph
                    VirtualSceneGraph.AssignAnchorObjectToIndex(mpegAnchor, (int)nodeIndex);
                }
            }
            
            if(node.Extensions?.MPEG_node_interactivity != null) 
            {
                Debug.Log("Read node.extension == MPEG_node_interactivity");
            }
        }

        void UpdateVirtualSceneGraph(){

            for (var i = 0; i < m_GltfImport.TextureCount; i++)
            {
                Texture2D tex = m_GltfImport.GetTexture(i);
                if (tex != null){
                    VirtualSceneGraph.AssignTextureIndexToTexture(i, tex);
                }
            }

            for (var i = 0; i < m_GltfImport.MaterialCount; i++)
            {
                UnityEngine.Material mat = m_GltfImport.GetMaterial(i);
                if (mat != null){
                    VirtualSceneGraph.AssignMaterialIndexToMaterial(i, mat);
                }
            }

#if UNITY_ANIMATION
            AnimationClip[] animationClips = m_GltfImport.GetAnimationClips();
            if (animationClips != null){
                for (var i = 0; i < animationClips.Length; i++) {
                    VirtualSceneGraph.AssignAnimationIndexToAnimationClip(i, animationClips[i]);
                }
            }
#endif

        }

        void ProcessMpegSceneInteractivityExtension(Schema.Scene scene){

            //// IDCC
            if (scene.extensions.MPEG_scene_interactivity != null)
            {
                Schema.MpegSceneInteractivity mpegSceneInteractivity = scene.extensions.MPEG_scene_interactivity;
                if (mpegSceneInteractivity.triggers != null)
                {
                    // Create triggers
                    for (int i = 0; i < mpegSceneInteractivity.triggers.Length; i++)
                    {
                        Schema.Trigger trig = scene.extensions.MPEG_scene_interactivity.triggers[i];
                        AddMPEGInteractivityTrigger(trig, i);
                    }
                }
                if (mpegSceneInteractivity.actions != null)
                {
                    // Create actions
                    for (int i = 0; i < mpegSceneInteractivity.actions.Length; i++)
                    {
                        Schema.Action act = scene.extensions.MPEG_scene_interactivity.actions[i];
                        AddMPEGInteractivityAction(act, i);
                    }
                }
                if(mpegSceneInteractivity.behaviors != null)
                {
                    // Create behaviors
                    for (int i = 0; i < mpegSceneInteractivity.behaviors.Length; i++)
                    {
                        Schema.Behavior bhv = scene.extensions.MPEG_scene_interactivity.behaviors[i];
                        AddMPEGInteractivityBehavior(bhv, i);
                    }
                }
            }
        }

        void OnMeshAdded(
                GameObject gameObject,
                uint nodeIndex,
                string meshName,
                MeshResult meshResult,
                uint[] joints = null,
                uint? rootJoint = null,
                float[] morphTargetWeights = null,
                int meshNumeration = 0
        ){
            //// IDCC
            VirtualSceneGraph.AssignMeshToMeshIndex(meshResult.meshIndex, meshResult.mesh);
        }
 

        void ProcessMpegAnchorExtension(Schema.Scene scene){

            var gltfRoot = m_GltfImport.GetSourceRoot();

            if (gltfRoot.Extensions == null || gltfRoot.Extensions.MPEG_anchor == null){
                return;
            }

            //// IDCC
            if (gltfRoot.Extensions.MPEG_anchor.trackables != null
                || gltfRoot.Extensions.MPEG_anchor.anchors != null)
            {
                
                Schema.MpegAnchor MPEG_anchor = gltfRoot.Extensions.MPEG_anchor;
                if(MPEG_anchor.trackables != null)
                {
                    // Create trackables
                    for(int i = 0; i < MPEG_anchor.trackables.Length; i++)
                    {
                        AddMPEGTrackables(MPEG_anchor.trackables[i], i);
                    }
                }
                if(MPEG_anchor.anchors != null)
                {
                    // Create anchors
                    for (int i = 0; i < MPEG_anchor.anchors.Length; i++)
                    {
                        AddMPEGAnchor(MPEG_anchor.anchors[i], i);
                    }
                }
            }


            // Extension at scene level
            // -1 trick to know if the class has been instantiated by the parser
            // Can't be null
            if (scene.extensions?.MPEG_anchor != null)
            {
                Schema.MpegAnchorObject mpegAnchor = scene.extensions.MPEG_anchor;
                if(mpegAnchor.anchor != -1)
                {
                    Debug.Log("Read scene.extensions");
                    // Now retrieve index in VirtualSceneGraph
                    IMpegAnchor anchor = VirtualSceneGraph.GetAnchorFromIndex(mpegAnchor.anchor);
                
                    // Get Anchor to retrieve trackable
                    var index = anchor.GetTrackableIndex();
                    Debug.Log("index of anchor: "+index);
                
                    var track = VirtualSceneGraph.GetTrackableFromIndex(index);
                
                    if(track == null){
                        Debug.LogError("Error No trackable");
                    } else {
                        Debug.Log("Type Trackable: "+track.GetType());
                        track.Init();
                    }                
                    //Now attach all root nodes to anchor.
                    uint[]nodes = scene.nodes;
                    for(int i = 0; i < nodes.Length;i++)
                    {
                        var node = VirtualSceneGraph.GetGameObjectFromIndex((int)nodes[i]);
                        anchor.AttachNodeToAnchor(node);
                    }
                    anchor.SetUp();     
                }         
            }

            // Anchor detection
            if(VirtualSceneGraph.GetAnchorObjectCount() > 0)
            {
                Debug.Log("Read node.Extensions");
                foreach(int key in VirtualSceneGraph.GetAnchorObjectKeys())
                {
                    Schema.MpegAnchorObject anc = VirtualSceneGraph.GetAnchorObjectFromIndex(key);
                    IMpegAnchor anchor = VirtualSceneGraph.GetAnchorFromIndex(anc.anchor);
                    // Get Anchor to retrieve trackable
                    var index = anchor.GetTrackableIndex();
                    Debug.Log("Index of Anchor in array: "+index);
                    var track = VirtualSceneGraph.GetTrackableFromIndex(index);
                    if(track == null){
                        Debug.LogError("No trackable");
                    } else {
                        Debug.Log(" Trackable Type: "+track.GetType());
                        track.Init();
                    }
                    var nodeGO = VirtualSceneGraph.GetGameObjectFromIndex(key);
                    anchor.AttachNodeToAnchor(nodeGO);
                    anchor.SetUp();
                }
            }
        }

#if MAF_MEDIA_PIPELINES

        private static int GetBufferSourceMediaIndex(Schema.Root root, int bufferId)
        {
            return root.buffers[bufferId].extensions.MPEG_buffer_circular.media;
        }

        public (int MediaIdx, VideoTexture Texture) CreateVideoTexture(int i)
        {
            Schema.Root root = m_GltfImport.GetSourceRoot();
            var tex = (Schema.Texture)m_GltfImport.GetSourceTexture(i);
            Texture2D tex2D = m_GltfImport.GetTexture(i);
            if (tex == null)
                throw new Exception("invalid texture index");
                
            var texExt = tex.Extensions.MPEG_texture_video;
            Schema.Accessor acc = root.accessors[texExt.accessor];
            Schema.MpegAccessorTimed extAccessor = acc.extensions?.MPEG_accessor_timed;
            if (extAccessor == null)
            {
                throw new Exception("MPEG_texture_video.accessor must refer to an accessor with the MPEG_accessor_timed extension");
            }

            Schema.BufferView bv = root.bufferViews[acc.bufferView];
            Schema.Buffer buff = root.buffers[bv.buffer];
            /* 
             * Current implementation is limited to one texture per buffer frame,
             * the picture is stored without padding between its pixels.
             */
            int components = VideoBufferFormat.ComponentCount(texExt.format);
            if (acc.componentType != Schema.GltfComponentType.UnsignedByte)
            {
                throw new NotImplementedException("VideoTexture: only accessors with UNSIGNED_BYTE components are supported");
            }
            if (acc.GetAttributeType() != VideoBufferFormat.AccessorType(components))
            {
                throw new Exception("MPEG_texture_video format " + texExt.format + " has " + components + " component(s), the accessor type is " + acc.GetAttributeType());
            }

            // the conversion of the YCbCr samples to RGB is given by the sampler of the texture
            Schema.MpegSamplerYCbCr ycbcr = null;
            if (VideoBufferFormat.IsMultiPlanarFormat(texExt.format))
            {
                if (tex.sampler >= 0 && root.samplers != null && tex.sampler < root.samplers.Length)
                {
                    ycbcr = root.samplers[tex.sampler].extensions?.MPEG_sampler_YCbCr;
                }
                if (ycbcr == null)
                {
                    Debug.LogWarning("VideoTexture: texture " + i + " has the format " + texExt.format + " without MPEG_sampler_YCbCr on its sampler, BT.709 narrow range is assumed");
                }
                else if (!ycbcr.HasDefaultSampling())
                {
                    Debug.LogWarning("VideoTexture: texture " + i + ": the components swizzle, chromaFilter and chroma offsets of MPEG_sampler_YCbCr are not applied, the nearest chroma sample is used");
                }
            }
            if (bv.byteStride > 0 && bv.byteStride != components)
            {
                throw new NotImplementedException("VideoTexture: byteStride != size of a pixel");
            }
            if ((long)bv.byteOffset + bv.byteLength > buff.byteLength)
            {
                throw new Exception("VideoTexture: bufferView exceeds the buffer");
            }

            int mediaIdx = GetBufferSourceMediaIndex(root, bv.buffer);
            // the media pipeline gets the format through BufferInfo.outputMedia; it writes the immutable header layout
            var vt = new VideoTexture(tex2D, bv.buffer, texExt.width, texExt.height, texExt.format, false, extAccessor.bufferView >= 0, true, bv.byteOffset + acc.byteOffset, ycbcr);
            return (mediaIdx, vt);
        }



        void CreateVideoTextures(List<MediaPlayer> mediaPlayers, Schema.Root root)
        {
            Schema.Texture[] sourceTextures = root.textures;
            if (sourceTextures != null)
            {
                for (int t = 0; t < sourceTextures.Length; t++)
                {
                    if (sourceTextures[t].Extensions?.MPEG_texture_video != null)
                    {
                        var result = CreateVideoTexture(t);
                        VirtualSceneGraph.GetMediaPlayerFromMediaIndex(result.MediaIdx).AddVideoTexture(result.Texture);
                    }
                }
            }
        }

        void CreateAudioSources(List<MediaPlayer> mediaPlayers, Schema.Root root)
        {
            if (m_Instantiator.SceneInstance.audioSources is null)
            {
                return;
            }
            foreach (SpatialAudioSource aSrc in m_Instantiator.SceneInstance.audioSources)
            {
                int mediaIdx = GetBufferSourceMediaIndex(root, aSrc.BufferId);
                VirtualSceneGraph.GetMediaPlayerFromMediaIndex(mediaIdx).AddAudioSource(aSrc);
            }
        }

        public void ProcessMpegMediaExtensions(Schema.Scene scene)
        {
            Schema.Root root = m_GltfImport.GetSourceRoot();
            MediaImport.CreateMediaPlayers(root, m_GltfImport.BaseUri);
            CreateVideoTextures(VirtualSceneGraph.GetAllMediaPlayers(), root); 
            CreateAudioSources(VirtualSceneGraph.GetAllMediaPlayers(), root);
        }

#endif

        void CreateSpatialAudioSources(GameObject node, Schema.NodeBase aNode)
        {
            var root = m_GltfImport.GetSourceRoot();
            foreach (var srcDef in aNode.Extensions.MPEG_audio_spatial.sources)
            {
                var aSrc = node.AddComponent<SpatialAudioSource>() as SpatialAudioSource;
                int bufferId = root.bufferViews[root.accessors[srcDef.accessors[0]].bufferView].buffer;
                aSrc.Configure(srcDef, bufferId);
                m_Instantiator.SceneInstance.AddAudioSource(aSrc);
            }
        }


        void CreateNodeAudioListener(GameObject go)
        {
            var aLstn = go.AddComponent(typeof(AudioListener)) as AudioListener;
            // doesn't check if multiple listeners are configured/enabled
            aLstn.enabled = true;
            aLstn.velocityUpdateMode = AudioVelocityUpdateMode.Auto;
            m_Instantiator.SceneInstance.SetAudioListener(aLstn);
        }


        //// IDCC
        public void AddMPEGInteractivityBehavior(Schema.Behavior bhv, int index)
        {
            GameObject go = new GameObject($"Behavior - {index}");
            // Not useful to have an interface here, but following
            // the same pattern than actions and triggers
            IMpegInteractivityBehavior bhvIf = go.AddComponent<GLTFast.Behavior>();
            bhvIf.InitializeBehavior(bhv);
            m_Instantiator.SceneInstance.behaviorController.AddBehavior(bhvIf);
            VirtualSceneGraph.AssignBehaviorIndexToBehavior(bhvIf, index);
        }


        //// IDCC
        public void AddMPEGInteractivityTrigger(Schema.Trigger trigger, int index)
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
                throw new NotImplementedException($"Couldn't create trigger, type not recognized: {trigger.type}");
            }
            triggerIf.Init(trigger);
            VirtualSceneGraph.AssignTriggerToIndex(triggerIf, index);
            m_Instantiator.SceneInstance.AddInteractivityTrigger(triggerIf);
        }


        //// IDCC
        public void AddMPEGInteractivityAction(Schema.Action action, int index)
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
                throw new NotImplementedException($"Couldn't create action, type not recognized: {action.type} : {index}");
            }
            actionIf.Init(action);
            ActionAffectedNodes.Register(actionIf, action);
            VirtualSceneGraph.AssignActionToIndex(actionIf, index);
            m_Instantiator.SceneInstance.AddInteractivityAction(actionIf);
        }


        //// IDCC
        public void AddMPEGTrackables(Schema.Trackable trackable, int index) {
#if UNITY_ANDROID
            GameObject go = new GameObject($"{trackable.type} - {index}");
            IMpegTrackable trackIf = null;
            // Debug.Log("Tracking Mode: " + trackable.type);
            switch(trackable.type)
            {
                case Schema.TrackableType.TRACKABLE_FLOOR:     trackIf = go.AddComponent<TrackableFloor>(); break;
                case Schema.TrackableType.TRACKABLE_VIEWER:     trackIf = go.AddComponent<TrackableViewer>(); break;
                case Schema.TrackableType.TRACKABLE_CONTROLLER:    trackIf = go.AddComponent<TrackableController>(); break;
                case Schema.TrackableType.TRACKABLE_PLANE:    trackIf = go.AddComponent<TrackableGeometric>(); break;
                case Schema.TrackableType.TRACKABLE_MARKER_2D:    trackIf = go.AddComponent<TrackableMarker2D>(); break;
                case Schema.TrackableType.TRACKABLE_MARKER_3D:    trackIf = go.AddComponent<TrackableMarker3D>(); break;
#if RT_XR_ENABLE_ARCORE_EXTENSIONS
                case Schema.TrackableType.TRACKABLE_MARKER_GEO:    trackIf = go.AddComponent<TrackableMarkerGeo>(); break;
                case Schema.TrackableType.TRACKABLE_APPLICATION:    trackIf = go.AddComponent<TrackableApplication>(); break;
#endif
            }
            if (trackIf == null)
            {
                throw new NotImplementedException($"Couldn't create trackable, type not recognized: {trackable.type}");
            }
            trackIf.InitFromGltf(trackable);
            VirtualSceneGraph.AssignTrackableToIndex(trackIf, index);
            m_Instantiator.SceneInstance.AddTrackable(trackIf);
#endif
        }


        //// IDCC
        public void AddMPEGAnchor(Schema.Anchor anchor, int index) {
#if UNITY_ANDROID
            GameObject go = new GameObject($"anchor - {index}");
            IMpegAnchor anchIf = null;
            anchIf = go.AddComponent<AnchorInstance>();
            if(anchIf == null)
            {
                throw new NotImplementedException($"Couldn't create anchor");
            }
            anchIf.Init(anchor);
            VirtualSceneGraph.AssignAnchorToIndex(anchIf, index);
            m_Instantiator.SceneInstance.AddAnchor(anchIf);
#endif
        }

        public void Dispose(){
            m_Instantiator.SceneInstance.DestroyInstance();
        }



    }

}
