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
using System.Text;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace GLTFast
{
    /// <summary>
    /// Represent the user input trigger at the scene level
    /// </summary>
    public class UserInputSceneTrigger : MonoBehaviour, IMpegInteractivityTrigger
    {
        // Require the last unity package to work
        public InputAction inputAction => m_InputAction;
        private InputAction m_InputAction;
        private GameObject[] m_Targets;
        private bool m_IsPerformed;
        // a press of a pointer (mouse, touch, pen): it meets the trigger only when it is on one of the trigger's nodes
        private bool m_IsPointerPress;
        // a tap can start and end between two physics steps, in which the behaviours read the trigger: it is held until then
        private readonly PressLatch m_Press = new PressLatch();
        private List<UserInputNodeTrigger> m_NodeTriggers = new List<UserInputNodeTrigger>();


        public void Dispose()
        {
            if (m_InputAction != null)
            {
                m_InputAction.performed -= OnInputPerformed;
                m_InputAction.canceled -= OnInputCanceled;
                m_InputAction.Disable();
                m_InputAction.Dispose();
                m_InputAction = null;
            }
            // the node-level triggers this trigger added to its target nodes
            foreach (var t in m_NodeTriggers) if (t != null) Destroy(t);
            m_NodeTriggers.Clear();
            Destroy(gameObject);
        }
        private void OnInputCanceled(InputAction.CallbackContext context)
        {
            m_IsPerformed = false;
        }

        private void OnInputPerformed(InputAction.CallbackContext context)
        {
            m_IsPerformed = true;
            // Table 33, nodes: the nodes the user input is about. A pointer press elsewhere on the screen does not meet the trigger.
            if (m_IsPointerPress && m_Targets != null && m_Targets.Length > 0 && !PointerOnTargets())
            {
                m_IsPerformed = false;
                if (MpegDiagnostics.Enabled) Debug.Log("XRTEST user input " + m_InputAction.name + " pressed off its nodes" + DescribeMiss());
                return;
            }
            if(m_NodeTriggers.Count > 0)
            {
                for (int i = 0; i < m_NodeTriggers.Count; i++) 
                {
                    // Does the node triggers resolve this input compared
                    // to the given parameters ?
                    if(!m_NodeTriggers[i].Resolve())
                    {
                        m_IsPerformed = false;
                    }
                }
            }
            if (m_IsPerformed)
            {
                m_Press.Press();
                if (MpegDiagnostics.Enabled) Debug.Log("XRTEST user input " + m_InputAction.name + " performed");
            }
        }

        // whether the ray from the camera through the pointer meets the bounds of a renderer of one of the trigger's nodes
        private bool PointerOnTargets()
        {
            var cam = ViewCamera();
            var pointer = Pointer.current;
            if (cam == null || pointer == null)
            {
                return true;
            }
            return RayHitsTargets(cam.ScreenPointToRay(pointer.position.ReadValue()), m_Targets);
        }

        // for the test log: the camera, the pointer and where the trigger's nodes are on the screen
        private string DescribeMiss()
        {
            var cam = ViewCamera();
            var pointer = Pointer.current;
            if (cam == null || pointer == null) return "";
            string s = " camera=" + cam.name + " pointer=" + pointer.position.ReadValue().ToString("0");
            foreach (var target in m_Targets)
            {
                if (target == null) continue;
                var r = target.GetComponentInChildren<Renderer>();
                if (r == null) { s += " " + target.name + "=no renderer"; continue; }
                Vector3 p = cam.WorldToScreenPoint(r.bounds.center);
                s += " " + target.name + "=" + (p.z > 0 ? ((Vector2)p).ToString("0") : "behind");
            }
            return s;
        }

        // the camera that draws the view: the main camera when it is enabled, else the enabled camera drawn last
        private static UnityEngine.Camera ViewCamera()
        {
            var main = UnityEngine.Camera.main;
            if (main != null && main.isActiveAndEnabled) return main;
            UnityEngine.Camera best = null;
            foreach (var c in UnityEngine.Camera.allCameras)
            {
                if (c.targetTexture == null && (best == null || c.depth >= best.depth)) best = c;
            }
            return best;
        }

        /// <summary>Whether the ray meets the bounds of an enabled renderer of one of the targets or of their children.</summary>
        public static bool RayHitsTargets(Ray ray, GameObject[] targets)
        {
            if (targets == null) return false;
            foreach (var target in targets)
            {
                if (target == null) continue;
                foreach (var r in target.GetComponentsInChildren<Renderer>())
                {
                    if (r.enabled && r.bounds.IntersectRay(ray))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public bool MeetConditions()
        {
            return m_IsPerformed || m_Press.Read(Time.inFixedTimeStep, Time.fixedTime);
        }

        public void Init(Trigger trigger)
        {
            // A path that cannot be bound leaves the trigger never met; it must not abort the scene load.
            try
            {
                string binding = GetBindingFromUserInputDescription(trigger.userInputDescription);
                m_IsPointerPress = binding == "<Pointer>/press" || binding == "<Touchscreen>/primaryTouch/press";
                m_InputAction = new InputAction(trigger.userInputDescription, binding: binding);
                m_InputAction.performed += OnInputPerformed;
                m_InputAction.canceled += OnInputCanceled;
                m_InputAction.Enable();
            }
            catch (Exception e)
            {
                Debug.LogWarning("TRIGGER_USER_INPUT: input '" + trigger.userInputDescription + "' is not usable (" + e.Message + "); the trigger is never met.");
                m_InputAction = null;
            }
            if(trigger.nodes != null)
            {
                m_Targets = VirtualSceneGraph.GetGameObjectsFromIndexes(trigger.nodes);
                for(int i = 0; i < trigger.nodes.Length; i++)
                {
                    Node _node = VirtualSceneGraph.GetNodeFromNodeIndex(trigger.nodes[i]);
                    var _nodeTriggerDef = NodeInteractivityLookup.Find(_node, TriggerType.TRIGGER_USER_INPUT);
                    if(_nodeTriggerDef != null)
                    {
                        UserInputNodeTrigger _nodeTrigger 
                            = m_Targets[i].AddComponent<UserInputNodeTrigger>();

                        _nodeTrigger.Init(_nodeTriggerDef.userInputParameters ?? new string[0]);
                        m_NodeTriggers.Add(_nodeTrigger);
                    }
                }
            }
        }

        /// <summary>
        /// Maps a userInputDescription (Table 33: an OpenXR input path, "/user/hand/left/grip" is the example)
        /// to an Input System binding. Also read: "/mouse/...", "/keyboard/...", "/touchscreen/...".
        /// For "/user/hand/{left|right}/[input/]identifier[/component]" the identifier and component are mapped
        /// to the XRController usages of the Input System as follows: select, trigger and trigger/click
        /// to the trigger button; trigger/value to the trigger axis; squeeze, grip, grip/click to the grip button;
        /// grip/value to the grip axis; grip/pose and aim/pose to the device position; menu; thumbstick,
        /// thumbstick/click, thumbstick/touch; trackpad, trackpad/click, trackpad/touch; a and x to the
        /// primary button; b and y to the secondary button.
        /// Throws ArgumentException when the path has no mapping; callers catch it.
        /// </summary>
        public static string GetBindingFromUserInputDescription(string description)
        {
            if(string.IsNullOrEmpty(description)) 
            {
                throw new ArgumentException("Trying to get binding from description, but it's null");
            }

            string[] parts = description.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) throw new ArgumentException("Empty user input path '" + description + "'");

            string first = parts[0].ToLowerInvariant();
            string rest = string.Join("/", parts, 1, parts.Length - 1);
            switch (first)
            {
                case "mouse":
                    // the left button is the press of any pointer, so that a scene made for a mouse also answers a touch
                    if (rest.Length == 0 || rest.ToLowerInvariant() == "leftbutton" || rest.ToLowerInvariant() == "press")
                        return "<Pointer>/press";
                    return "<Mouse>/" + rest;

                case "keyboard":
                    return "<Keyboard>/" + (rest.Length > 0 ? rest : "anyKey");

                case "touchscreen":
                    return rest.ToLowerInvariant().Contains("position")
                        ? "<Touchscreen>/primaryTouch/position"
                        : "<Touchscreen>/primaryTouch/press";

                case "user":
                    return GetXrBinding(description, parts, false);
            }
            throw new ArgumentException("No input binding for '" + description + "'");
        }

        /// <summary>
        /// The binding of the device rotation for a pose path ("/user/hand/left/aim/pose"), or null when the
        /// path is not a pose. Used by the manipulate action.
        /// </summary>
        public static string GetRotationBindingFromUserInputDescription(string description)
        {
            if (string.IsNullOrEmpty(description)) return null;
            string[] parts = description.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 4 || parts[0].ToLowerInvariant() != "user") return null;
            try { return GetXrBinding(description, parts, true); }
            catch (ArgumentException) { return null; }
        }

        private static string GetXrBinding(string description, string[] parts, bool rotation)
        {
            // /user/hand/<left|right>/[input/]<identifier>[/<component>]
            if (parts.Length < 4 || parts[1].ToLowerInvariant() != "hand")
            {
                throw new ArgumentException("Only /user/hand/... input paths are mapped: '" + description + "'");
            }
            string hand = parts[2].ToLowerInvariant() == "left" ? "{LeftHand}"
                : parts[2].ToLowerInvariant() == "right" ? "{RightHand}" : null;
            if (hand == null) throw new ArgumentException("Unknown hand in '" + description + "'");

            int at = 3;
            if (parts[at].ToLowerInvariant() == "input") at++;
            if (at >= parts.Length) throw new ArgumentException("No input identifier in '" + description + "'");
            string id = parts[at].ToLowerInvariant();
            string component = at + 1 < parts.Length ? parts[at + 1].ToLowerInvariant() : null;

            string control = null;
            bool isPose = component == "pose" || (component == null && id == "aim");
            if (isPose)
            {
                if (id != "grip" && id != "aim") throw new ArgumentException("'" + id + "' has no pose in '" + description + "'");
                control = rotation ? "deviceRotation" : "devicePosition";
            }
            else if (rotation)
            {
                throw new ArgumentException("Not a pose: '" + description + "'");
            }
            else
            {
                switch (id)
                {
                    case "select": control = "triggerPressed"; break;
                    case "trigger":
                        control = component == "value" ? "trigger" : component == "touch" ? "triggerTouched" : "triggerPressed"; break;
                    case "squeeze":
                    case "grip":
                        control = component == "value" ? "grip" : "gripPressed"; break;
                    case "menu": control = "menu"; break;
                    case "thumbstick":
                        control = component == "click" ? "thumbstickClicked" : component == "touch" ? "thumbstickTouched"
                            : component == "x" ? "thumbstick/x" : component == "y" ? "thumbstick/y" : "thumbstick"; break;
                    case "trackpad":
                        control = component == "click" ? "trackpadClicked" : component == "touch" ? "trackpadTouched"
                            : component == "x" ? "trackpad/x" : component == "y" ? "trackpad/y" : "trackpad"; break;
                    case "a":
                    case "x": control = "primaryButton"; break;
                    case "b":
                    case "y": control = "secondaryButton"; break;
                }
            }
            if (control == null) throw new ArgumentException("No input binding for '" + description + "'");
            return "<XRController>" + hand + "/" + control;
        }
    }

    /// <summary>
    /// A press that can begin and end between two physics steps. The behaviours read their triggers in FixedUpdate, which
    /// runs at its own rate and before the input of a frame is processed, so a tap is held until the first physics step
    /// after it: every read in that step sees it, and the reads of later steps do not.
    /// </summary>
    public sealed class PressLatch
    {
        private bool m_Pending;
        private float m_StepTime = float.NaN;

        public void Press()
        {
            m_Pending = true;
        }

        /// <param name="inFixedStep">Time.inFixedTimeStep of the reader.</param>
        /// <param name="fixedTime">Time.fixedTime of the reader, which identifies the physics step.</param>
        public bool Read(bool inFixedStep, float fixedTime)
        {
            if (!inFixedStep)
            {
                return m_Pending;
            }
            if (m_Pending)
            {
                m_Pending = false;
                m_StepTime = fixedTime;
                return true;
            }
            return m_StepTime == fixedTime;
        }
    }
}