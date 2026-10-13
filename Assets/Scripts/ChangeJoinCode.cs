using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChangeJoinCode : MonoBehaviour
{
    public string newJoinCode;
    public TMP_InputField Codefield;
    public GameObject Relay;

    public void ChangeCode()
    {
        newJoinCode = Codefield.text;
        Relay.GetComponent<Relay>().JoinRelay(newJoinCode);
    }
}
