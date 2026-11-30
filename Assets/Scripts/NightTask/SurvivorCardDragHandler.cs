using UnityEngine;
using UnityEngine.EventSystems;

namespace DoNotStray
{
    [RequireComponent(typeof(RectTransform))]
    public class SurvivorCardDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] int survivorIndex;
        [SerializeField] TaskAssigner assigner;

        RectTransform rectTransform;
        Transform originalParent;
        int originalSiblingIndex;
        Canvas rootCanvas;
        CanvasGroup canvasGroup;
        TaskAssigner pendingAssigner;
        int pendingTask = int.MinValue;

        public int SurvivorIndex => survivorIndex;

        void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void Configure(int index, TaskAssigner targetAssigner)
        {
            survivorIndex = index;
            assigner = targetAssigner;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (assigner == null || !assigner.IsSurvivorReadyByIndex(survivorIndex))
                return;

            rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas == null)
                return;
            while (rootCanvas.transform.parent != null && rootCanvas.transform.parent.GetComponent<Canvas>() != null)
                rootCanvas = rootCanvas.transform.parent.GetComponent<Canvas>();

            originalParent = transform.parent;
            originalSiblingIndex = transform.GetSiblingIndex();
            pendingTask = int.MinValue;
            pendingAssigner = null;
            transform.SetParent(rootCanvas.transform, true);
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = 0.72f;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (originalParent != null)
                rectTransform.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (originalParent == null)
                return;

            Transform parent = originalParent;
            transform.SetParent(parent, false);
            transform.SetSiblingIndex(Mathf.Min(originalSiblingIndex, parent.childCount - 1));
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
            originalParent = null;

            TaskAssigner targetAssigner = pendingAssigner;
            int task = pendingTask;
            pendingAssigner = null;
            pendingTask = int.MinValue;
            if (targetAssigner != null)
            {
                if (task < 0)
                    targetAssigner.UnassignSurvivorByIndex(survivorIndex);
                else
                    targetAssigner.AssignSurvivorByIndexToTask(survivorIndex, task);
            }
        }

        public void RequestDrop(TaskAssigner targetAssigner, int task)
        {
            pendingAssigner = targetAssigner;
            pendingTask = task;
        }
    }
}
