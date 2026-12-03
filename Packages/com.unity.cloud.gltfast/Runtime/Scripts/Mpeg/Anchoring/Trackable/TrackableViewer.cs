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

using GLTFast.Schema;
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#endif
using System.Reflection;

namespace GLTFast
{
    /// <summary>
    /// A trackable of type TRACKABLE_VIEWER is a trackable that corresponds to the viewer’s pose. 
    /// </summary>
    public class TrackableViewer : MonoBehaviour, IMpegTrackable
    {
#if UNITY_ANDROID
        private TrackableId m_Id = TrackableId.invalidId;
        private GameObject m_GoRef = null;
        private List<GameObject> m_GoToAttached;
        private UnityEngine.Camera m_TrackedOb = null;
        private bool m_Attached = false;
        private bool m_TrackStatus = false;
        private Vector3 m_RequiredSpaceToCheck = Vector3.zero;
        private bool m_RequiredAnchoring=false;
        // private bool m_RequiredAlignedNotScale = false;
        // private bool m_RequiredAlignedAndScale = false;
        // private bool m_RequiredSpace = false;

        public void InitFromGltf(Trackable  track)
        {
            if (Application.isEditor)
            {
                DumpAttributs();
            }
        }
        
        public void Init()
        {
            m_GoToAttached = new List<GameObject>();

           //get viewer pose; viewer = camera
            m_TrackedOb = UnityEngine.Camera.main;

            if(m_TrackedOb == null)
            {
                throw new Exception("No ARCamera");
            }
           
            m_GoRef = new GameObject();

            //will set game object at meter in front of the camera
            m_GoRef.transform.position = Vector3.zero;
        }

        public bool Detect()
        {
            return m_Attached;
        }

        public Transform Track()
        {
            if(m_Attached)
            {
                return m_TrackedOb.transform;
            }
            return null;
        }

        public void RequiredSpace(UnityEngine.Vector3 requiredSpace)
        {
            // m_RequiredSpace = true;
            m_RequiredSpaceToCheck = requiredSpace;
        }

        public void RequiredAnchoring(bool requiredAnchoring)
        {
            m_RequiredAnchoring = requiredAnchoring;         
        }

        public void RequiredAlignedAndScale(Anchor.Aligned aligned)
        {
            // if(aligned == Anchor.Aligned.ALIGNED_NOTSCALED)
            // {
            //     m_RequiredAlignedNotScale = true;
            // }
            // if(aligned == Anchor.Aligned.ALIGNED_SCALED)
            // {
            //     m_RequiredAlignedAndScale = true;
            // }
        }

        private void BuildAnchorInternal()
        {
            if(m_GoToAttached.Count>0)
            {
                if(!m_Attached)
                {
                    foreach (GameObject go  in m_GoToAttached)
                    {
                        go.transform.SetParent(m_GoRef.transform,false);
                        go.SetActive(true);
                    }
                    m_Attached = true;
                }
            }  
        }

        public void RemoveAnchor()
        {
            if(m_TrackedOb != null)
                m_TrackedOb = null;
            m_Id = TrackableId.invalidId;
        }
        
        public void AttachNodeToTrackable(GameObject go)
        {
            m_GoToAttached.Add(go);
            if(m_TrackStatus == true)
            {
                go.transform.SetParent(m_GoRef.transform,false);
                go.SetActive(true);
            } 
        }  
        
        // The viewer is the main camera, which may change after the scene is loaded: with an AR session the camera of the XR
        // Origin becomes the main camera once the session is set up, and the camera that was main at load time is switched off.
        // The viewer space follows whichever camera is main.
        void Update()
        {
            var cam = UnityEngine.Camera.main;
            if (cam == null || !cam.isActiveAndEnabled)
            {
                // no viewer yet: with requiresAnchoring the attached nodes wait hidden
                if (!m_TrackStatus && m_RequiredAnchoring)
                {
                    foreach (GameObject go in m_GoToAttached)
                    {
                        if (go != null) go.SetActive(false);
                    }
                }
                return;
            }
            if (m_TrackStatus && cam == m_TrackedOb && m_GoRef.transform.parent == cam.transform) return;

            m_TrackedOb = cam;
            m_GoRef.transform.SetParent(cam.transform, false);
            m_GoRef.transform.localPosition = Vector3.zero;
            // the viewer space is that of a glTF camera: -Z of the glTF nodes is where the eyes or the phone camera look
            m_GoRef.transform.localRotation = ARUtilities.GltfViewTurn;
            if (!m_TrackStatus)
            {
                Debug.Log("TrackableViewer: attached to the camera " + cam.name);
                BuildAnchorInternal();
                m_TrackStatus = true;
            }
            else Debug.Log("TrackableViewer: the main camera is now " + cam.name + ", the viewer space follows it");
        }
        public void DumpAttributs()
        {
            Dictionary<string, string> attributs = new Dictionary<string, string>();
            var res = this.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Debug.Log(this.GetType().Name+": Editor Mode Dump all attributes of instance");
            foreach(var item in res)
            {
                if(attributs.ContainsKey(item.Name))
                    Debug.Log(item.Name+ " : " + item.GetValue(this));
            }  
        }
        
        public void Dispose()
        {
            if(m_GoRef != null)
            {
                Destroy(m_GoRef);
            }

            if(m_GoToAttached != null)
            {
                for(int i = 0; i < m_GoToAttached.Count; i++)
                {
                    Destroy(m_GoToAttached[i]);
                }
            }

            m_TrackedOb = null;

            Destroy(gameObject);
        }
#else
        public void AttachNodeToTrackable(GameObject go)
        {
            throw new NotImplementedException();
        }

        public bool Detect()
        {
            throw new NotImplementedException();
        }

        public void Dispose()
        {
            throw new NotImplementedException();
        }

        public void DumpAttributs()
        {
            throw new NotImplementedException();
        }

        public void Init()
        {
            throw new NotImplementedException();
        }

        public void InitFromGltf(Trackable track)
        {
            throw new NotImplementedException();
        }

        public void RemoveAnchor()
        {
            throw new NotImplementedException();
        }

        public void RequiredAlignedAndScale(Anchor.Aligned aligned)
        {
            throw new NotImplementedException();
        }

        public void RequiredAnchoring(bool requiredAnchoring)
        {
            throw new NotImplementedException();
        }

        public void RequiredSpace(Vector3 requiredSpace)
        {
            throw new NotImplementedException();
        }

        public Transform Track()
        {
            throw new NotImplementedException();
        }
#endif
    }
}