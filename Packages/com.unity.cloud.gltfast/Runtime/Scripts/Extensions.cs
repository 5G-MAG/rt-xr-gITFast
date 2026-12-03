// SPDX-FileCopyrightText: 2023 Unity Technologies and the glTFast authors
// SPDX-License-Identifier: Apache-2.0
// Modified by InterDigital, MotionSpell and 5G-MAG for the MPEG-I Scene Description extensions (ISO/IEC 23090-14).

namespace GLTFast
{

    /// <summary>
    /// <a href="https://www.khronos.org/registry/glTF/specs/2.0/glTF-2.0.html#specifying-extensions">glTF Extensions</a>
    /// </summary>
    public enum Extension
    {
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_draco_mesh_compression/README.md">KHR_draco_mesh_compression</a> glTF extension
        /// </summary>
        DracoMeshCompression,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_lights_punctual/README.md">KHR_lights_punctual</a> glTF extension
        /// </summary>
        LightsPunctual,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Archived/KHR_materials_pbrSpecularGlossiness">KHR_materials_pbrSpecularGlossiness</a> glTF extension
        /// </summary>
        MaterialsPbrSpecularGlossiness,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_materials_transmission/README.md">KHR_materials_transmission</a> glTF extension
        /// </summary>
        MaterialsTransmission,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_materials_unlit/README.md">KHR_materials_unlit</a> glTF extension
        /// </summary>
        MaterialsUnlit,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Vendor/EXT_mesh_gpu_instancing/README.md">EXT_mesh_gpu_instancing</a> glTF extension
        /// </summary>
        MeshGPUInstancing,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_mesh_quantization/README.md">KHR_mesh_quantization</a> glTF extension
        /// </summary>
        MeshQuantization,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_texture_basisu/README.md">KHR_texture_basisu</a> glTF extension
        /// </summary>
        TextureBasisUniversal,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/blob/main/extensions/2.0/Khronos/KHR_texture_transform/README.md">KHR_texture_transform</a> glTF extension
        /// </summary>
        TextureTransform,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Khronos/KHR_materials_clearcoat">KHR_materials_clearcoat</a> glTF extension
        /// </summary>
        MaterialsClearcoat,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Khronos/KHR_materials_variants">KHR_materials_variants</a> glTF extension
        /// </summary>
        MaterialsVariants,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Vendor/EXT_meshopt_compression">EXT_meshopt_compression</a> glTF extension
        /// </summary>
        MeshoptCompression,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Khronos/KHR_materials_ior">KHR_materials_ior</a> glTF extension
        /// </summary>
        MaterialsIor,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Khronos/KHR_materials_sheen">KHR_materials_sheen</a> glTF extension
        /// </summary>
        MaterialsSheen,
        /// <summary>
        /// <a href="https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Khronos/KHR_materials_specular">KHR_materials_specular</a> glTF extension
        /// </summary>
        MaterialsSpecular,

        BufferCircular,
        AccessorTimed,
        Media,
        TextureVideo,
        SpatialAudio,
        
        //// IDCC
        MPEGSceneInteractivity,
        MPEGNodeInteractivity,
        MPEGAnchor
    }

    /// <summary>
    /// Collection of glTF extension names
    /// </summary>
    public static class ExtensionName
    {
        /// <inheritdoc cref="Extension.DracoMeshCompression"/>
        public const string DracoMeshCompression = "KHR_draco_mesh_compression";
        /// <inheritdoc cref="Extension.MaterialsPbrSpecularGlossiness"/>
        public const string MaterialsPbrSpecularGlossiness = "KHR_materials_pbrSpecularGlossiness";
        /// <inheritdoc cref="Extension.MaterialsTransmission"/>
        public const string MaterialsTransmission = "KHR_materials_transmission";
        /// <inheritdoc cref="Extension.MaterialsUnlit"/>
        public const string MaterialsUnlit = "KHR_materials_unlit";
        /// <inheritdoc cref="Extension.MeshGPUInstancing"/>
        public const string MeshGPUInstancing = "EXT_mesh_gpu_instancing";
        /// <inheritdoc cref="Extension.MeshoptCompression"/>
        public const string MeshoptCompression = "EXT_meshopt_compression";
        /// <inheritdoc cref="Extension.MeshQuantization"/>
        public const string MeshQuantization = "KHR_mesh_quantization";
        /// <inheritdoc cref="Extension.TextureBasisUniversal"/>
        public const string TextureBasisUniversal = "KHR_texture_basisu";
        /// <inheritdoc cref="Extension.TextureTransform"/>
        public const string TextureTransform = "KHR_texture_transform";
        /// <inheritdoc cref="Extension.LightsPunctual"/>
        public const string LightsPunctual = "KHR_lights_punctual";
        /// <inheritdoc cref="Extension.MaterialsClearcoat"/>
        public const string MaterialsClearcoat = "KHR_materials_clearcoat";
        /// <inheritdoc cref="Extension.MaterialsIor"/>
        public const string MaterialsIor = "KHR_materials_ior";
        /// <inheritdoc cref="Extension.MaterialsSheen"/>
        public const string MaterialsSheen = "KHR_materials_sheen";
        /// <inheritdoc cref="Extension.MaterialsSpecular"/>
        public const string MaterialsSpecular = "KHR_materials_specular";
        /// <inheritdoc cref="Extension.MaterialsVariants"/>
        public const string MaterialsVariants = "KHR_materials_variants";

        /// <summary>
        /// <see href="http://mpegx.int-evry.fr/software/MPEG/Systems/SceneDescription">MPEG scene description extensions</see>
        /// </summary>
        public const string BufferCircular = "MPEG_buffer_circular";
        public const string AccessorTimed = "MPEG_accessor_timed";
        public const string Media = "MPEG_media";
        public const string TextureVideo = "MPEG_texture_video";
        public const string SamplerYCbCr = "MPEG_sampler_YCbCr";
        public const string SpatialAudio = "MPEG_audio_spatial";
        //// IDCC
        public const string SceneInteractivity = "MPEG_scene_interactivity";
        public const string NodeInteractivity = "MPEG_node_interactivity";
        public const string Anchor = "MPEG_anchor";
        public const string Haptic = "MPEG_haptic";
        public const string HapticMaterial = "MPEG_haptic_material";
        public const string MpegAnimationTiming = "MPEG_animation_timing";
        public const string MpegSceneDynamic = "MPEG_scene_dynamic";
        public const string MpegViewportRecommended = "MPEG_viewport_recommended";
        public const string MpegMeshLinking = "MPEG_mesh_linking";
        // the MPEG extensions added here are prefixed with Mpeg, which also keeps MpegLightsPunctual apart from KHR_lights_punctual
        public const string MpegLightsPunctual = "MPEG_lights_punctual";
        public const string MpegLightsTextureBased = "MPEG_lights_texture_based";
        public const string MpegNodeAvatar = "MPEG_node_avatar";
        public const string MpegPrimitiveV3C = "MPEG_primitive_V3C";

        /// <summary>
        /// Returns the official name of the glTF extension
        /// </summary>
        /// <param name="extension">Extension enum value</param>
        /// <returns>Name of the glTF extension</returns>
        public static string GetName(this Extension extension)
        {
            switch (extension)
            {
                case Extension.DracoMeshCompression:
                    return DracoMeshCompression;
                case Extension.LightsPunctual:
                    return LightsPunctual;
                case Extension.MaterialsPbrSpecularGlossiness:
                    return MaterialsPbrSpecularGlossiness;
                case Extension.MaterialsTransmission:
                    return MaterialsTransmission;
                case Extension.MaterialsUnlit:
                    return MaterialsUnlit;
                case Extension.MeshGPUInstancing:
                    return MeshGPUInstancing;
                case Extension.MeshQuantization:
                    return MeshQuantization;
                case Extension.TextureBasisUniversal:
                    return TextureBasisUniversal;
                case Extension.TextureTransform:
                    return TextureTransform;
                case Extension.MaterialsClearcoat:
                    return MaterialsClearcoat;
                case Extension.MaterialsVariants:
                    return MaterialsVariants;
                case Extension.MeshoptCompression:
                    return MeshoptCompression;
                case Extension.MaterialsIor:
                    return MaterialsIor;
                case Extension.MaterialsSpecular:
                    return MaterialsSpecular;
                case Extension.MaterialsSheen:
                    return MaterialsSheen;
                //// MPEG extensions
                case Extension.BufferCircular:
                    return BufferCircular;
                case Extension.AccessorTimed:
                    return AccessorTimed;
                case Extension.Media:
                    return Media;
                case Extension.TextureVideo:
                    return TextureVideo;
                case Extension.SpatialAudio:
                    return SpatialAudio;
                //// IDCC
                case Extension.MPEGSceneInteractivity:
                    return SceneInteractivity;
                case Extension.MPEGNodeInteractivity:
                    return NodeInteractivity;
                case Extension.MPEGAnchor:
                    return Anchor;
                default:
                    return null;
            }
        }
    }
}
