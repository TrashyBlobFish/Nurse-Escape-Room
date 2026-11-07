using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class Carrier : NetworkBehaviour
{
    [Header("Pickup")]
    public Transform holdPoint;
    [Tooltip("Radius around the hold point used for both picking up and placing.")]
    public float reach = 2f;
    public LayerMask interactMask = ~0;
    [Tooltip("If on, interact always drops. If off, interact places into a matching slot in reach first, and drops only when none is in reach.")]
    public bool alwaysDrop = false;

    [Header("Input")]
    [Tooltip("Exact name of the action in your Input Actions asset")]
    public string interactActionName = "Interact";

    Pickable held;               // server only
    PlayerInput playerInput;
    InputAction interactAction;

    public override void OnNetworkSpawn()
    {
        playerInput = GetComponent<PlayerInput>();
        if (playerInput == null) playerInput = GetComponentInParent<PlayerInput>();

        if (playerInput == null)
        {
            Debug.LogError("[Carrier] No PlayerInput found on this object or its parents.");
            return;
        }

        if (!IsOwner)
        {
            playerInput.enabled = false;
            return;
        }

        interactAction = playerInput.actions.FindAction(interactActionName, false);
        if (interactAction == null)
        {
            Debug.LogError($"[Carrier] No action named '{interactActionName}' in the PlayerInput's asset.");
            return;
        }

        interactAction.performed += OnInteractPerformed;
        interactAction.Enable();
    }

    public override void OnNetworkDespawn()
    {
        if (interactAction != null)
        {
            interactAction.performed -= OnInteractPerformed;
            interactAction = null;
        }

        if (IsServer && held != null)
        {
            held.ServerRelease();
            held = null;
        }
    }

    void OnInteractPerformed(InputAction.CallbackContext ctx) => Interact();

    public void Interact()
    {
        if (!IsOwner) return;
        InteractServerRpc();
    }

    [ServerRpc]   // NGO 2.x: [Rpc(SendTo.Server)] and rename to InteractRpc
    void InteractServerRpc()
    {
        if (held == null) TryPickUp();
        else TryPlace();
    }

    void TryPickUp()
    {
        var hits = Physics.OverlapSphere(holdPoint.position, reach, interactMask);

        Pickable best = null;
        float bestDist = float.MaxValue;

        foreach (var h in hits)
        {
            var p = h.GetComponentInParent<Pickable>();
            if (p == null || p.InHand) continue;   // never take from a hand

            var inSlot = p.GetComponentInParent<Slot>();
            if (inSlot != null && inSlot.IsLocked) continue;   // solved and locked

            float d = (p.transform.position - holdPoint.position).sqrMagnitude;
            if (d < bestDist) { best = p; bestDist = d; }
        }
        if (best == null) return;

        var slot = best.GetComponentInParent<Slot>();
        if (slot != null) slot.ServerClear(best);

        held = best;
        Vector3 localPos = transform.InverseTransformPoint(holdPoint.position);
        held.ServerAttachToHand(NetworkObject, localPos);
    }

    void TryPlace()
    {
        if (!alwaysDrop)
        {
            var hits = Physics.OverlapSphere(holdPoint.position, reach, interactMask);
            Debug.Log($"[Carrier] Place: sphere found {hits.Length} colliders, holding '{held.name}' (type '{held.itemType}')");
            Slot bestSlot = null;
            float bestDist = float.MaxValue;

            foreach (var h in hits)
            {
                var s = h.GetComponentInParent<Slot>();
                if (s == null) continue;

                // same type (or slot accepts anything) and not already occupied
                if (!s.ServerCanAccept(held)) continue;

                float d = (s.transform.position - holdPoint.position).sqrMagnitude;
                if (d < bestDist) { bestSlot = s; bestDist = d; }
            }

            if (bestSlot != null)
            {
                bestSlot.ServerPlace(held);
                held = null;
                return;
            }
            Debug.Log("[Carrier] No usable slot, dropping instead");
        }

        held.ServerRelease();
        held = null;
    }

    // Shows the reach area in the Scene view when the player is selected
    void OnDrawGizmosSelected()
    {
        if (holdPoint == null) return;
        Gizmos.color = new Color(0f, 1f, 0.5f, 0.35f);
        Gizmos.DrawSphere(holdPoint.position, reach);
    }
}