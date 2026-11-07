using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

public class Slot : NetworkBehaviour
{
    [Header("Compatibility")]
    [Tooltip("Item types that physically fit. Empty = anything fits.")]
    public string acceptedType = "";
    public Transform snapPoint;

    [Header("Puzzle")]
    [Tooltip("The itemId that counts as the right answer. Empty = decoy slot, never solves.")]
    public string correctItemId = "";
    [Tooltip("Once the correct item is in, it can't be taken back out.")]
    public bool lockWhenCorrect = true;
    public UnityEvent onSolved;      // runs on every client, good for lights/sounds
    public UnityEvent onUnsolved;

    // Server writes, everyone reads
    public NetworkVariable<bool> IsSolved = new(false);

    Pickable occupant;   // server only

    public bool IsLocked => lockWhenCorrect && occupant != null && IsSolved.Value;

    public override void OnNetworkSpawn()
    {
        IsSolved.OnValueChanged += OnSolvedChanged;
        if (IsSolved.Value) onSolved.Invoke();   // late joiners
    }

    public override void OnNetworkDespawn() => IsSolved.OnValueChanged -= OnSolvedChanged;

    void OnSolvedChanged(bool prev, bool now)
    {
        if (now) onSolved.Invoke();
        else onUnsolved.Invoke();
    }

    // ---- SERVER ONLY ----
    public bool ServerCanAccept(Pickable p) => WhyNot(p) == null;

    // Returns null if the item can go in, otherwise the reason it can't
    public string WhyNot(Pickable p)
    {
        // Free a stale occupant that left without ServerClear being called
        if (occupant != null && (occupant.InHand || occupant.transform.parent != NetworkObject.transform))
            ClearOccupant();

        if (occupant != null)
            return $"occupied by '{occupant.name}'";

        if (acceptedType.Length != 0 && p.itemType.Trim() != acceptedType.Trim())
            return $"type mismatch (slot '{acceptedType}' vs item '{p.itemType}')";

        return null;
    }

    public void ServerPlace(Pickable p)
    {
        occupant = p;
        p.ServerAttachToSlot(NetworkObject, snapPoint ? snapPoint : transform);

        bool correct = correctItemId.Length != 0 && p.itemId.Trim() == correctItemId.Trim();
        Debug.Log($"[Slot] '{name}' got '{p.itemId}' (wants '{correctItemId}') correct={correct}");
        SetSolved(correct);
    }

    public void ServerClear(Pickable p)
    {
        if (occupant == p) ClearOccupant();
    }

    void ClearOccupant()
    {
        occupant = null;
        SetSolved(false);
    }

    void SetSolved(bool solved)
    {
        if (IsSolved.Value == solved) return;
        IsSolved.Value = solved;
        if (GameManager.Instance != null)
            GameManager.Instance.ServerSlotChanged(this, solved);
    }
}