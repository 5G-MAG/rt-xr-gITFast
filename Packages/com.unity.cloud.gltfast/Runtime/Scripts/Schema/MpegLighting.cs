/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

// Schema classes for MPEG_lights_punctual (8.4.2.2, Table 58), MPEG_lights_texture_based
// (8.4.2.1, Tables 55 to 57) and MPEG_node_avatar (8.3.2, Tables 53 and 54).

namespace GLTFast.Schema {

    /// <summary>
    /// One MPEG punctual light: the members of Table 58, an item of the lights array of the JSON schema (A.16).
    /// "nature" is read as a string, as the schema has it; Table 58 lists the numeric values PHYSICAL = 0 to
    /// UNSPECIFIED = 3.
    /// </summary>
    [System.Serializable]
    public class MpegLightPunctual {
        public int light = -1;
        public string nature;
        public int color_accessor = -1;
        public int intensity_accessor = -1;
        public int range_accessor = -1;
    }

    /// <summary>
    /// MPEG_lights_punctual, glTF file level extension. Table 58 lists the members of one light directly in the
    /// extension; the JSON schema (A.16) wraps them in a "lights" array, which allows several lights. Both shapes
    /// are read.
    /// </summary>
    [System.Serializable]
    public class MpegLightsPunctual {
        public MpegLightPunctual[] lights;

        // Flat form (Table 58)
        public int light = -1;
        public string nature;
        public int color_accessor = -1;
        public int intensity_accessor = -1;
        public int range_accessor = -1;

        /// <summary>All lights described by this object, flat form first.</summary>
        public System.Collections.Generic.List<MpegLightPunctual> GetLights() {
            var list = new System.Collections.Generic.List<MpegLightPunctual>();
            if (light >= 0) {
                list.Add(new MpegLightPunctual {
                    light = light,
                    nature = nature,
                    color_accessor = color_accessor,
                    intensity_accessor = intensity_accessor,
                    range_accessor = range_accessor
                });
            }
            if (lights != null) {
                foreach (var l in lights) {
                    if (l != null && l.light >= 0) {
                        list.Add(l);
                    }
                }
            }
            return list;
        }
    }

    /// <summary>
    /// Item of the lights array of MPEG_lights_texture_based (Table 56).
    /// </summary>
    [System.Serializable]
    public class MpegTextureBasedLight {
        public string name;
        public string nature;
        public float[] position;
        public string projection;
        public int rotationAccessor = -1;
        public int intensityAccessor = -1;
        public int irradianceAccessor = -1;
        public int[] specularImages;
    }

    /// <summary>
    /// MPEG_lights_texture_based, glTF file level extension (Table 55).
    /// </summary>
    [System.Serializable]
    public class MpegLightsTextureBased {
        public MpegTextureBasedLight[] lights;
    }

    /// <summary>
    /// MPEG_lights_texture_based, scene level extension (Table 57).
    /// </summary>
    [System.Serializable]
    public class MpegLightsTextureBasedScene {
        public int[] light;
    }

    /// <summary>
    /// Mapping object of MPEG_node_avatar (Table 54).
    /// </summary>
    [System.Serializable]
    public class MpegAvatarMapping {
        public string path;
        public int node = -1;
    }

    /// <summary>
    /// MPEG_node_avatar, extension of a node object (Table 53).
    /// </summary>
    [System.Serializable]
    public class MpegNodeAvatar {
        public string type;
        public MpegAvatarMapping[] mappings;

        public bool IsPresent {
            get { return !string.IsNullOrEmpty(type) || mappings != null; }
        }
    }
}
