using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [SerializeField]
    [Range(-90f, 90f)]
    private float pitchMin;

    [SerializeField]
    [Range(-90f, 90f)]
    private float pitchMax;

    [SerializeField]
    private LayerMask thirdPersonModelLayer;

    [SerializeField]
    private bool stopCamera;

    private Camera camera;
    private float pitch;

    private void Awake()
    {
        CursorUtility.HideCursor();
        camera = GetComponent<Camera>();

        // Cull out the 3rd person player model from FPS Camera view
        camera.cullingMask ^= thirdPersonModelLayer.value;
    }

    private void OnEnable()
    {
        InputReader.OnToggleInventoryEvent += ToggleCameraControl;
    }

    private void OnDisable()
    {
        InputReader.OnToggleInventoryEvent -= ToggleCameraControl;
    }

    private void FixedUpdate()
    {
        if (!stopCamera)
        {
            RotateCamera();
        }
    }

    private void RotateCamera()
    {
        Vector3 curRotationEulerAngles = camera.transform.rotation.eulerAngles;
        pitch = Mathf.Clamp(
            pitch + (-InputReader.Instance.Look.y * GameSettings.Instance.Sensitivity.y),
            pitchMin,
            pitchMax
        );

        camera.transform.rotation = Quaternion.Euler(
            pitch,
            curRotationEulerAngles.y,
            curRotationEulerAngles.z
        );
    }

    private void ToggleCameraControl(bool openedInventory) => stopCamera = openedInventory;
}
