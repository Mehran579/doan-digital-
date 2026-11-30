
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class BushDetector : MonoBehaviour
{
    [Header("References")]
    public Tilemap poisonousBushTilemap;
    public Tilemap revealedBushTilemap;

    [Header("Detection")]
    public float detectionRadius = 5f;
    public float checkInterval = 0.15f;

    [Header("Fade Settings")]
    public Color revealedColor = new Color(0.65f, 0.3f, 0.85f);
    public float fadeInDuration = 0.5f;
    public float fadeOutDuration = 1f;
    public float lingerDuration = 3f;
    public Color confirmedDangerColor = new Color(1f, 0.12f, 0.08f, 1f);

    private class BushState
    {
        public float alpha;
        public float lastSeen;
    }

    private Dictionary<Vector3Int, BushState> bushes = new();
    private HashSet<Vector3Int> confirmedDangerousBushes = new();

    private float timer;
    [SerializeField] private DialogueData abilityUsedDialogue;
    private bool abilityDialogueShown;

    void Start()
    {
        if (revealedBushTilemap != null)
            revealedBushTilemap.ClearAllTiles();
    }

    void Update()
    {
        timer += Time.deltaTime;

        if (timer >= checkInterval)
        {
            timer = 0f;
            DetectBushes();
        }

        UpdateBushFades();
    }

    void DetectBushes()
    {
        if (poisonousBushTilemap == null || revealedBushTilemap == null)
            return;

        Vector3 position = transform.position;

        Vector3Int min = poisonousBushTilemap.WorldToCell(
            position - Vector3.one * detectionRadius
        );

        Vector3Int max = poisonousBushTilemap.WorldToCell(
            position + Vector3.one * detectionRadius
        );

        int z = poisonousBushTilemap.origin.z;

        for (int x = min.x; x <= max.x; x++)
        {
            for (int y = min.y; y <= max.y; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, z);

                if (!poisonousBushTilemap.HasTile(cell))
                    continue;

                Vector3 worldPos =
                    poisonousBushTilemap.GetCellCenterWorld(cell);

                if (Vector2.Distance(position, worldPos) > detectionRadius)
                    continue;

                if (!bushes.ContainsKey(cell))
                {
                    TileBase tile = poisonousBushTilemap.GetTile(cell);

                    revealedBushTilemap.SetTile(cell, tile);
                    revealedBushTilemap.SetTileFlags(cell, TileFlags.None);

                    bushes.Add(cell, new BushState
                    {
                        alpha = 0f,
                        lastSeen = Time.time
                    });
                    QueueAbilityDialogue();
                }

                bushes[cell].lastSeen = Time.time;
            }
        }
    }

    void QueueAbilityDialogue()
    {
        if (abilityDialogueShown)
            return;

        if (abilityUsedDialogue == null)
            abilityUsedDialogue = Resources.Load<DialogueData>("AbilityDialogues/BotanistWarning");

        DialogueManager dialogueManager = DialogueManager.Instance;
        if (dialogueManager == null || abilityUsedDialogue == null)
            return;

        abilityDialogueShown = true;
        dialogueManager.QueueDialogue(abilityUsedDialogue);
    }

    public void MarkPoisonousBush(Vector3Int cell)
    {
        if (poisonousBushTilemap == null || revealedBushTilemap == null ||
            !poisonousBushTilemap.HasTile(cell))
            return;

        confirmedDangerousBushes.Add(cell);
        if (!bushes.ContainsKey(cell))
        {
            bushes[cell] = new BushState { alpha = 1f, lastSeen = Time.time };
            revealedBushTilemap.SetTile(cell, poisonousBushTilemap.GetTile(cell));
            revealedBushTilemap.SetTileFlags(cell, TileFlags.None);
        }

        revealedBushTilemap.SetColor(cell, confirmedDangerColor);
    }

    void UpdateBushFades()
    {
        List<Vector3Int> toRemove = new();

        foreach (var pair in bushes)
        {
            Vector3Int cell = pair.Key;
            BushState state = pair.Value;

            if (confirmedDangerousBushes.Contains(cell))
            {
                state.alpha = 1f;
                revealedBushTilemap.SetColor(cell, confirmedDangerColor);
                continue;
            }

            bool inRange = Time.time - state.lastSeen <= lingerDuration;

            float targetAlpha = inRange ? 1f : 0f;

            float duration = inRange
                ? fadeInDuration
                : fadeOutDuration;

            float speed = duration > 0f ? 1f / duration : 1000f;

            state.alpha = Mathf.MoveTowards(
                state.alpha,
                targetAlpha,
                speed * Time.deltaTime
            );

            Color color = revealedColor;
            color.a = state.alpha;

            revealedBushTilemap.SetColor(cell, color);

            if (!inRange && state.alpha <= 0.001f)
            {
                toRemove.Add(cell);
            }
        }

        foreach (Vector3Int cell in toRemove)
        {
            revealedBushTilemap.SetTile(cell, null);
            bushes.Remove(cell);
        }
    }

    void OnDisable()
    {
        // The detector no longer receives Update while disabled, so it cannot
        // complete its normal fade-out. Remove only the reveal overlay now;
        // the poisonous source Tilemap is left untouched.
        if (revealedBushTilemap != null)
        {
            revealedBushTilemap.ClearAllTiles();
            foreach (Vector3Int cell in confirmedDangerousBushes)
            {
                if (poisonousBushTilemap == null || !poisonousBushTilemap.HasTile(cell))
                    continue;
                revealedBushTilemap.SetTile(cell, poisonousBushTilemap.GetTile(cell));
                revealedBushTilemap.SetTileFlags(cell, TileFlags.None);
                revealedBushTilemap.SetColor(cell, confirmedDangerColor);
            }
        }

        bushes.Clear();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }
}
