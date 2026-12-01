using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class MinimapController : MonoBehaviour
{
    [Header("Camera zoom")]
    [SerializeField] private float idleZoomSize = 7.5f;
    [SerializeField] private float movingZoomSize = 8.5f;
    [SerializeField] private float zoomSmoothness = 3.5f;
    [SerializeField] private float movementThreshold = 0.01f;
    [SerializeField, Min(0f)] private float movementBufferDuration = 2.5f;

    [Header("Minimap")]
    [SerializeField] private float minimapOrthographicSize = 24f;
    [SerializeField] private Vector2 minimapSize = new Vector2(276f, 206f);
    [SerializeField] private Vector2 minimapMargin = new Vector2(24f, 100f);

    private Camera mainCamera;
    private Camera minimapCamera;
    private Transform trackingTarget;
    private RenderTexture minimapTexture;
    private GameObject minimapCanvasObject;
    private Vector3 previousTargetPosition;
    private float continuousMovementDuration;

    private void Awake()
    {
        mainCamera = GetComponent<Camera>();
        trackingTarget = transform.parent != null ? transform.parent : transform;
        previousTargetPosition = trackingTarget.position;
        CreateMinimap();
    }

    private void LateUpdate()
    {
        if (mainCamera == null || trackingTarget == null)
            return;

        bool isMoving = (trackingTarget.position - previousTargetPosition).sqrMagnitude > movementThreshold * movementThreshold;
        if (isMoving)
            continuousMovementDuration += Time.deltaTime;
        else
            continuousMovementDuration = 0f;

        bool sustainedMovement = continuousMovementDuration >= movementBufferDuration;
        float targetSize = sustainedMovement ? movingZoomSize : idleZoomSize;
        mainCamera.orthographicSize = Mathf.Lerp(mainCamera.orthographicSize, targetSize, Time.deltaTime * zoomSmoothness);
        previousTargetPosition = trackingTarget.position;
    }

    private void CreateMinimap()
    {
        minimapTexture = new RenderTexture(512, 384, 16, RenderTextureFormat.ARGB32)
        {
            name = "Runtime Minimap Texture",
            filterMode = FilterMode.Point,
            useMipMap = false,
            autoGenerateMips = false
        };
        minimapTexture.Create();

        GameObject cameraObject = new GameObject("Minimap Camera", typeof(Camera));
        cameraObject.transform.SetParent(trackingTarget, false);
        cameraObject.transform.localPosition = new Vector3(0f, 0f, -20f);
        cameraObject.transform.localRotation = Quaternion.identity;
        minimapCamera = cameraObject.GetComponent<Camera>();
        minimapCamera.orthographic = true;
        minimapCamera.orthographicSize = minimapOrthographicSize;
        minimapCamera.aspect = 512f / 384f;
        minimapCamera.clearFlags = CameraClearFlags.SolidColor;
        minimapCamera.backgroundColor = new Color(0.035f, 0.055f, 0.045f, 1f);
        minimapCamera.cullingMask = mainCamera.cullingMask;
        minimapCamera.targetTexture = minimapTexture;
        minimapCamera.depth = mainCamera.depth - 1f;
        minimapCamera.allowHDR = false;
        minimapCamera.allowMSAA = false;
        minimapCamera.useOcclusionCulling = false;

        minimapCanvasObject = new GameObject("Minimap Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = minimapCanvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // Keep the exploration minimap below regular gameplay UI, including the night assignment canvas.
        canvas.sortingOrder = -10;
        CanvasScaler scaler = minimapCanvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject frameObject = new GameObject("Minimap Frame", typeof(RectTransform), typeof(Image));
        frameObject.transform.SetParent(canvas.transform, false);
        RectTransform frameRect = frameObject.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0f, 1f);
        frameRect.anchorMax = new Vector2(0f, 1f);
        frameRect.pivot = new Vector2(0f, 1f);
        frameRect.anchoredPosition = new Vector2(minimapMargin.x, -minimapMargin.y);
        frameRect.sizeDelta = minimapSize;
        Image frameImage = frameObject.GetComponent<Image>();
        frameImage.color = new Color(0.025f, 0.04f, 0.035f, 0.9f);
        frameImage.raycastTarget = false;

        GameObject viewObject = new GameObject("Minimap View", typeof(RectTransform), typeof(RawImage));
        viewObject.transform.SetParent(frameObject.transform, false);
        RectTransform viewRect = viewObject.GetComponent<RectTransform>();
        viewRect.anchorMin = Vector2.zero;
        viewRect.anchorMax = Vector2.one;
        viewRect.offsetMin = new Vector2(8f, 8f);
        viewRect.offsetMax = new Vector2(-8f, -8f);
        RawImage rawImage = viewObject.GetComponent<RawImage>();
        rawImage.texture = minimapTexture;
        rawImage.raycastTarget = false;

        GameObject markerObject = new GameObject("Player Marker", typeof(RectTransform), typeof(RawImage));
        markerObject.transform.SetParent(viewObject.transform, false);
        RectTransform markerRect = markerObject.GetComponent<RectTransform>();
        markerRect.anchorMin = new Vector2(0.5f, 0.5f);
        markerRect.anchorMax = new Vector2(0.5f, 0.5f);
        markerRect.pivot = new Vector2(0.5f, 0.5f);
        markerRect.sizeDelta = new Vector2(10f, 10f);
        RawImage markerImage = markerObject.GetComponent<RawImage>();
        markerImage.texture = Texture2D.whiteTexture;
        markerImage.color = new Color(1f, 0.86f, 0.2f, 1f);
        markerImage.raycastTarget = false;
    }

    private void OnDestroy()
    {
        if (minimapCanvasObject != null)
            Destroy(minimapCanvasObject);
        if (minimapCamera != null)
            Destroy(minimapCamera.gameObject);
        if (minimapTexture != null)
        {
            minimapTexture.Release();
            Destroy(minimapTexture);
        }
    }
}


