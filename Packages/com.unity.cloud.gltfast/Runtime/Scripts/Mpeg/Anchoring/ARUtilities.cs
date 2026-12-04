/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Etienne Faivre d'Arcier (InterDigital)
 * Copyright: (C) 2024 InterDigital
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System;
using UnityEngine;
#if UNITY_2022_3_OR_NEWER
    using Unity.XR.CoreUtils;
#else
    using UnityEngine.XR.ARFoundation;
#endif

/// <summary>
/// Utility class to handle version references
/// and a few handy methods
/// </summary>
public static class ARUtilities
{
    /// <summary>
    /// Set by the application when a headset drives the camera without an AR session (no XR Origin): the transform that holds
    /// the tracked devices, whose origin is the floor of the tracking space (OpenXR STAGE or LOCAL_FLOOR). The camera and the
    /// controller poses are relative to it. Null on a phone.
    /// </summary>
    public static Transform HeadsetTrackingSpace;

    /// <summary>
    /// glTF and OpenXR both look along -Z, but glTFast converts glTF to Unity by mirroring X while Unity's OpenXR poses mirror Z:
    /// the two differ by half a turn about Y (glTFast turns camera nodes the same way). The trackable spaces follow the glTF
    /// reference space on every device: the viewer and controller spaces carry this turn, so that a node at (0, 0, -2) under a
    /// TRACKABLE_VIEWER anchor is 2 m in front of the eyes or the phone camera, as in the OpenXR VIEW space. On a headset the
    /// floor space carries it too and matches the OpenXR STAGE space; on a phone the placed floor already faces the viewer
    /// with its +Z, as the front of a glTF asset.
    /// </summary>
    public static readonly Quaternion GltfViewTurn = Quaternion.Euler(0f, 180f, 0f);

    /// <summary>True when the trackables resolve against the headset tracking space instead of an AR session.</summary>
    public static bool UseHeadsetTrackingSpace
    {
        get { return HeadsetTrackingSpace != null && GameObject.FindFirstObjectByType<XROrigin>() == null; }
    }

    /// <summary>
    /// Returns the XR Origin's GameObject of the scene
    /// throw an exception if it doesn't exists
    /// </summary>
    /// <returns></returns>
    public static GameObject GetSessionOrigin()
    {
        GameObject go = null;
        XROrigin or = GameObject.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
        if(or == null)
        {
            throw new Exception("No XR Origin found");
        }
        go = or.gameObject;
        if(go == null)
        {
            throw new Exception("Can't initialize Trackable marker geo, no origin found");
        }

        return go;
    }

    /// <summary>
    /// The transform that tracked device poses (UnityEngine.XR) are relative to: the XR Origin when there is one, else the
    /// headset tracking space, else null (the poses are world positions).
    /// </summary>
    public static Transform GetTrackingSpace()
    {
        XROrigin or = GameObject.FindFirstObjectByType<XROrigin>();
        if (or != null) return or.transform;
        return HeadsetTrackingSpace;
    }
}
