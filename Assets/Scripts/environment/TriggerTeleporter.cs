
using System.Collections;
using UnityEngine;
using UnityEngine.Apple;
using UnityEngine.UI;

public class TriggerTeleporter : MonoBehaviour
{
    public Transform player;
    public Image fadeImage;

    public Transform Destination;
    Vector2 destination;
    public float fadeDuration = 0.5f;

    public float nextCameraSize;
    [Tooltip("Maximum distance companions will spawn from the player after teleporting.")]
    [Min(0f)] public float companionSpawnRadius = 0.75f;
    bool isTeleporting;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isTeleporting || player == null || Destination == null)
            return;

        // Preserve the scene's original trigger behavior. The configured
        // teleporter always moves its assigned player when its trigger fires.
        destination = Destination.position;
        StartTeleport();
    }

    public void Teleport()
    {
        if (Destination == null)
        {
            Debug.LogError($"{name}: Teleporter has no destination assigned.", this);
            return;
        }

        destination = Destination.position;
        StartTeleport();
    }

    void StartTeleport()
    {
        if (!isTeleporting)
            StartCoroutine(TeleportRoutine());
    }

    IEnumerator TeleportRoutine()
    {
        isTeleporting = true;

        if (player == null)
        {
            Debug.LogError($"{name}: Teleporter has no player assigned.", this);
            isTeleporting = false;
            yield break;
        }

        if (fadeImage != null)
            fadeImage.gameObject.SetActive(true);

        // Fade to black
        if (fadeImage != null)
            yield return Fade(0f, 1f);

        CompanionGroupController group = player.GetComponent<CompanionGroupController>();
        CompanionAgent[] companions = group != null
            ? group.Companions
            : player.GetComponentsInChildren<CompanionAgent>(true);
        foreach (CompanionAgent companion in companions)
            if (companion != null && companion.gameObject.activeInHierarchy)
                companion.PrepareForTeleport();

        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();

        if (rb != null)
        {
            rb.position = destination;
            rb.linearVelocity = Vector2.zero;
            player.position = new Vector3(destination.x, destination.y, player.position.z);
        }
        else
        {
            player.position = new Vector3(
                destination.x,
                destination.y,
                player.position.z
            );
        }

        Physics2D.SyncTransforms();
        int activeCompanionIndex = 0;
        for (int i = 0; i < companions.Length; i++)
        {
            CompanionAgent companion = companions[i];
            if (companion == null || !companion.gameObject.activeInHierarchy)
                continue;

            Vector3 spawnPosition = GetCompanionSpawnPosition(activeCompanionIndex++);
            companion.FinishTeleportAt(spawnPosition);
        }

        NotifyFollowerGroup();

        // Fade back in
        Camera mainCamera = Camera.main;
        if (mainCamera != null)
            mainCamera.orthographicSize = nextCameraSize;
        if (fadeImage != null)
            yield return Fade(1f, 0f);

        if (fadeImage != null)
            fadeImage.gameObject.SetActive(false);
        isTeleporting = false;
    }

    void NotifyFollowerGroup()
    {
        CompanionGroupController group = player.GetComponent<CompanionGroupController>();
        if (group != null)
            group.OnPlayerTeleported();
    }

    Vector3 GetCompanionSpawnPosition(int index)
    {
        // Use a tight ring so companions do not overlap each other or the player.
        int activeCount = 0;
        CompanionGroupController group = player.GetComponent<CompanionGroupController>();
        CompanionAgent[] companions = group != null
            ? group.Companions
            : player.GetComponentsInChildren<CompanionAgent>(true);
        foreach (CompanionAgent companion in companions)
            if (companion != null && companion.gameObject.activeInHierarchy)
                activeCount++;

        if (activeCount == 0)
            return player.position;

        float angle = index * (Mathf.PI * 2f / activeCount);
        float radius = Mathf.Max(0f, companionSpawnRadius);
        Vector3 desiredPosition = player.position + new Vector3(
            Mathf.Cos(angle) * radius,
            Mathf.Sin(angle) * radius,
            0f);

        CompanionAgent current = index < companions.Length ? companions[index] : null;
        if (current != null && current.TryGetValidPosition(desiredPosition, out Vector3 validPosition))
            return validPosition;

        return desiredPosition;
    }

    IEnumerator Fade(float start, float end)
    {
        float elapsed = 0f;
        Color color = fadeImage.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Lerp(start, end, elapsed / fadeDuration);
            fadeImage.color = color;

            yield return null;
        }

        color.a = end;
        fadeImage.color = color;
    }
}
