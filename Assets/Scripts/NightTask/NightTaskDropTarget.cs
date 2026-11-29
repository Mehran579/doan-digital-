using UnityEngine;
using UnityEngine.EventSystems;

namespace DoNotStray
{
    public class NightTaskDropTarget : MonoBehaviour, IDropHandler
    {
        [SerializeField, Range(-1, 2)] int taskIndex;
        [SerializeField] TaskAssigner assigner;

        public void Configure(int index, TaskAssigner targetAssigner)
        {
            taskIndex = Mathf.Clamp(index, -1, 2);
            assigner = targetAssigner;
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (assigner == null)
                return;

            SurvivorCardDragHandler draggedCard = eventData.pointerDrag != null
                ? eventData.pointerDrag.GetComponent<SurvivorCardDragHandler>()
                : null;
            if (draggedCard == null)
                return;

            draggedCard.RequestDrop(assigner, taskIndex);
        }
    }
}
