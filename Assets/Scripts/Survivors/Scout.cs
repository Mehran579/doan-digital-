using System.Collections.Generic;
using UnityEngine;

public class Scout : MonoBehaviour
{


    [Header("Detection")]
    [SerializeField] private float detectionRadius = 8f;
    [SerializeField] private float checkInterval = 0.25f;

    [Header("Outline Appearance")]
    [SerializeField] private Color outlineColor = new Color(1f, 0.85f, 0.1f, 1f); // Vibrant gold/yellow
    [Tooltip("Outline thickness in local units. 4-directional offsets produce a crisp outer silhouette.")]
    [SerializeField] private float outlineThickness = 0.04f;
    [SerializeField] private int sortingOrderOffset = -1;

    private readonly HashSet<GameObject> highlightedObjects = new();
    private float checkTimer;
    [SerializeField] private DialogueData abilityUsedDialogue;
    private bool abilityDialogueShown;

    private void Update()
    {
        checkTimer += Time.deltaTime;

        if (checkTimer >= checkInterval)
        {
            checkTimer = 0f;
            CheckForCollectibles();
        }
    }

    private void CheckForCollectibles()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            detectionRadius
        );

        HashSet<GameObject> objectsInRange = new();

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;
            GameObject collectible = hit.gameObject;

            // Check tag "collectible" or presence of collectible component
            bool isCollectible = collectible.CompareTag("collectible") || collectible.GetComponent<collectible>() != null;
            if (!isCollectible)
                continue;

            objectsInRange.Add(collectible);

            if (highlightedObjects.Add(collectible))
            {
                CreateOutline(collectible);
                if (!abilityDialogueShown && collectible.transform.Find("ScoutOutline") != null)
                    QueueAbilityDialogue();
            }
        }

        highlightedObjects.RemoveWhere(obj =>
        {
            if (obj == null)
                return true;

            if (objectsInRange.Contains(obj))
                return false;

            RemoveOutline(obj);
            return true;
        });
    }

    private void QueueAbilityDialogue()
    {
        if (abilityUsedDialogue == null)
            abilityUsedDialogue = Resources.Load<DialogueData>("AbilityDialogues/ScoutFind");

        DialogueManager dialogueManager = DialogueManager.Instance;
        if (dialogueManager == null || abilityUsedDialogue == null)
            return;

        abilityDialogueShown = true;
        dialogueManager.QueueDialogue(abilityUsedDialogue);
    }

    private void CreateOutline(GameObject collectibleObj)
    {
        if (collectibleObj.transform.Find("ScoutOutline") != null)
            return;

        SpriteRenderer original = collectibleObj.GetComponent<SpriteRenderer>();
        if (original == null || original.sprite == null)
            return;

        GameObject outlineContainer = new GameObject("ScoutOutline");
        outlineContainer.transform.SetParent(collectibleObj.transform, false);
        outlineContainer.transform.localPosition = Vector3.zero;
        outlineContainer.transform.localRotation = Quaternion.identity;
        outlineContainer.transform.localScale = Vector3.one;

        float diagonal = outlineThickness * 0.7f;
        Vector2[] offsets =
        {
            new Vector2(-outlineThickness, 0f),
            new Vector2(outlineThickness, 0f),
            new Vector2(0f, -outlineThickness),
            new Vector2(0f, outlineThickness),
            new Vector2(-diagonal, -diagonal),
            new Vector2(-diagonal, diagonal),
            new Vector2(diagonal, -diagonal),
            new Vector2(diagonal, diagonal)
        };

        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject sub = new GameObject("Outline_" + i);
            sub.transform.SetParent(outlineContainer.transform, false);
            sub.transform.localPosition = offsets[i];
            sub.transform.localRotation = Quaternion.identity;
            sub.transform.localScale = Vector3.one;

            SpriteRenderer sr = sub.AddComponent<SpriteRenderer>();
            sr.sprite = original.sprite;
            // Reuse the sprite's render-pipeline material so the highlight
            // follows the same 2D rendering path as the collectible artwork.
            sr.sharedMaterial = original.sharedMaterial;
            sr.color = outlineColor;
            sr.sortingLayerID = original.sortingLayerID;
            sr.sortingOrder = original.sortingOrder + Mathf.Min(sortingOrderOffset, -1);
            sr.flipX = original.flipX;
            sr.flipY = original.flipY;
            sr.maskInteraction = original.maskInteraction;
        }
    }



    private void RemoveOutline(GameObject collectibleObj)
    {
        if (collectibleObj == null) return;
        Transform outline = collectibleObj.transform.Find("ScoutOutline");
        if (outline != null)
            Destroy(outline.gameObject);
    }

    private void OnDisable()
    {
        foreach (GameObject obj in highlightedObjects)
        {
            if (obj != null)
                RemoveOutline(obj);
        }

        highlightedObjects.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = outlineColor;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }


}
