using System;
using UnityEngine;

public class HidingSpot : MonoBehaviour
{
    public event Action<bool> OnPlayerHideStateChanged;

    [SerializeField] private Transform hideAnchor;
    [SerializeField] private Transform exitAnchor;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private float interactDistance = 2.5f;

    private Transform playerTransform;
    private bool isPlayerInside;

    public bool IsPlayerInside => isPlayerInside;

    private void Update()
    {
        if (isPlayerInside)
        {
            if (Input.GetKeyDown(interactKey))
            {
                ExitHidingSpot();
            }
            return;
        }

        if (playerTransform == null)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, playerTransform.position);
        if (distance <= interactDistance && Input.GetKeyDown(interactKey))
        {
            EnterHidingSpot(playerTransform);
        }
    }

    public void SetNearbyPlayer(Transform player)
    {
        playerTransform = player;
    }

    public void EnterHidingSpot(Transform player)
    {
        if (isPlayerInside || player == null)
        {
            return;
        }

        playerTransform = player;
        isPlayerInside = true;

        if (hideAnchor != null)
        {
            playerTransform.position = hideAnchor.position;
            playerTransform.rotation = hideAnchor.rotation;
        }

        OnPlayerHideStateChanged?.Invoke(true);
    }

    public void ExitHidingSpot()
    {
        if (!isPlayerInside || playerTransform == null)
        {
            return;
        }

        isPlayerInside = false;

        if (exitAnchor != null)
        {
            playerTransform.position = exitAnchor.position;
        }

        OnPlayerHideStateChanged?.Invoke(false);
    }
}