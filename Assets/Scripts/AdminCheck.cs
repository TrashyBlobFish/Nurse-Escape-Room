using System.Globalization;
using System.Runtime.CompilerServices;
using Unity.Netcode;
using System.Collections;
using UnityEngine;

public class AdminCheck : NetworkBehaviour
{
    [Tooltip("Drag the SpectatorCamera PREFAB here.")]
    public GameObject spectatorCameraPrefab;

    public override void OnNetworkSpawn()
    {
        Debug.Log($"OnNetworkSpawn. IsOwner={IsOwner}, IsServer={IsServer}");
        if (!IsOwner || !IsServer) return;

        if (spectatorCameraPrefab == null)
        {
            Debug.LogWarning("No SpectatorCamera prefab assigned.");
            return;
        }

        Invoke(nameof(RemovePlayer), 0.1f);
    }

    private void RemovePlayer()
    {
        Debug.Log("Removing player");
        if (NetworkObject.IsSpawned) NetworkObject.Despawn(true);
    }
}
