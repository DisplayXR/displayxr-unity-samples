// Tiger-branch tweak: disable A/Q/D/E camera-translation by locking the
// rig camera's world X and Y to their startup values every Update, AFTER
// the plugin's DisplayXRInputController has moved.
//
// Why this approach: the plugin's DisplayXRInputController has W/S move
// the camera along its forward (world Z for forward-facing rigs), while
// A/D and Q/E move along right (world X) and up (world Y). There's no
// per-axis disable flag in the plugin, and the user wants "only W/S"
// without any plugin changes. So we let the plugin do its full move,
// then revert the X / Y components — net effect is W/S still pushes
// the tiger into / out of the display plane while A/Q/D/E become
// no-ops. Mouse-drag rotation, Tab cycling, scroll zoom, screenshot,
// etc. all keep working because the plugin controller is not disabled.
//
// Why Update with DefaultExecutionOrder(int.MaxValue) instead of
// LateUpdate: DisplayXRDisplay/Camera push the camera transform to the
// native runtime via xrLocateViews tunables in *their* LateUpdate. If
// we revert in our LateUpdate, the order between us and the rig's
// LateUpdate is undefined — sometimes the rig pushes the bad pre-revert
// position first, the runtime renders with that, and the user sees a
// one-frame visible shift before our revert. Putting the revert at the
// END of the Update phase (via the int.MaxValue execution order)
// guarantees the LateUpdate phase begins with the corrected transform.
//
// Caveat: this assumes the camera stays roughly forward-facing. If
// pitch/yaw deviate significantly from identity, "forward" shifts away
// from world Z and W/S would also start affecting world X/Y — which
// we'd then revert, breaking W/S too. For a stationary Display rig
// the assumption holds.
//
// 2D: when XR's display is not running (no runtime, the loader declined, or
// the session was lost), Unity shows the app in 2D in its own window, and the
// plug-in moves the camera back so it frames the virtual display's height
// (displayxr-unity #256). In this sample's portrait window that leaves the
// avatar, which sits left of the display centre, mostly out of view. So in 2D
// the X lock follows the avatar instead of the startup X, which centres it in
// the window. Y keeps the plug-in's vertical framing. If XR's display runs
// again (editor only), X locks to its startup value again.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

[DefaultExecutionOrder(int.MaxValue)]
public class LockToForwardAxis : MonoBehaviour
{
    private float m_StartX;
    private float m_StartY;
    private bool m_Initialized;

    // 2D framing (see above).
    private static readonly List<XRDisplaySubsystem> s_Displays = new List<XRDisplaySubsystem>();
    private Transform m_Avatar;
    private float m_NextAvatarSearch;
    private bool m_Centred2D;

    void Update()
    {
        Vector3 p = transform.position;
        if (!m_Initialized)
        {
            m_StartX = p.x;
            m_StartY = p.y;
            m_Initialized = true;
            return;
        }
        float lockX = m_StartX;
        bool centre = !XRDisplayRunning() && FindAvatar();
        if (centre) lockX = m_Avatar.position.x;
        if (centre != m_Centred2D)
        {
            m_Centred2D = centre;
            Debug.Log(centre
                ? $"[Demo] 2D: '{name}' centred on '{m_Avatar.name}' (x {lockX:F2})."
                : $"[Demo] '{name}' X back to its startup position.");
        }
        if (!Mathf.Approximately(p.x, lockX) || !Mathf.Approximately(p.y, m_StartY))
        {
            transform.position = new Vector3(lockX, m_StartY, p.z);
        }
    }

    // XR initialises on start in this sample, so in 3D its display runs from the
    // first frame; it is not running when DisplayXR falls back to 2D.
    static bool XRDisplayRunning()
    {
        SubsystemManager.GetSubsystems(s_Displays);
        foreach (var d in s_Displays)
            if (d.running) return true;
        return false;
    }

    // The avatar TigerFaceViewer turns (the tiger, else the cube). The targets are
    // wired up after scene load, so look again once a second until one exists.
    bool FindAvatar()
    {
        if (m_Avatar != null) return true;
        if (Time.unscaledTime < m_NextAvatarSearch) return false;
        m_NextAvatarSearch = Time.unscaledTime + 1f;
        m_Avatar = TigerFaceViewer.FindTiger();
        return m_Avatar != null;
    }
}
